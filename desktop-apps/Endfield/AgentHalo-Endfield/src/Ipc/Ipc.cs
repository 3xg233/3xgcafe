using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;

namespace AgentHud
{
    /// <summary>
    /// 3xgcafe 生态接入：状态通道（面板问）+ 主动注册（告诉面板）。
    /// 协议见 3xgcafeConsole/ECOSYSTEM.md，版本 ver=1。
    /// 一行 JSON 请求 → 一行 JSON 响应；一请求一连接。
    /// </summary>
    public static class ToolIpc
    {
        public const string Id = "Agent-Endfield";
        const string PipeName = "3xgcafe-Agent-Endfield";
        const string RegistryPipe = "3xgcafe-Console-Endfield-Registry";
        const string SeriesTag = "3xgcafe 系列 · ";
        const int RegistryTimeoutMs = 700;

        static Func<string> _detail;
        static Func<bool> _visible;
        static Action _show, _hide, _quit;
        static volatile bool _running;

        public static void Start(Func<string> detail, Func<bool> visible, Action show, Action hide, Action quit)
        {
            _detail = detail;
            _visible = visible;
            _show = show;
            _hide = hide;
            _quit = quit;
            _running = true;

            var t = new Thread(Loop);
            t.IsBackground = true;
            t.Name = "3xgcafe-ipc";
            t.Start();
        }

        static void Loop()
        {
            while (_running)
            {
                try
                {
                    using (var server = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 1))
                    {
                        server.WaitForConnection();
                        var reader = new StreamReader(server, new UTF8Encoding(false), false, 4096, true);
                        var writer = new StreamWriter(server, new UTF8Encoding(false), 4096, true);
                        writer.AutoFlush = true;

                        string line = reader.ReadLine();
                        string resp = Handle(line);
                        writer.WriteLine(resp);
                        writer.Flush();
                        try { server.WaitForPipeDrain(); } catch { }
                    }
                }
                catch (Exception)
                {
                    Thread.Sleep(150);
                }
            }
        }

        static string Handle(string line)
        {
            string cmd = "";
            try
            {
                var o = Json.Parse(line) as Dictionary<string, object>;
                if (o != null) cmd = Json.Str(Json.Get(o, "cmd"));
            }
            catch { }

            if (string.IsNullOrEmpty(cmd))
                return Response(false, "error", "空请求");

            switch (cmd)
            {
                case "status":
                    return Response(true, _visible() ? "running" : "paused", _detail());
                case "show":
                    _show();
                    return Response(true, "running", "已唤起");
                case "hide":
                    _hide();
                    return Response(true, "paused", "已隐藏");
                case "quit":
                    ThreadPool.QueueUserWorkItem(delegate { try { _quit(); } catch { } });
                    return Response(true, "stopping", "正在退出");
                default:
                    return Response(false, "error", "未知指令 " + cmd);
            }
        }

        static string Response(bool ok, string state, string detail)
        {
            var sb = new StringBuilder();
            sb.Append("{\"ok\":").Append(ok ? "true" : "false");
            sb.Append(",\"state\":\"").Append(Esc(state)).Append('"');
            sb.Append(",\"detail\":\"").Append(Esc(detail)).Append('"');
            sb.Append(",\"ver\":1}");
            return sb.ToString();
        }

        /// <summary>启动末尾调用：把自身登记到正在运行的面板；面板没开就静默失败。</summary>
        public static void Announce()
        {
            var t = new Thread(Send);
            t.IsBackground = true;
            t.Name = "3xgcafe-register";
            t.Start();
        }

        static void Send()
        {
            try
            {
                string exe = System.Reflection.Assembly.GetEntryAssembly().Location;
                if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return;

                var vi = FileVersionInfo.GetVersionInfo(exe);
                string name = (vi.ProductName ?? "").Trim();
                string desc = (vi.FileDescription ?? "").Trim();
                if (desc.StartsWith(SeriesTag, StringComparison.Ordinal))
                    desc = desc.Substring(SeriesTag.Length).Trim();

                var sb = new StringBuilder();
                sb.Append("{\"cmd\":\"register\",\"ver\":1");
                sb.Append(",\"id\":\"").Append(Esc(Id)).Append('"');
                sb.Append(",\"name\":\"").Append(Esc(name)).Append('"');
                sb.Append(",\"subtitle\":\"").Append(Esc(desc)).Append('"');
                sb.Append(",\"exePath\":\"").Append(Esc(exe)).Append('"');
                sb.Append(",\"pipeName\":\"").Append(Esc(PipeName)).Append('"');
                sb.Append(",\"runValueName\":\"").Append(Esc("3xgcafe-" + Id)).Append('"');
                sb.Append(",\"version\":\"").Append(Esc((vi.FileVersion ?? "").Trim())).Append('"');
                sb.Append(",\"actions\":[{\"label\":\"唤起\",\"cmd\":\"show\"},{\"label\":\"隐藏\",\"cmd\":\"hide\"}]");
                sb.Append('}');

                using (var client = new NamedPipeClientStream(".", RegistryPipe, PipeDirection.InOut))
                {
                    client.Connect(RegistryTimeoutMs);
                    var w = new StreamWriter(client, new UTF8Encoding(false), 1024, true);
                    w.AutoFlush = true;
                    w.WriteLine(sb.ToString());
                    w.Flush();
                }
            }
            catch
            {
                // 面板未运行 / 超时 / 管道繁忙 —— 都不影响本工具
            }
        }

        static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length + 8);
            foreach (char ch in s)
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < ' ') sb.Append("\\u").Append(((int)ch).ToString("x4"));
                        else sb.Append(ch);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
