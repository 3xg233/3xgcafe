using System;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace AgentHud
{
    /// <summary>窗口级全局热键。一个实例挂一个 HWND，注册表在内部维护，注销时自动清理。</summary>
    public sealed class HotKeys : IDisposable
    {
        const int WmHotKey = 0x0312;

        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        readonly IntPtr _hwnd;
        readonly HwndSource _source;
        readonly System.Collections.Generic.Dictionary<int, Action> _actions =
            new System.Collections.Generic.Dictionary<int, Action>();

        public HotKeys(IntPtr hwnd)
        {
            _hwnd = hwnd;
            _source = HwndSource.FromHwnd(hwnd);
            if (_source != null) _source.AddHook(WndProc);
        }

        /// <summary>注册失败返回 false（例如被别的程序占用），调用方可据此提示。</summary>
        public bool Register(int id, ModifierKeys mods, Key key, Action action)
        {
            uint m = 0;
            if ((mods & ModifierKeys.Alt) != 0) m |= 0x0001;
            if ((mods & ModifierKeys.Control) != 0) m |= 0x0002;
            if ((mods & ModifierKeys.Shift) != 0) m |= 0x0004;
            if ((mods & ModifierKeys.Windows) != 0) m |= 0x0008;

            uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
            if (!RegisterHotKey(_hwnd, id, m, vk)) return false;
            _actions[id] = action;
            return true;
        }

        IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WmHotKey)
            {
                int id = wParam.ToInt32();
                Action a;
                if (_actions.TryGetValue(id, out a) && a != null)
                {
                    a();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            foreach (var id in _actions.Keys)
            {
                try { UnregisterHotKey(_hwnd, id); } catch (Exception) { }
            }
            _actions.Clear();
            if (_source != null) _source.RemoveHook(WndProc);
        }
    }
}
