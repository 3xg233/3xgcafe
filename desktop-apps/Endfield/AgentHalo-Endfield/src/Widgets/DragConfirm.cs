using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace AgentHud
{
    /// <summary>拖动确认条：按住把手从左拖到右端才触发，松手回弹。</summary>
    public sealed class DragConfirm : FrameworkElement
    {
        public event EventHandler Confirmed;

        Color _accent = Color.FromRgb(0xE8, 0xE8, 0xE8);
        public Color Accent { get { return _accent; } set { _accent = value; InvalidateVisual(); } }
        /// <summary>把手填充色（纸上=墨，黑坞上=信号黄）。</summary>
        public Color Fill = Color.FromRgb(0xFF, 0xFA, 0x00);
        /// <summary>把手上的符号色 / 文字色（与填充形成对比）。</summary>
        public Color Ink = Color.FromRgb(0x10, 0x10, 0x10);
        /// <summary>轨道与文字的基色。</summary>
        public Color Edge = Color.FromRgb(0x19, 0x19, 0x19);

        bool _locked;
        public bool Locked { get { return _locked; } set { if (_locked != value) { _locked = value; InvalidateVisual(); } } }
        public string Label = "按住拖动 → 提交";
        public string LockReason = "";
        public bool Armed { get { return _armed; } set { if (_armed != value) { _armed = value; InvalidateVisual(); } } }
        bool _armed;

        double _pos;          // 0..1
        bool _dragging;

        static readonly Typeface Tf = new Typeface(new FontFamily("Consolas"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        public DragConfirm()
        {
            Height = 30;
            SnapsToDevicePixels = true;
            Cursor = Cursors.Hand;
            MouseLeftButtonDown += OnDown;
            MouseMove += OnMove;
            MouseLeftButtonUp += OnUp;
            LostMouseCapture += delegate { _dragging = false; _pos = 0; InvalidateVisual(); };
        }

        public void Reset()
        {
            _dragging = false;
            _pos = 0;
            InvalidateVisual();
        }

        void OnDown(object s, MouseButtonEventArgs e)
        {
            if (Locked) return;
            _dragging = true;
            _pos = 0;
            CaptureMouse();
            InvalidateVisual();
        }

        void OnMove(object s, MouseEventArgs e)
        {
            if (!_dragging) return;
            double w = ActualWidth;
            if (w <= 0) return;
            double x = e.GetPosition(this).X;
            double travel = Math.Max(1, w - 30);
            _pos = Math.Max(0, Math.Min(1, (x - 17) / travel));
            InvalidateVisual();
            if (_pos >= 0.97)
            {
                _dragging = false;
                ReleaseMouseCapture();
                _pos = 0;
                InvalidateVisual();
                var h = Confirmed;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        void OnUp(object s, MouseButtonEventArgs e)
        {
            if (!_dragging) return;
            _dragging = false;
            ReleaseMouseCapture();
            _pos = 0;
            InvalidateVisual();
        }

        static Pen P(Color c, double th)
        {
            var p = new Pen(new SolidColorBrush(c), th);
            p.Freeze();
            return p;
        }

        static Brush B(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));   // 命中测试需要绘制内容
            if (w <= 0 || h <= 0) return;

            double a = Locked ? 0.20 : (0.55 + 0.45 * _pos + (_armed ? 0.45 : 0.0)); if (a > 1.0) a = 1.0;
            Color edge = Locked ? Color.FromRgb(0x6A, 0x6A, 0x62) : Edge;
            Color fill = Locked ? Color.FromRgb(0x6A, 0x6A, 0x62) : Fill;

            // 轨道：1px 边 + 极淡底，靠"边"而不是"卡片"成形
            dc.DrawRoundedRectangle(B(Color.FromArgb((byte)(_armed ? 0x40 : 0x12), edge.R, edge.G, edge.B)),
                P(Color.FromArgb((byte)((_armed ? 240 : 150) * a), edge.R, edge.G, edge.B), _armed ? 1.6 : 1),
                new Rect(0.5, 0.5, w - 1, h - 1), 0, 0);

            // 进度填充：信号黄的一条，表示"已经拖了多少"
            double travel = Math.Max(1, w - 30);
            double fillW = 21 + _pos * travel;
            if (_pos > 0.002)
            {
                dc.DrawRectangle(B(Color.FromArgb((byte)(70 * a), fill.R, fill.G, fill.B)), null,
                    new Rect(1, 1, Math.Max(0, fillW - 1), h - 2));
            }

            // 把手：纯色块 + 反色符号（纸上=墨块，黑坞上=黄块）
            var knob = new Rect(4 + _pos * travel, 4, 26, h - 8);
            dc.DrawRectangle(B(Color.FromArgb(0xFF, fill.R, fill.G, fill.B)), null, knob);
            var arrow = new FormattedText("\u25B6", System.Globalization.CultureInfo.InvariantCulture,
                System.Windows.FlowDirection.LeftToRight, Tf, 9, B(Ink), 1.0);
            dc.DrawText(arrow, new Point(knob.X + (knob.Width - arrow.Width) / 2, knob.Y + (knob.Height - arrow.Height) / 2));

            // 文字：锁定时给原因（灰），否则给动作（墨或纸色）
            string text = Locked && LockReason.Length > 0 ? LockReason : Label;
            Color tc = Locked ? Color.FromRgb(0x8A, 0x8A, 0x82) : edge;
            var ft = new FormattedText(text, System.Globalization.CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Consolas"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 9.5f,
                B(Color.FromArgb((byte)(Locked ? 0xC0 : 210 * a), tc.R, tc.G, tc.B)), 1.0);
            dc.DrawText(ft, new Point(40, (h - ft.Height) / 2));

        }
    }
}