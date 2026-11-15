using System;
using System.Windows;
using System.Windows.Media;

namespace AgentHud
{
    // 底部窄波形带：token/s 的实时曲线，带辉光与镜像填充
    public sealed class WaveStrip : FrameworkElement
    {
        const int N = 120;
        readonly double[] _v = new double[N];
        int _head;
        double _t;
        public Color Accent = Color.FromRgb(0xE8, 0xE8, 0xE8);
        public bool Live;

        public void Push(double v)
        {
            if (v < 0) v = 0;
            if (v > 1) v = 1;
            _head = (_head + 1) % N;
            _v[_head] = v;
        }

        public void Step(double dt)
        {
            _t += dt;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w <= 2 || h <= 2) return;
            double acc = Live ? 1.0 : 0.55;
            double mid = h * 0.58;

            // 基线
            dc.DrawLine(Pen(Color.FromArgb((byte)(26 * acc), Accent.R, Accent.G, Accent.B), 1),
                new Point(0, Math.Round(mid) + 0.5), new Point(w, Math.Round(mid) + 0.5));

            // 竖向刻度网格
            for (double x = 0; x < w; x += 24)
            {
                dc.DrawLine(Pen(Color.FromArgb((byte)(10 * acc), Accent.R, Accent.G, Accent.B), 1),
                    new Point(Math.Round(x) + 0.5, 0), new Point(Math.Round(x) + 0.5, h));
            }

            // 曲线
            var geo = new StreamGeometry();
            using (var g = geo.Open())
            {
                bool first = true;
                for (int i = 0; i < N; i++)
                {
                    int idx = (_head + 1 + i) % N;
                    double x = (double)i / (N - 1) * w;
                    double y = mid - _v[idx] * (h * 0.42);
                    if (first) { g.BeginFigure(new Point(x, y), false, false); first = false; }
                    else g.LineTo(new Point(x, y), true, false);
                }
            }
            geo.Freeze();

            var glow = Pen(Color.FromArgb((byte)(Math.Min(1, 0.10 * acc) * 255), Accent.R, Accent.G, Accent.B), 5.0);
            var line = Pen(Color.FromArgb((byte)(Math.Min(1, 0.85 * acc) * 255), Accent.R, Accent.G, Accent.B), 1.2);
            dc.DrawGeometry(null, glow, geo);
            dc.DrawGeometry(null, line, geo);

            // 末端亮点
            double lx = w - 1, ly = mid - _v[_head] * (h * 0.42);
            dc.DrawEllipse(Brush(Color.FromArgb(220, Accent.R, Accent.G, Accent.B), 0.9 * acc), null, new Point(lx, ly), 2.2, 2.2);
            double pulse = 3.5 + 1.6 * Math.Sin(_t * 6.0);
            dc.DrawEllipse(Brush(Color.FromArgb(40, Accent.R, Accent.G, Accent.B), acc), null, new Point(lx, ly), pulse, pulse);
        }

        static Pen Pen(Color c, double th)
        {
            var p = new Pen(Brush(c, 1.0), th);
            p.Freeze();
            return p;
        }

        static Brush Brush(Color c, double a)
        {
            var b = new SolidColorBrush(Color.FromArgb((byte)(Math.Max(0, Math.Min(255, c.A * a))), c.R, c.G, c.B));
            b.Freeze();
            return b;
        }
    }
}
