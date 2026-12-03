using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace AgentHud
{
    public sealed class Ev
    {
        public int Seq;
        public string Cat;      // tool / assistant / user / skill / inject
        public string Tool;
        public int Tokens;
        public bool Img;
        public string Glyph;
        public string Label;
    }

    public sealed class TodoItem
    {
        public string Content;
        public string Status;   // completed / in_progress / pending
    }

    public sealed class ToolStat
    {
        public string Name;
        public int Count;
        public long LastMs;
    }

    public sealed class Snapshot
    {
        public bool Ok;
        public string Status = "OFFLINE";   // THINKING / TOOL / IDLE / OFFLINE
        public double AgeSec = -1;

        public string Title = "no session";
        public string Cwd = "";
        public string TaskText = "";
        public string Detail = "";
        public string LastTool = "";
        public string LastPrompt = "";
        public string LastResponse = "";

        public int Turn, Step, TotalTurns, TotalSteps;
        public int LastStep;
        public double TokPerSec;
        public long OutTokens, CacheRead, UncachedIn;
        public long SurfaceTokens, CtxWindow;
        public double Pressure;
        public int ToolCallsToday;
        public double ToolMs, WallMs, LlmMs, TtftMs;
        public int TodayRequests;
        public double CostToday = -1, Balance = -1;
        public long TokensToday;

        public List<Ev> Events = new List<Ev>();
        public List<TodoItem> Todos = new List<TodoItem>();
        public List<ToolStat> Tools = new List<ToolStat>();
        public int TodoDone, TodoTotal;
        public DateTime FileTime = DateTime.MinValue;
    }

    public static class SessionReader
    {
        static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        public static readonly string CacheDir = Path.Combine(Home, @".dsh\storages\session_projcache\sessions");
        static readonly string UsageFile = Path.Combine(Home, @".dsh\.dshw-usage.json");

        public static string PickSessionFile()
        {
            try
            {
                if (!Directory.Exists(CacheDir)) return null;
                return new DirectoryInfo(CacheDir).GetFiles("session-*.json")
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .Select(f => f.FullName)
                    .FirstOrDefault();
            }
            catch { return null; }
        }

        static string ReadText(string path)
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                try
                {
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var sr = new StreamReader(fs))
                        return sr.ReadToEnd();
                }
                catch (IOException) { System.Threading.Thread.Sleep(25); }
                catch (UnauthorizedAccessException) { System.Threading.Thread.Sleep(25); }
            }
            return null;
        }

        public static Snapshot Read()
        {
            var snap = new Snapshot();
            string path = PickSessionFile();
            if (path == null) { snap.Detail = "waiting for DSH session"; return snap; }

            string txt = ReadText(path);
            if (string.IsNullOrEmpty(txt)) { snap.Detail = "session file busy"; return snap; }

            object root;
            try { root = Json.Parse(txt); }
            catch { snap.Detail = "session json partial"; return snap; }

            var rows = Json.Get(root, "record", "rows") as Dictionary<string, object>;
            if (rows == null) { snap.Detail = "no rows"; return snap; }

            Func<string, object> val = key =>
            {
                object o;
                if (!rows.TryGetValue(key, out o)) return null;
                return Json.Get(o, "val");
            };

            snap.Ok = true;
            snap.FileTime = File.GetLastWriteTime(path);
            snap.AgeSec = Math.Max(0, (DateTime.Now - snap.FileTime).TotalSeconds);

            snap.Title = Json.Str(val("title"), "untitled");
            snap.Cwd = Json.Str(val("workingDirectory"));

            // 会话统计
            var stats = val("sessionStats");
            snap.TotalTurns = (int)Json.Num(Json.Get(stats, "turns"));
            snap.TotalSteps = (int)Json.Num(Json.Get(stats, "steps"));
            snap.ToolMs = Json.Num(Json.Get(stats, "toolMs"));
            snap.LlmMs = Json.Num(Json.Get(stats, "llmMs"));
            double decodeMs = Json.Num(Json.Get(stats, "decodeMs"));
            double decodeTok = Json.Num(Json.Get(stats, "decodeTokens"));
            snap.TokPerSec = decodeMs > 0 ? decodeTok / (decodeMs / 1000.0) : 0;

            var open = Json.Get(stats, "openStep");
            snap.Turn = (int)Json.Num(Json.Get(open, "turn"));
            snap.Step = (int)Json.Num(Json.Get(open, "step"));
            if (snap.Turn == 0) snap.Turn = (int)Json.Num(Json.Get(stats, "lastTurn"));
            var pending = Json.Get(stats, "pendingCalls") as Dictionary<string, object>;
            bool toolInFlight = pending != null && pending.Count > 0;

            // 词元
            var usage = val("tokenUsage");
            var totals = Json.Get(usage, "totals");
            snap.OutTokens = (long)Json.Num(Json.Get(totals, "outputTokens"));
            snap.CacheRead = (long)Json.Num(Json.Get(totals, "cacheReadTokens"));
            snap.UncachedIn = (long)Json.Num(Json.Get(totals, "uncachedInputTokens"));
            snap.LastStep = (int)Json.Num(Json.Get(Json.Get(usage, "last"), "step"));
            if (snap.Step == 0 && snap.LastStep > 0) snap.Step = snap.LastStep;

            // 上下文
            var cp = val("contextPressure");
            snap.SurfaceTokens = (long)Json.Num(Json.Get(cp, "surfaceTokens"));
            snap.CtxWindow = (long)Json.Num(Json.Get(cp, "contextWindow"));
            if (snap.CtxWindow > 0) snap.Pressure = Math.Min(1.0, (double)snap.SurfaceTokens / snap.CtxWindow);

            // 今日活动
            var act = val("contextActivity");
            string today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var day = Json.Get(act, "days", today);
            snap.ToolCallsToday = (int)Json.Num(Json.Get(day, "toolCalls"));
            snap.TokensToday = (long)Json.Num(Json.Get(day, "tokens"));
            snap.TodayRequests = (int)Json.Num(Json.Get(day, "requests"));
            double toolMsToday = Json.Num(Json.Get(day, "toolsMs"));
            double wallMsToday = Json.Num(Json.Get(day, "wallMs"));
            if (wallMsToday > 0) { snap.ToolMs = toolMsToday; snap.WallMs = wallMsToday; }
            var toolMap = Json.Get(day, "tools") as Dictionary<string, object>;
            if (toolMap != null)
            {
                foreach (var kv in toolMap)
                {
                    var ts = new ToolStat();
                    ts.Name = kv.Key;
                    ts.Count = (int)Json.Num(Json.Get(kv.Value, "n"));
                    ts.LastMs = (long)Json.Num(Json.Get(kv.Value, "last"));
                    snap.Tools.Add(ts);
                }
                snap.Tools.Sort((a, b) => b.Count.CompareTo(a.Count));
            }
            snap.TtftMs = Json.Num(Json.Get(stats, "ttftMs"));

            // 最近一条用户指令
            var to = Json.Get(val("turnOutline"), "turns");
            var turns = Json.Arr(to);
            if (turns.Count > 0)
            {
                var lastTurn = turns[turns.Count - 1] as Dictionary<string, object>;
                snap.LastPrompt = Json.Str(Json.Get(lastTurn, "prompt"));
                snap.LastResponse = Json.Str(Json.Get(lastTurn, "response"));
            }

            // 事件流
            var tl = Json.Get(val("contextTimeline"), "surface");
            var surface = Json.Arr(tl);
            int take = Math.Min(14, surface.Count);
            for (int i = surface.Count - take; i < surface.Count; i++)
            {
                var e = surface[i] as Dictionary<string, object>;
                if (e == null) continue;
                var ev = new Ev();
                ev.Seq = (int)Json.Num(Json.Get(e, "seq"));
                ev.Cat = Json.Str(Json.Get(e, "cat"), "?");
                ev.Tool = Json.Str(Json.Get(e, "tool"));
                ev.Tokens = (int)Json.Num(Json.Get(e, "tokens"));
                ev.Img = Json.Get(e, "imgs") != null;
                ev.Glyph = LabelFor(ev.Cat, ev.Tool);
                ev.Label = ev.Img ? (ev.Cat == "tool" ? ShortTool(ev.Tool) : ev.Cat) + " +img" : ShortTool(ev.Cat == "tool" ? ev.Tool : ev.Cat);
                snap.Events.Add(ev);
            }
            if (snap.Events.Count > 0)
            {
                var last = snap.Events[snap.Events.Count - 1];
                snap.Detail = last.Label + "  " + FmtTok(last.Tokens) + "t";
                for (int i = snap.Events.Count - 1; i >= 0; i--)
                {
                    if (snap.Events[i].Cat == "tool" && snap.Events[i].Tool != null && snap.Events[i].Tool.Length > 0)
                    {
                        snap.LastTool = snap.Events[i].Tool;
                        break;
                    }
                }
            }

            // 待办
            var todos = Json.Arr(val("todos"));
            foreach (var t in todos)
            {
                var d = t as Dictionary<string, object>;
                if (d == null) continue;
                var item = new TodoItem();
                item.Content = Json.Str(Json.Get(d, "content"));
                item.Status = Json.Str(Json.Get(d, "status"), "pending");
                snap.Todos.Add(item);
                if (item.Status == "completed") snap.TodoDone++;
            }
            snap.TodoTotal = snap.Todos.Count;

            string cur = snap.Todos.Where(t => t.Status == "in_progress").Select(t => t.Content).FirstOrDefault();
            if (string.IsNullOrEmpty(cur)) cur = snap.Todos.Where(t => t.Status == "pending").Select(t => t.Content).FirstOrDefault();
            if (string.IsNullOrEmpty(cur)) cur = snap.Title;
            snap.TaskText = cur;

            // 花费
            try
            {
                if (File.Exists(UsageFile))
                {
                    var u = Json.Parse(ReadText(UsageFile) ?? "{}");
                    snap.CostToday = Json.Num(Json.Get(u, "todayUsage"), -1);
                    snap.Balance = Json.Num(Json.Get(u, "lastBalance"), -1);
                }
            }
            catch { }

            // 状态
            bool live = snap.AgeSec < 30;
            if (!live) snap.Status = "IDLE";
            else if (toolInFlight) snap.Status = "TOOL";
            else snap.Status = "THINKING";

            return snap;
        }

        static string ShortTool(string s)
        {
            if (string.IsNullOrEmpty(s)) return "?";
            return s;
        }

        static string LabelFor(string cat, string tool)
        {
            if (cat == "tool") return tool;
            return cat;
        }

        public static string FmtTok(int t)
        {
            if (t >= 1000) return (t / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "k";
            return t.ToString(CultureInfo.InvariantCulture);
        }
    }
}
