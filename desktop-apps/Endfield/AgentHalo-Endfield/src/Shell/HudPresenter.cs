using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AgentHud
{
    /// <summary>
    /// 快照 → 控件文字：整个程序里唯一做文案映射的地方。
    /// </summary>
    public sealed partial class HudWindow
    {
        void ApplySnapshot(Snapshot s)
        {
            _lastTurn = s.Turn;
            _halo.BigText = s.Step > 0 ? s.Step.ToString("00", CultureInfo.InvariantCulture) : "--";
            _halo.SubText = s.Turn > 0
                ? string.Format("TURN {0:00} / {1:00}", s.Turn, Math.Max(s.Turn, s.TotalTurns))
                : "NO SESSION";

            string status = s.Status;
            if (s.Status == "TOOL")
            {
                string tool = (s.LastTool ?? "").ToUpperInvariant();
                if (tool.Length > 13) tool = tool.Substring(0, 13);
                status = tool.Length > 0 ? "TOOL \u00B7 " + tool : "TOOL CALL";
            }
            _halo.StatusText = status;
            _halo.Pressure = s.Pressure;
            _halo.TopLabel = s.Status == "OFFLINE" ? "AGENT" : "STEP";
            _halo.InvalidateVisual();

            // NOW
            string tool2 = string.IsNullOrEmpty(s.LastTool)
                ? (s.Events.Count > 0 ? s.Events[s.Events.Count - 1].Label : "-")
                : s.LastTool;
            _ui.NowTool.Text = tool2;
            _ui.NowTok.Text = s.Events.Count > 0
                ? FmtTok(s.Events[s.Events.Count - 1].Tokens) + " TOK"
                : "";
            _ui.NowMeta.Text = s.Turn > 0
                ? string.Format("STEP {0}  \u00B7  {1}", Math.Max(s.Step, s.LastStep), AgeText(s.AgeSec))
                : "";

            string prompt = Flatten(s.LastPrompt);
            if (prompt.Length > 200) prompt = prompt.Substring(0, 200);
            _ui.NowPrompt.Text = prompt.Length > 0 ? "\u00BB " + prompt : "";
            _ui.NowPrompt.Foreground = Palette.FaintBrush;

            // SUMMARY
            _ui.SumText.Foreground = Palette.InkBrush;   // 摘要固定白色，不随工作态变色
            if (_lastSummary.Length == 0)
            {
                _ui.SumText.Text = _flow.Busy
                ? string.Format("\u7b49\u5f85\u56de\u7b54\u2026 {0}s", Math.Max(0, (DateTime.UtcNow - _sendStartedAt).Seconds()))
                    : "\u5c1a\u672a\u56de\u4f20\u6458\u8981";
                _ui.SumText.Foreground = Palette.DimBrush;
            }

            _ui.StatusText.Text = (s.Status + "  " + AgeText(s.AgeSec)).ToUpperInvariant();
            _ui.Cost.Text = s.CostToday >= 0 && s.Balance >= 0
                ? string.Format(CultureInfo.InvariantCulture, "\u00A5{0:0.00}  \u00B7  \u00A5{1:0.00}", s.CostToday, s.Balance)
                : "";

            ApplyNodes(s);
            ApplyTicker(s);
            ApplyActivity(s);

            if (s.Events.Count > 0)
            {
                int last = s.Events[s.Events.Count - 1].Seq;
                if (_lastSeq >= 0 && last != _lastSeq)
                {
                    _pulse = 1.0;
                    _halo.Spoke((last * 47) % 360);
                    _halo.PulseTool(ToolAngle(s.LastTool));
                }
                _lastSeq = last;
            }
        }

        void ApplyNodes(Snapshot s)
        {
            var nodes = new List<ToolNode>();
            int n = Math.Min(8, s.Tools.Count);
            for (int i = 0; i < n; i++)
            {
                nodes.Add(new ToolNode
                {
                    Name = s.Tools[i].Name,
                    Count = s.Tools[i].Count,
                    Angle = -60.0 + 360.0 * i / Math.Max(1, n)
                });
            }
            _halo.Nodes = nodes;
            _halo.ActiveTool = s.LastTool;
            _halo.Co1 = s.TokPerSec.ToString("0", CultureInfo.InvariantCulture);
            _halo.Co2 = (s.Pressure * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%";

            double llmShare = s.WallMs > 500 ? Math.Min(1.0, s.LlmMs / s.WallMs) : 0;
            _halo.Co3 = (llmShare * 100).ToString("0", CultureInfo.InvariantCulture) + "%";
            _halo.Co4 = s.TodayRequests.ToString(CultureInfo.InvariantCulture);

            _gauge.Set(0, "TOK/S", _halo.Co1, Clamp01(s.TokPerSec / 260.0));
            _gauge.Set(1, "CONTEXT", _halo.Co2, Clamp01(s.Pressure));
            _gauge.Set(2, "LLM", _halo.Co3, Clamp01(llmShare));
            _gauge.Set(3, "REQ", _halo.Co4, Clamp01(s.TodayRequests / 400.0));

            _speedTarget = _flow.Busy ? 1.55
                         : s.Status == "THINKING" ? 1.35
                         : s.Status == "TOOL" ? 0.75 : 0.12;
        }

        void ApplyTicker(Snapshot s)
        {
            var sb = new System.Text.StringBuilder();
            int from = Math.Max(0, s.Events.Count - 8);
            for (int i = from; i < s.Events.Count; i++)
            {
                var ev = s.Events[i];
                sb.Append(ev.Seq.ToString(CultureInfo.InvariantCulture)).Append(' ')
                  .Append(ev.Label).Append(' ')
                  .Append(FmtTok(ev.Tokens)).Append('t')
                  .Append("   \u2727   ");
            }
            string line = sb.ToString();
            if (line != _ui.Ticker.Text)
            {
                _ui.Ticker.Text = line;
                _ui.TickerShift.X = Math.Max(60, _ui.TickerHost.ActualWidth);
            }
        }

        void ApplyActivity(Snapshot s)
        {
            // "这一轮是否还在跑"以「回答是否已落盘」为准：整轮进行中 response 为空，
            // 写入即代表结束。不用 Status，因为投影会在 THINKING/TOOL/IDLE 之间反复跳，
            // 直接拿它判忙会让颜色每几秒抖一次（用悬浮窗发和直接对话都会中）。
            bool running = s.Turn > 0 && (s.LastResponse == null || s.LastResponse.Length == 0);
            bool working = _flow.Busy || (running && s.Turn != _doneTurn);
            if (working != _working)
            {
                ApplyAccent(working);
                SendJournal.Step(string.Format("accent working={0} turn={1} running={2}", working, s.Turn, running));
            }
        }

        void ApplyAccent(bool working)
        {
            _working = working;

            // 纸面规则（ark-ui endfield 配方）：结构与文字一律用墨；
            // 信号黄只承载"进度 / 当前动作 / 选中"，且只做填充——黄字在纸上对比 1.11:1，不可读。
            _halo.Accent = Palette.Ink;
            _halo.Boost = Palette.IsDark ? 1.15 : 1.9;
            _halo.Work = Palette.Work;
            _gauge.Accent = Palette.Ink;
            _gauge.Live = working;
            _wave.Accent = working ? Palette.Data : Palette.Faint;
            _wave.Live = working;

            _ui.NowTool.Foreground = Palette.InkBrush;
            _ui.Confirm.Accent = Palette.Ink;
            _ui.Input.Foreground = Palette.DockInkBrush;   // 黑坞上必须用纸色，墨色看不见
            _ui.Input.CaretBrush = Palette.DockInkBrush;
            _ui.InputHost.BorderBrush = working ? Palette.WorkBrush : Brushes.Transparent;
            _ui.StatusDot.Fill = working ? Palette.WorkBrush : Palette.InkBrush;
            if (_ui.WorkTab != null) _ui.WorkTab.Opacity = working ? 1.0 : 0.0;

            if (!_flow.Busy) _ui.StatusText.Foreground = working ? Palette.InkBrush : Palette.DimBrush;
        }

        double ToolAngle(string name)
        {
            if (_halo.Nodes != null)
            {
                foreach (var node in _halo.Nodes)
                {
                    if (string.Equals(node.Name, name, StringComparison.Ordinal)) return node.Angle;
                }
            }
            return -90;
        }
    }
}