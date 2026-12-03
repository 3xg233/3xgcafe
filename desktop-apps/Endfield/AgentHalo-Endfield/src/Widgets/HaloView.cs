using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace AgentHud
{
    public enum HudStatus { Thinking, Tool, Idle, Offline }

    public sealed class ToolNode
    {
        public string Name;
        public int Count;
        public double Angle;
    }

    /// <summary>
    /// 主体仪器：核心 + 编织环 + 轨道工具节点 + 内收脉冲 + 四角读数。
    /// </summary>
    public sealed class HaloView : FrameworkElement
    {
        // ---- 外部输入
        public double T;
        public double Speed = 0.3;
        public double Pulse;
        public double Pressure;
        public HudStatus Status = HudStatus.Idle;

        public string TopLabel = "STEP";
        public string BigText = "--";
        public string SubText = "TURN --";
        public string StatusText = "IDLE";

        public Color Accent = Color.FromRgb(0x19, 0x19, 0x19);   // 结构色：纸面上用墨
        public Color Work = Color.FromRgb(0xFF, 0xFA, 0x00);     // 信号色：只做"填充"，不做文字
        /// <summary>吃墨补偿：纸面需要更实的结构线（1.9），暗面接近原值（1.15）。</summary>
        public double Boost = 1.9;
        public List<ToolNode> Nodes = new List<ToolNode>();
        public string ActiveTool = "";

        // 四角读数
        public string Co1Label = "TOK/S", Co1 = "-";
        public string Co2Label = "CTX", Co2 = "-";
        public string Co3Label = "LLM", Co3 = "-";
        public string Co4Label = "REQ", Co4 = "-";

        public double Charge;
        public double Burst;
        public double SpokeLife;
        public double SpokeAngle;

        sealed class P { public double A; public double R; public double Life; public double Max; }
        readonly List<P> _pulses = new List<P>();

        public void Spoke(double deg) { SpokeAngle = deg; SpokeLife = 1.0; }

        public void PulseTool(double deg)
        {
            var p = new P();
            p.A = deg;
            p.R = 0;
            p.Max = 1.0;
            p.Life = 1.0;
            _pulses.Add(p);
            if (_pulses.Count > 24) _pulses.RemoveAt(0);
        }

        public void AdvancePulses(double dt)
        {
            for (int i = _pulses.Count - 1; i >= 0; i--)
            {
                var p = _pulses[i];
                p.Life -= dt * 1.15;
                p.R = 1.0 - p.Life;
                if (p.Life <= 0) { _pulses.RemoveAt(i); continue; }
                _pulses[i] = p;
            }
        }

        // ---- 绘制
        protected override void OnRender(DrawingContext dc)
        {
            double w = RenderSize.Width, h = RenderSize.Height;
            if (w < 40 || h < 40) return;

            bool live = Status == HudStatus.Thinking || Status == HudStatus.Tool;
            double glow = live ? 1.0 : 0.35;

            double R = Math.Min(w, h) / 2.0 - 62;
            if (R < 40) R = Math.Min(w, h) / 2.0 - 26;
            var c = new Point(w / 2.0, h / 2.0);

            // 径向晕光
            var rg = new RadialGradientBrush(Paint(4 + 6 * glow), Paint(0));   // 纸面上不做"发光圆盘"，只留极轻的层
            rg.Freeze();
            dc.DrawEllipse(rg, null, c, R * 1.3, R * 1.3);

            // 放射细线
            for (int i = 0; i < 24; i++)
            {
                double a = i * 15 * Math.PI / 180.0;
                dc.DrawLine(Pn(Paint(7), 1),
                    new Point(c.X + Math.Cos(a) * R * 0.60, c.Y + Math.Sin(a) * R * 0.60),
                    new Point(c.X + Math.Cos(a) * (R + 5), c.Y + Math.Sin(a) * (R + 5)));
            }

            // ---- 雷达扫描楔形（圆内缓慢旋转的扇区） ----
            double sweepA = (T * 14.0) % 360.0;
            for (int i = 0; i < 18; i++)
            {
                double d0 = sweepA - 46.0 + i * 2.4;
                double op = 0.0016 * i * i * (live ? 1.0 : 0.45);
                if (op > 0.22) op = 0.22;
                Arc(dc, c, R * 0.46, d0, d0 + 2.5, Pn(Paint(op), R * 0.32));
            }

            // 节点轨道（短弧虚线）
            for (int i = 0; i < 96; i++)
            {
                if (i % 2 == 0) continue;
                double a0 = i * 3.75, a1 = a0 + 1.9;
                Arc(dc, c, R + 26, a0, a1, Pn(Paint(16), 1));
            }

            // 刻度环
            for (int i = 0; i < 96; i++)
            {
                double a = i * 3.75 * Math.PI / 180.0;
                bool major = (i % 8 == 0);
                double r0 = R + 8, r1 = R + (major ? 17 : 12);
                dc.DrawLine(Pn(Paint(major ? 60 : 22), major ? 1.2 : 1),
                    new Point(c.X + Math.Cos(a) * r0, c.Y + Math.Sin(a) * r0),
                    new Point(c.X + Math.Cos(a) * r1, c.Y + Math.Sin(a) * r1));
            }

            // 基准圆
            dc.DrawEllipse(null, Pn(Paint(48), 1), c, R, R);

            // 编织数据块
            for (int i = 0; i < 40; i++)
            {
                double a0 = i * 9.0, span = 2.0 + 8.0 * Frac(i * 0.618);
                double th = 1.2 + 4.8 * Frac(i * 0.317);
                double rr = (i % 3 == 0) ? R * 0.985 : R * 0.93;
                double al = (18 + 46 * Frac(i * 0.771)) * glow;
                Arc(dc, c, rr, a0, a0 + span, Pn(Paint(al), th));
            }

            // 旋转弧
            AnimArc(dc, c, R * 0.86, T * (38 + 70 * Speed), 62 + 26 * Math.Sin(T * 0.7), 1.7, 0.95 * glow, true);
            AnimArc(dc, c, R * 0.77, -T * (22 + 40 * Speed) + 130, 26 + 12 * Math.Sin(T * 0.9 + 1), 1.1, 0.5, false);
            AnimArc(dc, c, R * 0.68, T * (10 + 12 * Speed) + 300, 120, 0.9, 0.18, false);

            // 内层细刻度
            for (int i = 0; i < 48; i++)
            {
                double a = i * 7.5 * Math.PI / 180.0;
                double r0 = R * 0.50, r1 = r0 + ((i % 4 == 0) ? 4.0 : 2.0);
                dc.DrawLine(Pn(Cc(((i % 4 == 0) ? 20.0 : 10.0), Accent), 1),
                    new Point(c.X + Math.Cos(a) * r0, c.Y + Math.Sin(a) * r0),
                    new Point(c.X + Math.Cos(a) * r1, c.Y + Math.Sin(a) * r1));
            }

            // 上下文量条：终端式分段条，一格一格数出来的"占了多少"，取代原来的连续弧
            DrawLevelBar(dc, c, R, glow);

            // 事件辐条
            if (SpokeLife > 0.01)
            {
                for (int i = 0; i < 12; i++)
                {
                    double f0 = i / 12.0;
                    double op3 = 0.30 * SpokeLife * (1 - f0) * (1 - f0);
                    Arc(dc, c, R * (0.36 + 0.56 * f0), SpokeAngle - 1.5, SpokeAngle + 1.5, Pn(Paint(op3), 1.3));
                }
            }

            DrawNodes(dc, c, R, live);
            DrawPulses(dc, c, R);
            DrawCenter(dc, c, R);
            // ---- 充能弧（发送前） ----
            if (Charge > 0.001)
            {
                for (int ti = 0; ti < 96; ti++)
                {
                    double ta = ti * 3.75 * Math.PI / 180.0;
                    var tp0 = new Point(c.X + Math.Cos(ta) * (R + 8), c.Y + Math.Sin(ta) * (R + 8));
                    var tp1 = new Point(c.X + Math.Cos(ta) * (R + 17), c.Y + Math.Sin(ta) * (R + 17));
                    dc.DrawLine(Pn(Paint(0.45 * Charge), 1.6), tp0, tp1);
                }
                double sweep = 360.0 * Charge;
                dc.DrawEllipse(Br(Paint(0.10 * Charge)), null, c, R * Charge, R * Charge);
                Arc(dc, c, R + 13, -90, -90 + sweep, Pn(Paint(0.30 * Charge), 20.0));
                Arc(dc, c, R + 13, -90, -90 + sweep, Pn(Paint(0.55 + 0.45 * Charge), 7.5));
                Arc(dc, c, R * 0.62, -90, -90 + sweep, Pn(Paint(0.10 + 0.30 * Charge), R * 0.42));
            }

            // ---- 爆发（发出 / 收回） ----
            if (Burst > 0.001)
            {
                for (int i = 0; i < 3; i++)
                {
                    double rr = R * (0.92 + 0.34 * (1 - Burst)) + i * 12;
                    dc.DrawEllipse(null, Pn(Cc(0.26 * Burst * (1 - i * 0.3), Accent), 1.5), c, rr, rr);
                }
                for (int i = 0; i < 36; i++)
                {
                    double a = i * 10.0 + (1 - Burst) * 46;
                    double r0 = R * 0.94;
                    double r1 = r0 + 54 * (1 - Burst) + 8;
                    double ar = a * Math.PI / 180.0;
                    dc.DrawLine(Pn(Paint(0.50 * Burst), 1.2),
                        new Point(c.X + Math.Cos(ar) * r0, c.Y + Math.Sin(ar) * r0),
                        new Point(c.X + Math.Cos(ar) * r1, c.Y + Math.Sin(ar) * r1));
                }
            }

            DrawCallouts(dc, c, R);
        }

        void DrawNodes(DrawingContext dc, Point c, double R, bool live)
        {
            if (Nodes == null || Nodes.Count == 0) return;
            double ring = R + 26;
            var active = (ActiveTool ?? "").ToLowerInvariant();

            foreach (var n in Nodes)
            {
                double a = n.Angle * Math.PI / 180.0;
                double x = c.X + Math.Cos(a) * ring;
                double y = c.Y + Math.Sin(a) * ring;
                bool hot = active.Length > 0 && n.Name != null && n.Name.ToLowerInvariant() == active;

                dc.DrawLine(Pn(Paint(hot ? 90 : 26), 1),
                    new Point(c.X + Math.Cos(a) * (R + 3), c.Y + Math.Sin(a) * (R + 3)),
                    new Point(x, y));

                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(x, y - 3.4), true, true);
                    ctx.LineTo(new Point(x + 3.4, y), true, false);
                    ctx.LineTo(new Point(x, y + 3.4), true, false);
                    ctx.LineTo(new Point(x - 3.4, y), true, false);
                }
                g.Freeze();
                dc.DrawGeometry(hot ? Br(Paint(235)) : Br(Paint(120)), null, g);

                if (hot && live)
                {
                    double pr = 6 + 5 * (0.5 + 0.5 * Math.Sin(T * 5.0));
                    dc.DrawEllipse(null, Pn(Paint(70), 1), new Point(x, y), pr, pr);
                }

                string label = (n.Name ?? "?").ToLowerInvariant();
                if (label.Length > 11) label = label.Substring(0, 11);
                string cnt = "\u00D7" + n.Count.ToString(CultureInfo.InvariantCulture);

                var ft = Text(label, 8.6, hot ? Paint(230) : Paint(105));
                var fc = Text(cnt, 8.0, Paint(hot ? 150 : 70));

                double lx, ly;
                double ca = Math.Cos(a);
                if (ca > 0.18) { lx = x + 8; ly = y - 6; }
                else if (ca < -0.18) { lx = x - 8 - ft.Width; ly = y - 6; }
                else { lx = x - ft.Width / 2; ly = (Math.Sin(a) < 0 ? y - 17 : y + 6); }

                lx = Math.Max(2, Math.Min(RenderSize.Width - ft.Width - 2, lx));
                dc.DrawText(ft, new Point(lx, ly));
                dc.DrawText(fc, new Point(lx, ly + 9.5));
            }
        }

        /// <summary>
        /// 上下文量条：横向 32 格，填满部分是信号黄。终末地式的"量值"写法——
        /// 不是一段平滑的弧，而是一格一格数出来的。
        /// </summary>
        // 纸面比暗面吃墨：同一处结构在纸上要更实，统一放大后再封顶。
        Color Paint(double a) { return Cc(Math.Min(255.0, a * Boost), Accent); }

        void DrawLevelBar(DrawingContext dc, Point c, double R, double glow)
        {
            const int cells = 32;
            double left = c.X - R * 0.62;
            double cellW = (R * 1.24) / cells;
            double barH = 8.0;
            double y = c.Y + 58.0;

            double v = Math.Max(0, Math.Min(1, Pressure));
            int filled = (int)Math.Round(v * cells);

            for (int n = 0; n < cells; n++)
            {
                double w = cellW - 1.8;
                if (w <= 0.6) continue;
                bool on = n < filled;
                // Cc 的 alpha 是 0..255，这里换算
                double a = (on ? (0.55 + 0.45 * glow) : 0.20) * 255.0;
                dc.DrawRectangle(Br(Cc(a, on ? Work : Accent)), null, new Rect(left + n * cellW, y, w, barH));
            }
        }

        void DrawPulses(DrawingContext dc, Point c, double R)
        {
            foreach (var p in _pulses)
            {
                double a = p.A * Math.PI / 180.0;
                double rr = (R + 26) - p.R * (R + 26 - R * 0.3);
                double al = 200 * p.Life * p.Life;
                var pt = new Point(c.X + Math.Cos(a) * rr, c.Y + Math.Sin(a) * rr);
                dc.DrawEllipse(Br(Paint(al)), null, pt, 1.9, 1.9);
                double rr2 = rr + 7 + 8 * p.R;
                dc.DrawLine(Pn(Paint(al * 0.45), 1.2), pt,
                    new Point(c.X + Math.Cos(a) * rr2, c.Y + Math.Sin(a) * rr2));
            }
        }

        void DrawCenter(DrawingContext dc, Point c, double R)
        {
            // 微标签：大写 + 字距（WPF 没有 letter-spacing，用细空格模拟 +.14em）
            var tl = Text(Track(TopLabel), 8.0, Paint(150));
            dc.DrawText(tl, new Point(c.X - tl.Width / 2, c.Y - 52));

            // 展示数字：窄体大字（Endfield 的"超大分区编号"语言），墨色、紧字距
            var bt = Text(BigText, 62, Paint(255));
            bt.SetFontFamily(new FontFamily("Arial Narrow, Roboto Condensed, Segoe UI"));
            bt.SetFontWeight(FontWeights.Bold);
            dc.DrawText(bt, new Point(c.X - bt.Width / 2, c.Y - 44));

            // 数字下的一条细测量线，向右延伸到环外并挂一个小标签 —— "被测量"的姿态
            double ly = c.Y + 26.0;
            dc.DrawLine(Pn(Paint(60), 1), new Point(c.X - 26, ly), new Point(c.X + R * 0.86, ly));
            dc.DrawLine(Pn(Paint(60), 1), new Point(c.X + R * 0.86, ly - 4), new Point(c.X + R * 0.86, ly + 4));
            var gl = Text(Track(SubText), 7.6, Paint(120));
            dc.DrawText(gl, new Point(c.X - gl.Width / 2, c.Y + 32));

            var sst = Text(StatusText, 9.6, Paint(235));
            dc.DrawText(sst, new Point(c.X - sst.Width / 2, c.Y + 48));
        }

        /// <summary>把 3~6 个字母的微标签拉开字距：A B C。</summary>
        internal static string Track(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length > 6) return s;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0) sb.Append((char)0x2009);   // THIN SPACE
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        void DrawCallouts(DrawingContext dc, Point c, double R)
        {
            double x0 = c.X - R - 30, x1 = c.X + R + 30;
            CornerText(dc, Co1Label, Co1, x0, c.Y - R - 24, false);
            CornerText(dc, Co2Label, Co2, x1, c.Y - R - 24, true);
            CornerText(dc, Co3Label, Co3, x0, c.Y + R + 2, false);
            CornerText(dc, Co4Label, Co4, x1, c.Y + R + 2, true);
        }

        void CornerText(DrawingContext dc, string label, string val, double x, double y, bool right)
        {
            var fl = Text(label, 8.0, Paint(95));
            var fv = Text(val, 12.0, Paint(215));
            double lx = right ? x - fl.Width : x;
            double vx = right ? x - fv.Width : x;
            dc.DrawLine(Pn(Paint(40), 1), new Point(x, y), new Point(right ? x - 26 : x + 26, y));
            dc.DrawText(fl, new Point(lx, y + 4));
            dc.DrawText(fv, new Point(vx, y + 14));
        }

        // ---- 工具
        void AnimArc(DrawingContext dc, Point c, double r, double startDeg, double spanDeg, double th, double a, bool withGlow)
        {
            if (a <= 0.01) return;
            if (withGlow)
            {
                int n = 10;
                for (int i = 0; i < n; i++)
                {
                    double f0 = (double)i / n, f1 = (i + 1) / n;
                    double aa = a * (0.18 + 0.82 * f0 * f0);
                    Arc(dc, c, r, startDeg + spanDeg * f0, startDeg + spanDeg * f1,
                        Pn(Paint(aa * 255), th * (1.0 + 0.5 * (1 - f0))));
                }
                double ah = (startDeg + spanDeg) * Math.PI / 180.0;
                var hp = new Point(c.X + r * Math.Cos(ah), c.Y + r * Math.Sin(ah));
                dc.DrawEllipse(Br(Paint(a * 0.9 * 255)), null, hp, th * 1.5, th * 1.5);
                Arc(dc, c, r, startDeg + spanDeg * 0.5, startDeg + spanDeg, Pn(Paint(a * 0.10 * 255), th * 6.0));
            }
            else
            {
                Arc(dc, c, r, startDeg, startDeg + spanDeg, Pn(Paint(a * 255), th));
            }
        }

        static void Arc(DrawingContext dc, Point c, double r, double a0Deg, double a1Deg, Pen pen)
        {
            if (Math.Abs(a1Deg - a0Deg) < 0.4) return;
            if (Math.Abs(a1Deg - a0Deg) >= 359.0) { dc.DrawEllipse(null, pen, c, r, r); return; }
            double a0 = a0Deg * Math.PI / 180.0, a1 = a1Deg * Math.PI / 180.0;
            var p0 = new Point(c.X + r * Math.Cos(a0), c.Y + r * Math.Sin(a0));
            var p1 = new Point(c.X + r * Math.Cos(a1), c.Y + r * Math.Sin(a1));
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(p0, false, false);
                ctx.ArcTo(p1, new Size(r, r), 0, Math.Abs(a1Deg - a0Deg) > 180,
                    a1Deg > a0Deg ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, false);
            }
            g.Freeze();
            dc.DrawGeometry(null, pen, g);
        }

        static double Frac(double v) { return v - Math.Floor(v); }

        static Color Cc(double alpha, Color baseColor)
        {
            int a = (int)Math.Max(0, Math.Min(255, alpha));
            return Color.FromArgb((byte)a, baseColor.R, baseColor.G, baseColor.B);
        }

        static Pen Pn(Color c, double th)
        {
            var b = new SolidColorBrush(c); b.Freeze();
            var p = new Pen(b, th); p.Freeze();
            return p;
        }

        static Brush Br(Color c)
        {
            var b = new SolidColorBrush(c); b.Freeze();
            return b;
        }

        static readonly Typeface Mono = new Typeface("Consolas");

        static FormattedText Text(string s, double size, Color c)
        {
            return new FormattedText(s ?? "", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                Mono, size, Br(c), 1.0);
        }
    }
}