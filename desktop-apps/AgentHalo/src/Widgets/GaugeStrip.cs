using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace AgentHud
{
    // 一排细环形仪表：真实数值 + 270° 弧
    public sealed class GaugeStrip : FrameworkElement
    {
        public Color Accent = Color.FromRgb(0xE8, 0xE8, 0xE8);
        public bool Live;

        readonly string[] _labels = new string[4] { "", "", "", "" };
        readonly string[] _values = new string[4] { "--", "--", "--", "--" };
        readonly double[] _norms = new double[4];
        double _t;

        public void Set(int index, string label, string value, double norm)
        {
            if (index < 0 || index > 3) return;
            _labels[index] = label;
            _values[index] = value;
            _norms[index] = norm < 0 ? 0 : (norm > 1 ? 1 : norm);
        }

        public void Advance(double dt) { _t += dt; InvalidateVisual(); }

        protected override void OnRender(DrawingContext dc)
        {
            double w = RenderSize.Width, h = RenderSize.Height;
            if (w <= 0 || h <= 0) return;

            double cell = w / 4.0;
            double r = Math.Min(cell * 0.34, h * 0.30);
            double cy = h * 0.56;
            double glow = Live ? 1.0 : 0.55;

            for (int i = 0; i < 4; i++)
            {
                double cx = cell * (i + 0.5);
                var c = new Point(cx, cy);

                // 底弧
                Arc(dc, c, r, 135, 405, Pen(Color.FromArgb(34, Accent.R, Accent.G, Accent.B), 1.6));

                // 刻度点
                for (int k = 0; k <= 12; k++)
                {
                    double a = (135 + 270.0 * k / 12) * Math.PI / 180.0;
                    var p0 = new Point(c.X + Math.Cos(a) * (r + 5), c.Y + Math.Sin(a) * (r + 5));
                    var p1 = new Point(c.X + Math.Cos(a) * (r + (k % 3 == 0 ? 8 : 6.5)), c.Y + Math.Sin(a) * (r + (k % 3 == 0 ? 8 : 6.5)));
                    dc.DrawLine(Pen(Color.FromArgb(k % 3 == 0 ? (byte)44 : (byte)22, Accent.R, Accent.G, Accent.B), 1), p0, p1);
                }

                // 数值弧（带一点点呼吸）
                double v = _norms[i];
                if (v > 0.004)
                {
                    double pulse = 1.0 + 0.05 * Math.Sin(_t * 2.1 + i);
                    Arc(dc, c, r, 135, 135 + 270.0 * v * pulse,
                        Pen(Color.FromArgb((byte)(150 * glow), Accent.R, Accent.G, Accent.B), 2.2));
                    Arc(dc, c, r, 135, 135 + 270.0 * v * pulse,
                        Pen(Color.FromArgb((byte)(26 * glow), Accent.R, Accent.G, Accent.B), 7));
                }

                // 指针头
                double ah = (135 + 270.0 * v) * Math.PI / 180.0;
                var hp = new Point(c.X + Math.Cos(ah) * r, c.Y + Math.Sin(ah) * r);
                double ra = 1.8 + 0.5 * Math.Sin(_t * 3.0 + i);
                dc.DrawEllipse(Brush(Color.FromArgb((byte)(230 * glow), Accent.R, Accent.G, Accent.B)), null, hp, ra, ra);

                // 中心数值
                Text(dc, _values[i], c.X, c.Y - 3, 13.5, 0.94f, true);
                // 标签
                Text(dc, _labels[i], c.X, cy + r + 12, 7.6, 0.34f, false);
            }
        }

        void Text(DrawingContext dc, string s, double cx, double cy, double size, float alpha, bool bold)
        {
            if (string.IsNullOrEmpty(s)) return;
            var ft = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Consolas"), FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal),
                size, Brush(Color.FromArgb((byte)(alpha * 255), Accent.R, Accent.G, Accent.B)), 1.0);
            dc.DrawText(ft, new Point(cx - ft.Width / 2, cy - ft.Height / 2));
        }

        static SolidColorBrush Brush(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        static Pen Pen(Color c, double t) { var p = new Pen(Brush(c), t); p.Freeze(); return p; }

        static void Arc(DrawingContext dc, Point c, double r, double a0, double a1, Pen pen)
        {
            double s = a0 * Math.PI / 180.0, e = a1 * Math.PI / 180.0;
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(new Point(c.X + Math.Cos(s) * r, c.Y + Math.Sin(s) * r), false, false);
                ctx.ArcTo(new Point(c.X + Math.Cos(e) * r, c.Y + Math.Sin(e) * r), new Size(r, r), 0,
                    (a1 - a0) > 180, SweepDirection.Clockwise, true, false);
            }
            g.Freeze();
            dc.DrawGeometry(null, pen, g);
        }
    }
}
