using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AgentHud
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                return Run(args);
            }
            catch (Exception ex)
            {
                try
                {
                    string log = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
                    File.WriteAllText(log, DateTime.Now.ToString("s") + "\n" + ex);
                }
                catch { }
                return 1;
            }
        }

        static int Run(string[] args)
        {
            if (args.Length > 0 && args[0] == "--theme")
            {
                // 读写主题：验证 settings.json 的往返（菜单切换走同一套代码）
                var st = UserSettings.Load();
                if (args.Length > 1)
                {
                    st.Dark = true;   // 只保留墨面
                    st.Save();
                }
                var back = UserSettings.Load();
                Console.WriteLine("saved Dark=" + st.Dark + " reloaded Dark=" + back.Dark);
                Console.WriteLine(File.ReadAllText(UserSettings.FilePath, System.Text.Encoding.UTF8));
                return 0;
            }

            if (args.Length > 0 && args[0] == "--gate")
            {
                var g = Sender.Check(IntPtr.Zero);
                string txt =
                    "found=" + g.Found + "\n" +
                    "hwnd=0x" + g.Hwnd.ToInt64().ToString("X") + "\n" +
                    "win=" + g.Win.L + "," + g.Win.T + " " + (g.Win.R - g.Win.L) + "x" + (g.Win.B - g.Win.T) + "\n" +
                    "mon=" + g.Mon.L + "," + g.Mon.T + " " + (g.Mon.R - g.Mon.L) + "x" + (g.Mon.B - g.Mon.T) + "\n" +
                    "fullscreen=" + g.Fullscreen + "\n" +
                    "reason=" + g.Reason + "\n";
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gate.log"), txt);
                return 0;
            }

            if (args.Length > 0 && args[0] == "--diag2")
            {
                var app2 = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var win2 = new HudWindow(false);
                win2.Show();
                win2.UpdateLayout();
                string line2 = "win=" + win2.ActualWidth.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "x" + win2.ActualHeight.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) +
                    " content=" + (win2.Content is FrameworkElement ? ((FrameworkElement)win2.Content).ActualWidth.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "x" + ((FrameworkElement)win2.Content).ActualHeight.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : "n/a") + "\n";
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "diag2.log"), line2);
                win2.Close();
                return 0;
            }

            if (args.Length > 0 && args[0] == "--diag")
            {
                var w = new Window { Width = 200, Height = 200, WindowStartupLocation = WindowStartupLocation.Manual, Left = 2000, Top = 0, ShowInTaskbar = false };
                w.Show();
                w.UpdateLayout();
                var src = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(w).Handle);
                var dpi = VisualTreeHelper.GetDpi(w);
                string line =
                    "dpiScale=" + dpi.DpiScaleX.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "x" + dpi.DpiScaleY.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "\n" +
                    "WorkArea=" + SystemParameters.WorkArea + "\n" +
                    "VirtualScreen=" + SystemParameters.VirtualScreenLeft + "," + SystemParameters.VirtualScreenTop + " " + SystemParameters.VirtualScreenWidth + "x" + SystemParameters.VirtualScreenHeight + "\n" +
                    "PrimaryScreen=" + SystemParameters.PrimaryScreenWidth + "x" + SystemParameters.PrimaryScreenHeight + "\n" +
                    "transformToDevice=" + (src != null && src.CompositionTarget != null ? src.CompositionTarget.TransformToDevice.ToString() : "n/a") + "\n";
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "diag.log"), line);
                w.Close();
                return 0;
            }

            if (args.Length > 1 && args[0] == "--recv")
            {
                string txt = File.ReadAllText(args[1]).Trim();
                RenderPreview(args.Length > 2 ? args[2] : "recv.png", 2, true, txt);
                return 0;
            }
            if (args.Length > 0 && args[0] == "--fx")
        {
            double cv = args.Length > 1 ? double.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 0.7;
            double bv = args.Length > 2 ? double.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 0.0;
            RenderPreview(args.Length > 3 ? args[3] : "fx.png", 2, true, null, cv, bv);
            return 0;
        }

        if (args.Length > 0 && (args[0] == "--render" || args[0] == "--shot"))
            {
                string outPath = args.Length > 1 ? args[1] : "hud-preview.png";
                double scale = args.Length > 2 ? double.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 2.0;
                bool backdrop = args.Length > 3 && args[3] == "backdrop";
                RenderPreview(outPath, scale, backdrop, null);
                return 0;
            }

            bool created = false;
            using (var mutex = new Mutex(true, @"Local\3xgcafe-Agent-Endfield-Hud", out created))
            {
                if (!created) return 0;
                var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                var win = new HudWindow(false);
                app.MainWindow = win;
                app.Run(win);
            }
            return 0;
        }

        static void RenderPreview(string outPath, double scale, bool backdrop, string summary) { RenderPreview(outPath, scale, backdrop, summary, 0, 0); }

        static void RenderPreview(string outPath, double scale, bool backdrop, string summary, double charge, double burst)
        {
            var win = new HudWindow(true);
            if (summary != null)
            {
                win.SimSummary(summary);
            }
            win.UpdateData();
            win.RenderTick(140, 0.04);   // 让光环处于运动中
            if (charge > 0 || burst > 0) win.ForceFx(charge, burst);

            double w = HudWindow.W, h = win.H;
            var content = (FrameworkElement)win.Content;
            content.Measure(new Size(w, h));
            content.Arrange(new Rect(0, 0, w, h));
            content.UpdateLayout();

            int pw = (int)Math.Round(w * scale), ph = (int)Math.Round(h * scale);
            var rtb = new RenderTargetBitmap(pw, ph, 96 * scale, 96 * scale, PixelFormats.Pbgra32);

            if (backdrop)
            {
                var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen())
                {
                    var lg = new LinearGradientBrush(Color.FromRgb(0x3A, 0x3C, 0x42), Color.FromRgb(0x14, 0x15, 0x18), 90);
                    dc.DrawRectangle(lg, null, new Rect(0, 0, w, h));
                }
                rtb.Render(dv);
            }

            rtb.Render(content);

            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            string full = Path.GetFullPath(outPath);
            using (var fs = File.Create(full)) enc.Save(fs);
            Console.WriteLine("rendered " + full + "  " + pw + "x" + ph);
        }
    }
}