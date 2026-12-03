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
    /// 悬浮窗：一个纯粹的"组合层"。
    ///
    /// 它只做四件事：
    ///   1. 搭出窗口与版面（具体控件由 HudChrome 造，视觉由 HaloView / GaugeStrip / WaveStrip 画）；
    ///   2. 跑唯一的一个时钟（Layout.FrameMs），把数据刷新、闸门检查、动画推进都挂在这条时间线上；
    ///   3. 把 SessionStore 的快照映射到控件文字；
    ///   4. 把 SendFlow 的状态映射到颜色、状态词与动画。
    ///
    /// 它不解析 JSON（SessionStore）、不碰 Win32（Sender）、不写状态机（SendFlow）、
    /// 不存配置（UserSettings）、不建菜单（HudMenu）、不建控件（HudChrome）。
    /// </summary>
    public sealed partial class HudWindow : Window, IHudHost
    {
        public const double W = Layout.Width;
        public double H = 792;

        const int HotkeyToggle = 0xB10;
        const int HotkeyPeek = 0xB11;

        readonly bool _renderMode;
        readonly SessionStore _store = new SessionStore();
        readonly UserSettings _settings;

        HudChrome _ui;
        HaloView _halo;
        GaugeStrip _gauge;
        WaveStrip _wave;
        SendFlow _flow;
        HotKeys _hotkeys;
        DispatcherTimer _clock;

        Grid _root;
        Path _surface;
        Border _flashLayer;

        DateTime _lastFrame = DateTime.UtcNow;
        double _dataAcc, _gateAcc;
        double _flash, _pulse, _speedTarget = 0.2;
        int _lastTurn, _doneTurn = -1;
        DateTime _summaryUntil;
        bool _working, _peeked;
        int _lastSeq = -1;
        string _lastSummary = "";

        public HudWindow(bool renderMode)
        {
            _renderMode = renderMode;
            _settings = UserSettings.Load();
            Palette.ApplyTheme(true);   // 只保留墨面   // 主题必须在造控件之前定下来
            SendJournal.Step("theme: dark=" + _settings.Dark + " applied=" + Palette.IsDark + " back=#" + Palette.Back.R.ToString("X2") + Palette.Back.G.ToString("X2") + Palette.Back.B.ToString("X2") + " ink=#" + Palette.Ink.R.ToString("X2") + Palette.Ink.G.ToString("X2") + Palette.Ink.B.ToString("X2"));

            double work = SystemParameters.WorkArea.Height;
            H = Math.Max(520, Math.Min(work - 16, Layout.Height(work) + 12));

            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = _settings.Topmost;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = W;
            Height = H;
            Opacity = Math.Max(0.4, Math.Min(1.0, _settings.Opacity));
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);

            Left = _settings.Left;
            Top = _settings.Top;
            ClampToScreen();

            _flow = new SendFlow(_store, IntPtr.Zero);
            _flow.PhaseChanged += OnPhaseChanged;
            _flow.ChargeChanged += OnCharge;
            _flow.Flash += OnFlash;
            _flow.Burst += OnBurst;
            _flow.SummaryReady += ReceiveFx;

            Content = BuildUI();
            Loaded += OnLoaded;
            Deactivated += OnDeactivated;
        }

        // ================================================================== 版面
        /// <summary>把背景浓度刷到切角底板上（底板是几何图形，不能靠 Grid.Background 铺色）。</summary>
        void ApplySurface()
        {
            if (_surface == null) return;
            _surface.Fill = new SolidColorBrush(Palette.Alpha(Palette.Back, _settings.BgAlpha / 255.0));
            // 夜间：黑底黑影看不见，用 1px 亮边交代卡片边界
            if (Palette.IsDark)
            {
                _surface.Stroke = Palette.AlphaBrush(Palette.Ink, 0.12);
                _surface.StrokeThickness = 1.0;
            }
            else
            {
                _surface.Stroke = null;
            }
        }

        FrameworkElement BuildUI()
        {
            _root = new Grid();
            _root.Background = Brushes.Transparent;

            // 终末地式切角底板：右上、左下各切一刀
            // 卡面内缩 6px：右侧与下方留给落影，避免被窗口边缘裁掉
            // 卡面内缩 6px：右侧与下方留给落影，避免被窗口边缘裁掉
            const double Inset = 6.0;

            // 硬投影：偏移 6px、无模糊、低透明度。终末地的"仪器阴影"是硬边的，不是柔和光晕。
            // 卡面右/下各留 12px，投影才有地方落地；用 RenderTransform 偏移，不干扰布局。
            var shadow = new Path
            {
                Data = HudChrome.CutRect(W - Inset * 2, H - Inset * 2, 16),
                Stretch = Stretch.Fill,
                Margin = new Thickness(0, 0, Inset * 2, Inset * 2),
                Fill = new SolidColorBrush(Color.FromArgb(0x30, 0, 0, 0)),
                IsHitTestVisible = false,
                RenderTransform = new TranslateTransform(Inset, Inset)
            };
            _root.Children.Add(shadow);

            _surface = new Path
            {
                Data = HudChrome.CutRect(W - Inset * 2, H - Inset * 2, 16),
                Stretch = Stretch.Fill,
                Margin = new Thickness(0, 0, Inset * 2, Inset * 2),
                IsHitTestVisible = false
            };
            _root.Children.Add(_surface);
            ApplySurface();

            var scrim = new Rectangle { Fill = HudChrome.Scanlines(), IsHitTestVisible = false };
            _root.Children.Add(scrim);

            var body = new Grid();
            body.Margin = new Thickness(Layout.SideMargin + 6, Layout.TopMargin + 6, Layout.SideMargin + 18, Layout.BottomMargin + 18);
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.HeaderRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.RuleRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.HaloHeight) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.RuleRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.GaugeRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.RuleRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.WaveRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.RuleRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.ActRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.RuleRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.NowRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.RuleRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.SummaryRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.RuleRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.TickerRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.RuleRow) });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.FooterRow) });

            _ui = HudChrome.Build(W - Layout.SideMargin * 2, OnInputChanged);
            _ui.Confirm.Confirmed += OnConfirmDragged;
            if (_renderMode && Environment.GetEnvironmentVariable("AH_ACT") != null) _ui.Input.Text = Environment.GetEnvironmentVariable("AH_ACT");

            body.Children.Add(Place(_ui.Header, 0));

            _halo = new HaloView();
            body.Children.Add(Place(_halo, 2));

            _gauge = new GaugeStrip();
            body.Children.Add(Place(_gauge, 4));

            _wave = new WaveStrip();
            body.Children.Add(Place(_wave, 6));

            body.Children.Add(Place(_ui.ActSection, 8));
            body.Children.Add(Place(_ui.NowSection, 10));
            body.Children.Add(Place(_ui.SummarySection, 12));
            body.Children.Add(Place(_ui.TickerHost, 14));
            body.Children.Add(Place(_ui.FooterSection, 16));

            foreach (int row in new[] { 1, 3, 5, 7, 9, 11, 13, 15 })
            {
                body.Children.Add(Place(HudChrome.Rule(), row));
            }

            _root.Children.Add(body);
            AddCorners(_root);

            _flashLayer = new Border { IsHitTestVisible = false, Background = Brushes.White, Opacity = 0 };
            _root.Children.Add(_flashLayer);

            _root.MouseLeftButtonDown += OnRootMouseDown;
            _root.ContextMenuOpening += (s, e) => { _root.ContextMenu = HudMenu.Build(this); };
            _root.ContextMenu = HudMenu.Build(this);
            return _root;
        }

        static FrameworkElement Place(UIElement element, int row)
        {
            var fe = element as FrameworkElement;
            if (fe != null) Grid.SetRow(fe, row);
            return element as FrameworkElement;
        }

        static void AddCorners(Grid root)
        {
            var tl = HudChrome.Corner("\u250C");
            tl.HorizontalAlignment = HorizontalAlignment.Left;
            tl.VerticalAlignment = VerticalAlignment.Top;
            tl.Margin = new Thickness(4, 2, 0, 0);

            var tr = HudChrome.Corner("\u2510");
            tr.HorizontalAlignment = HorizontalAlignment.Right;
            tr.VerticalAlignment = VerticalAlignment.Top;
            tr.Margin = new Thickness(0, 2, 4, 0);

            var bl = HudChrome.Corner("\u2514");
            bl.HorizontalAlignment = HorizontalAlignment.Left;
            bl.VerticalAlignment = VerticalAlignment.Bottom;
            bl.Margin = new Thickness(5, 0, 0, 3);

            var br = HudChrome.Corner("\u2518");
            br.HorizontalAlignment = HorizontalAlignment.Right;
            br.VerticalAlignment = VerticalAlignment.Bottom;
            br.Margin = new Thickness(0, 0, 5, 3);

            root.Children.Add(tl);
            root.Children.Add(tr);
            root.Children.Add(bl);
            root.Children.Add(br);
        }

        // ================================================================ 生命周期
        void OnLoaded(object sender, RoutedEventArgs e)
        {
            ReassertTopmost();

            var source = (HwndSource)PresentationSource.FromVisual(this);
            IntPtr hwnd = source == null ? IntPtr.Zero : source.Handle;
            _flow.SetHudHandle(hwnd);

            if (!_renderMode && hwnd != IntPtr.Zero)
            {
                _hotkeys = new HotKeys(hwnd);
                _hotkeys.Register(HotkeyToggle, ModifierKeys.Control | ModifierKeys.Alt, Key.H, ToggleVisible);
                _hotkeys.Register(HotkeyPeek, ModifierKeys.Alt | ModifierKeys.Shift, Key.S, PeekOrRetract);

                ResumePending();
            ToolIpc.Start(() => BuildDetail(), () => IsVisible, IpcShow, IpcHide, IpcQuit);
                ToolIpc.Announce();
            }

            _clock = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(Layout.FrameMs) };
            _clock.Tick += (s, args) => Frame();
            _clock.Start();

            UpdateData();
        }

        void OnDeactivated(object sender, EventArgs e)
        {
            if (_peeked && !_settings.Topmost) EndPeek();
        }

        void ClampToScreen()
        {
            double vx = SystemParameters.VirtualScreenLeft;
            double vy = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth;
            double vh = SystemParameters.VirtualScreenHeight;
            if (double.IsNaN(Left) || Left < vx - 40 || Left > vx + vw - 80) Left = vx + 24;
            if (double.IsNaN(Top) || Top < vy - 20 || Top > vy + vh - 80) Top = vy + 24;
        }

        // ==================================================================== 时钟
        void Frame()
        {
            var now = DateTime.UtcNow;
            double dt = (now - _lastFrame).TotalSeconds;
            _lastFrame = now;
            if (dt <= 0 || dt > 0.5) dt = 0.04;

            _dataAcc += dt;
            _gateAcc += dt;

            if (_dataAcc >= Layout.DataSeconds)
            {
                _dataAcc = 0;
                UpdateData();
            }
            if (_gateAcc >= Layout.GateSeconds)
            {
                _gateAcc = 0;
                if (!_renderMode) UpdateGate();
            }

            Animate(dt);
        }


        // ================================================================== 数据
        public void UpdateData()
        {
            _store.Refresh(0);
            ApplySnapshot(_store.Current);
        }







        // =================================================================== 闸门
        void UpdateGate()
        {
            if (_ui == null) return;

            var gate = Sender.Check(Handle());
            bool allow = Sender.AllowSend(gate) && !_flow.Busy;

            _ui.Confirm.Locked = !allow;
            _ui.Confirm.LockReason = _flow.Busy
                ? "\u53d1\u9001\u4e2d\u2026"
                : (allow ? "" : (gate.Minimized ? "\u5c06\u5148\u5524\u51fa DSH" : (gate.Reason ?? "")));

            if (_flow.Busy) return;

            _ui.ActStatus.Text = allow
                ? (gate.Minimized ? "READY \u00B7 \u5c06\u5148\u5524\u51fa" : "READY \u00B7 \u5360\u6ee1\u5c4f\u5e55 \u00B7 \u540c\u5c4f")
                : "LOCKED \u00B7 " + (gate.Reason ?? "");
            _ui.ActStatus.Foreground = allow ? Palette.FaintBrush : Palette.DimBrush;
        }

        IntPtr Handle()
        {
            var source = (HwndSource)PresentationSource.FromVisual(this);
            return source == null ? IntPtr.Zero : source.Handle;
        }

        // ================================================================== 发送
        void OnInputChanged()
        {
            if (_flow.Busy) return;
            _ui.ActStatus.Text = string.IsNullOrEmpty(_ui.Input.Text)
                ? "READY"
                : "CONFIRM \u00B7 \u62d6\u4f4f\u786e\u8ba4\u6761\u63d0\u4ea4";
            _ui.Confirm.Armed = !string.IsNullOrEmpty(_ui.Input.Text);
        }

        void OnConfirmDragged(object sender, EventArgs e) { SendJournal.Step("confirm dragged"); SubmitAsync(); }

        async void SubmitAsync()
        {
            if (_flow.Busy) return;

            string text = _ui.Input.Text ?? "";
            if (text.Trim().Length == 0)
            {
                _ui.ActStatus.Text = "\u5148\u8f93\u5165\u6307\u4ee4";
                return;
            }

            _ui.Confirm.Armed = false;
            _sendStartedAt = DateTime.UtcNow;
            BringToFront();

            bool ok = await _flow.SubmitAsync(text);
            if (ok)
            {
                _ui.Input.Text = "";
            }
            _ui.Confirm.Armed = false;
        }

        DateTime _sendStartedAt;

        /// <summary>进程重启前若有一次发送正在等回答，接着等下去，别把摘要丢掉。</summary>
        async void ResumePending()
        {
            try { await _flow.ResumeAsync(); }
            catch (Exception ex) { SendJournal.Step("resume error: " + ex.Message); }
        }

        void OnPhaseChanged(SendPhase phase)
        {
            switch (phase)
            {
                case SendPhase.Charging:
                    ApplyAccent(true);
                    _ui.ActStatus.Text = "UPLINK 0%";
                    _ui.Confirm.Locked = true;
                    break;
                case SendPhase.Injecting:
                    _ui.ActStatus.Text = "INJECTING";
                    break;
                case SendPhase.Verifying:
                    _ui.ActStatus.Text = "SENT \u00B7 \u7b49\u5f85\u56de\u663e";
                    break;
                case SendPhase.Awaiting:
                    _ui.ActStatus.Text = "SENT \u00B7 \u7b49\u5f85\u56de\u7b54";
                    break;
                case SendPhase.Completed:
                    _ui.ActStatus.Text = "DONE \u00B7 \u5df2\u6536\u56de\u6458\u8981";
                    _ui.Confirm.Locked = false;
                    _doneTurn = _lastTurn;
                    ApplyAccent(false);
                    break;
                case SendPhase.Aborted:
                    _ui.ActStatus.Text = "ABORTED \u00B7 " + (_flow.Note ?? "");
                    _ui.Confirm.Locked = false;
                    FlashRefuse();
                    break;
                case SendPhase.Idle:
                    _ui.ActStatus.Text = "READY";
                    _ui.Confirm.Locked = false;
                    break;
            }
        }






        // ================================================================ 可见性
        void ToggleVisible()
        {
            if (Visibility == Visibility.Visible) Hide();
            else { Show(); BringToFront(); }
        }

        public bool Dark
        {
            get { return _settings.Dark; }
            set { _settings.Dark = value; }
        }

        /// <summary>换主题要重建全部控件：交给新进程做，旧进程退场。</summary>
        public void Restart()
        {
            try
            {
                string exe = System.Reflection.Assembly.GetEntryAssembly().Location;
                var psi = new System.Diagnostics.ProcessStartInfo("cmd.exe",
                    "/c ping 127.0.0.1 -n 3 >nul & start \"\" \"" + exe + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception) { }
            Application.Current.Shutdown();
        }
        public bool Pinned { get { return _peeked; } }

        void BringToFront()
        {
            _peeked = true;
            Show();
            Topmost = true;
            Activate();
        }

        void EndPeek()
        {
            _peeked = false;
            if (!_settings.Topmost) Topmost = false;
        }

        public void PeekOrRetract()
        {
            if (_peeked) EndPeek();
            else BringToFront();
        }

        void ReassertTopmost()
        {
            bool want = _settings.Topmost || _peeked;
            Topmost = false;
            Topmost = want;
        }

        void OnRootMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_settings.Locked) return;

            var element = e.OriginalSource as DependencyObject;
            while (element != null)
            {
                if (element is TextBox || element is DragConfirm) return;
                element = VisualTreeHelper.GetParent(element);
            }

            try { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); }
            catch (InvalidOperationException) { }
        }

        // ======================================================= IHudHost 实现
        bool IHudHost.Topmost
        {
            get { return _settings.Topmost; }
            set { _settings.Topmost = value; Topmost = value || _peeked; }
        }

        bool IHudHost.Locked
        {
            get { return _settings.Locked; }
            set { _settings.Locked = value; }
        }

        bool IHudHost.AutoStart
        {
            get { return AutoStart.IsEnabled(); }
            set { AutoStart.Set(value); }
        }

        double IHudHost.Opacity
        {
            get { return _settings.Opacity; }
            set { _settings.Opacity = value; Opacity = value; }
        }

        int IHudHost.BgAlpha
        {
            get { return _settings.BgAlpha; }
            set
            {
                _settings.BgAlpha = value;
                ApplySurface();
                if (_root != null)
                    _root.Background = new SolidColorBrush(Palette.Alpha(Palette.Back, value / 255.0));
            }
        }

        public void ResetPosition()
        {
            Left = SystemParameters.WorkArea.Left + 24;
            Top = SystemParameters.WorkArea.Top + 24;
            Persist();
        }

        public void HideHud() { Hide(); }

        public void Quit()
        {
            Persist();
            Application.Current.Shutdown();
        }


        public void Persist()
        {
            _settings.Left = Left;
            _settings.Top = Top;
            _settings.Save();
        }

        // ================================================================== IPC
        string BuildDetail()
        {
            var s = _store.Current;
            return string.Format("T{0} STEP {1} \u00B7 {2} \u00B7 {3} tok/s",
                s.Turn, Math.Max(s.Step, s.LastStep),
                string.IsNullOrEmpty(s.LastTool) ? s.Status : s.LastTool,
                s.TokPerSec.ToString("0", CultureInfo.InvariantCulture));
        }

        void IpcShow()
        {
            Dispatcher.BeginInvoke(new Action(() => { BringToFront(); ReassertTopmost(); }));
        }

        void IpcHide()
        {
            Dispatcher.BeginInvoke(new Action(() => { Hide(); }));
        }

        void IpcQuit()
        {
            Dispatcher.BeginInvoke(new Action(() => { Persist(); Application.Current.Shutdown(); }));
        }

        // ============================================================ 渲染入口



        // ================================================================ 小工具
        static double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }



    }

    static class TimeSpanExtensions
    {
    }
}