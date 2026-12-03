using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace AgentHud.Theme
{
    /// <summary>
    /// 终末地（Endfield）主题：现场工程系统的两套皮肤。
    ///
    /// 依据 ark-ui-skill 的 Endfield 配方：纸/墨为体、信号黄为用；
    /// 壳层是"浅色主面 + 黑色 utility dock"，全屏只允许一处信号色。
    ///
    /// 主题状态**跨工具共享**，落在 <c>%APPDATA%\3xgcafe\theme.json</c>：
    /// Console 的"统一深浅色"按钮写这个文件，其余工具用 FileSystemWatcher 跟上。
    /// </summary>
    public static class EndfieldTheme
    {
        public const string SurfaceKey = "EF.Surface";
        public const string RaisedKey = "EF.Raised";
        public const string InkKey = "EF.Ink";
        public const string DimKey = "EF.Dim";
        public const string FaintKey = "EF.Faint";
        public const string RuleKey = "EF.Rule";
        public const string CornerKey = "EF.Corner";
        public const string WorkKey = "EF.Work";
        public const string WorkInkKey = "EF.WorkInk";
        public const string DockKey = "EF.Dock";
        public const string DockInkKey = "EF.DockInk";
        public const string DataKey = "EF.Data";
        public const string AlertKey = "EF.Alert";
        public const string GainKey = "EF.Gain";

        static readonly string FilePath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "3xgcafe", "theme.json");

        static FileSystemWatcher? _watcher;

        public static bool IsDark { get; private set; }

        /// <summary>主题被外部改动（Console 一键切换）时触发；参数为是否深色。</summary>
        public static event Action<bool>? Changed;

        /// <summary>启动时调用：读共享主题、装监听。幂等。</summary>
        public static void Initialize(Application app)
        {
            IsDark = ReadShared(out bool ok) ? IsDark : false;
            if (!ok) IsDark = false;
            ApplyResources(app, IsDark);
            StartWatch();
        }

        /// <summary>本进程内切换（会写共享文件，其它工具跟进）。</summary>
        public static void Set(Application app, bool dark)
        {
            IsDark = dark;
            WriteShared(dark);
            ApplyResources(app, dark);
        }

        /// <summary>把调色板灌进 Application.Resources（同名键会覆盖，DynamicResource 会即时刷新）。</summary>
        public static void ApplyResources(Application app, bool dark)
        {
            // 只保留深色版：无论调用方传什么，一律按墨面渲染
            dark = true;
            IsDark = true;
            var r = app.Resources;

            Color surface, raised, ink, dim, faint, rule, corner, dock, dockInk, workInk, data, alert, gain;

            if (!dark)
            {
                // 纸面：印出来的技术文档
                surface = C(0xF2, 0xF2, 0xF0);
                raised = C(0xE6, 0xE6, 0xE2);
                ink = C(0x19, 0x19, 0x19);
                dim = C(0x4C, 0x4C, 0x47);
                faint = C(0x86, 0x86, 0x7C);
                rule = C(0xC6, 0xC6, 0xBC);
                corner = C(0x99, 0x99, 0x8F);
                dock = C(0x10, 0x10, 0x10);
                dockInk = C(0xF2, 0xF2, 0xF0);
                workInk = C(0x6B, 0x5D, 0x00);
                data = C(0x1B, 0x6B, 0x8A);
                alert = C(0xD8, 0x1E, 0x1E);
                gain = C(0x0F, 0x8A, 0x5A);
            }
            else
            {
                // 墨面：同一套语义，明暗互换
                surface = C(0x12, 0x12, 0x12);
                raised = C(0x1C, 0x1C, 0x1C);
                ink = C(0xF2, 0xF2, 0xF0);
                dim = C(0xB4, 0xB4, 0xAE);
                faint = C(0x7E, 0x7E, 0x78);
                rule = C(0x35, 0x35, 0x2F);
                corner = C(0x6A, 0x6A, 0x62);
                dock = C(0x02, 0x02, 0x02);
                dockInk = C(0xF2, 0xF2, 0xF0);
                workInk = C(0xFF, 0xFA, 0x00);
                data = C(0x7C, 0xC3, 0xDE);
                alert = C(0xFF, 0x4A, 0x4A);
                gain = C(0x4F, 0xD3, 0x9A);
            }

            // 浮动窗口要能透出一点桌面，所以主面带 242/255 的透明度
            r[SurfaceKey] = Brush(Color.FromArgb(0xF2, surface.R, surface.G, surface.B));
            r[RaisedKey] = Brush(raised);
            r[InkKey] = Brush(ink);
            r[DimKey] = Brush(dim);
            r[FaintKey] = Brush(faint);
            r[RuleKey] = Brush(rule);
            r[CornerKey] = Brush(corner);
            r[WorkKey] = Brush(C(0xFF, 0xFA, 0x00));
            r[WorkInkKey] = Brush(workInk);
            r[DockKey] = Brush(dock);
            r[DockInkKey] = Brush(dockInk);
            r[DataKey] = Brush(data);
            r[AlertKey] = Brush(alert);
            r[GainKey] = Brush(gain);
        }

        static Brush Brush(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        static Color C(int r, int g, int b) { return Color.FromRgb((byte)r, (byte)g, (byte)b); }

        // ---- 共享主题文件 --------------------------------------------------

        static bool ReadShared(out bool read)
        {
            read = false;
            try
            {
                if (!File.Exists(FilePath)) return false;
                string s = File.ReadAllText(FilePath, Encoding.UTF8);
                read = true;
                return s.IndexOf("\"dark\": true", StringComparison.OrdinalIgnoreCase) >= 0
                    || s.IndexOf("\"dark\":true", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch (Exception) { return false; }
        }

        static void WriteShared(bool dark)
        {
            try
            {
                string? dir = Path.GetDirectoryName(FilePath);
                if (dir == null) return;
                Directory.CreateDirectory(dir);
                File.WriteAllText(FilePath,
                    "{\r\n  \"dark\": " + (dark ? "true" : "false") + "\r\n}\r\n",
                    new UTF8Encoding(false));
            }
            catch (Exception) { }
        }

        static void StartWatch()
        {
            if (_watcher != null) return;
            try
            {
                string? dir = Path.GetDirectoryName(FilePath);
                if (dir == null) return;
                Directory.CreateDirectory(dir);
                _watcher = new FileSystemWatcher(dir, "theme.json");
                _watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size;
                _watcher.EnableRaisingEvents = true;
                _watcher.Changed += (s, e) =>
                {
                    bool dark = ReadShared(out bool ok);
                    if (!ok) return;
                    if (dark == IsDark) return;
                    var app = Application.Current;
                    if (app == null) return;
                    app.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        ApplyResources(app, dark);
                        Changed?.Invoke(dark);
                    }));
                };
            }
            catch (Exception) { }
        }
    }
}
