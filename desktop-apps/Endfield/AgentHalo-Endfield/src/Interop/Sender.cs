using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace AgentHud
{
    /// <summary>DSH 窗口探测、全屏/同屏闸门、焦点与输入注入。</summary>
    public static class Sender
    {
        // ------------------------------------------------------------------ Win32
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr p);
        delegate bool EnumProc(IntPtr h, IntPtr p);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr v);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr extra);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr p);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)]
        struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }

        const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        const uint MOUSEEVENTF_LEFTUP = 0x0004;
        const uint KEYEVENTF_KEYUP = 0x0002;
        const byte VK_CONTROL = 0x11, VK_V = 0x56, VK_RETURN = 0x0D, VK_ESCAPE = 0x1B, VK_A = 0x41;

        public const string DshTitleKey = "DeepSeek Harness";
        public const string DshClass = "Chrome_WidgetWin_1";

        // ------------------------------------------------------------------ 查找窗口
        public static IntPtr FindDshWindow()
        {
            var procs = new System.Collections.Generic.List<int>();
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.ProcessName.IndexOf("DeepSeek Harness", StringComparison.OrdinalIgnoreCase) >= 0) procs.Add(p.Id);
                    else if (p.ProcessName.StartsWith("DeepSeek", StringComparison.OrdinalIgnoreCase)) procs.Add(p.Id);
                }
                catch { }
            }
            if (procs.Count == 0) return IntPtr.Zero;

            IntPtr result = IntPtr.Zero;
            EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                if (!procs.Contains((int)pid)) return true;
                if (!IsWindowVisible(h)) return true;
                var cls = new StringBuilder(256);
                GetClassName(h, cls, 256);
                if (!cls.ToString().StartsWith(DshClass, StringComparison.Ordinal)) return true;
                var txt = new StringBuilder(512);
                GetWindowText(h, txt, 512);
                if (txt.ToString().IndexOf(DshTitleKey, StringComparison.OrdinalIgnoreCase) < 0) return true;
                result = h;
                return false;
            }, IntPtr.Zero);
            return result;
        }

        // ------------------------------------------------------------------ 闸门
        public struct Gate
        {
            public bool Running;     // DSH 进程在
            public bool Found;       // 找到主窗口
            public bool Fullscreen;  // 正好铺满显示器
            public bool Covered;     // 占满工作区（最大化或全屏）
            public bool SameScreen;  // 与 HUD 同屏
            public bool Minimized;
            public string Reason;
            public IntPtr Hwnd;
            public RECT Win, Mon;
        }

        public static Gate Check(IntPtr hudHwnd)
        {
            var g = new Gate();
            IntPtr h = FindDshWindow();
            if (h == IntPtr.Zero)
            {
                g.Reason = "DSH 未运行";
                return g;
            }
            g.Running = true; g.Found = true; g.Hwnd = h;
            g.Minimized = IsIconic(h);

            RECT r;
            GetWindowRect(h, out r);
            g.Win = r;
            IntPtr mon = MonitorFromWindow(h, 2);
            var mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            GetMonitorInfo(mon, ref mi);
            g.Mon = mi.rcMonitor;

            g.Fullscreen = Math.Abs(r.L - mi.rcMonitor.L) <= 2 && Math.Abs(r.T - mi.rcMonitor.T) <= 2
                        && Math.Abs(r.R - mi.rcMonitor.R) <= 2 && Math.Abs(r.B - mi.rcMonitor.B) <= 2;
            g.Covered = r.L <= mi.rcWork.L + 2 && r.T <= mi.rcWork.T + 2
                        && r.R >= mi.rcWork.R - 2 && r.B >= mi.rcWork.B - 2;

            IntPtr hudMon = hudHwnd != IntPtr.Zero ? MonitorFromWindow(hudHwnd, 2) : IntPtr.Zero;
            g.SameScreen = hudMon == IntPtr.Zero || hudMon == mon;

            if (g.Minimized) g.Reason = "DSH 已最小化";
            else if (!g.Covered) g.Reason = "DSH 未占满屏幕";
            else if (!g.SameScreen) g.Reason = "DSH 在其它显示屏";
            else if (IsIconic(h)) g.Reason = "DSH 已最小化";
            else g.Reason = "就绪";
            return g;
        }

        public static bool AllowSend(Gate g) { return g.Found && g.SameScreen && (g.Covered || g.Minimized); }

        // ------------------------------------------------------------------ 激活
        public static void Minimize(IntPtr h) { if (h != IntPtr.Zero) ShowWindow(h, 6); }

        public static bool Activate(IntPtr h)
        {
            if (h == IntPtr.Zero) return false;
            if (IsIconic(h)) ShowWindow(h, 9);           // SW_RESTORE
            SetForegroundWindow(h);
            for (int i = 0; i < 20; i++)
            {
                if (GetForegroundWindow() == h) return true;
                System.Threading.Thread.Sleep(30);
                SetForegroundWindow(h);
            }
            return GetForegroundWindow() == h;
        }

        public static bool IsForeground(IntPtr h) { return h != IntPtr.Zero && GetForegroundWindow() == h; }

        // ------------------------------------------------------------------ 点击
        /// <summary>在窗口内的相对位置点击：fx/fy ∈ 0..1。</summary>
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }

        public static void ClickPointFor(IntPtr h, double fx, double fy, out int x, out int y)
        {
            RECT r; GetWindowRect(h, out r);
            x = r.L + (int)Math.Round((r.R - r.L) * fx);
            y = r.T + (int)Math.Round((r.B - r.T) * fy);
        }

        public static IntPtr RootAt(int x, int y)
        {
            var p = new POINT(); p.X = x; p.Y = y;
            IntPtr w = WindowFromPoint(p);
            if (w == IntPtr.Zero) return IntPtr.Zero;
            return GetAncestor(w, 2);
        }

        public static bool ClickRelative(IntPtr h, double fx, double fy)
        {
            RECT r; GetWindowRect(h, out r);
            int x = r.L + (int)Math.Round((r.R - r.L) * fx);
            int y = r.T + (int)Math.Round((r.B - r.T) * fy);
            return ClickAt(x, y);
        }

        public static bool ClickAt(int x, int y)
        {
            if (!SetCursorPos(x, y)) return false;
            System.Threading.Thread.Sleep(40);
            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, IntPtr.Zero);
            System.Threading.Thread.Sleep(30);
            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, IntPtr.Zero);
            System.Threading.Thread.Sleep(60);
            return true;
        }

        // ------------------------------------------------------------------ 键
        static void Key(byte vk, bool up)
        {
            keybd_event(vk, (byte)MapVirtualKey(vk, 0), up ? KEYEVENTF_KEYUP : 0, IntPtr.Zero);
        }

        public static void Paste()
        {
            Key(VK_CONTROL, false);
            Key(VK_V, false); Key(VK_V, true);
            Key(VK_CONTROL, true);
        }

        public static void PressEnter()
        {
            Key(VK_RETURN, false);
            System.Threading.Thread.Sleep(20);
            Key(VK_RETURN, true);
        }

        public static void PressEscape()
        {
            Key(VK_ESCAPE, false); Key(VK_ESCAPE, true);
        }

        public static void SelectAllAndDelete()
        {
            Key(VK_CONTROL, false); Key(VK_A, false); Key(VK_A, true); Key(VK_CONTROL, true);
            System.Threading.Thread.Sleep(30);
            Key(0x2E, false); Key(0x2E, true);   // VK_DELETE
        }

        // ------------------------------------------------------------------ 剪贴板
        public static string SaveClipboard()
        {
            try
            {
                if (Clipboard.ContainsText()) return Clipboard.GetText();
            }
            catch { }
            return null;
        }

        public static void SetClipboard(string text)
        {
            for (int i = 0; i < 6; i++)
            {
                try { Clipboard.SetText(text); return; }
                catch { System.Threading.Thread.Sleep(60); }
            }
        }
    }
}
