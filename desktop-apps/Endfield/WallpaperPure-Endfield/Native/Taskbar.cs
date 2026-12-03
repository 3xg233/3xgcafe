using System;
using System.Runtime.InteropServices;

namespace WallpaperPure.Native;

/// <summary>
/// 任务栏自动隐藏开关（Shell 的 AppBar 接口，ABM_GETSTATE / ABM_SETSTATE）。
/// </summary>
/// <remarks>
/// - 只改「自动隐藏」这一个开关，等价于 设置 → 个性化 → 任务栏 → 任务栏行为 → 自动隐藏任务栏；
/// - 走 shell 自己的接口，不隐藏任务栏窗口本身，开始菜单 / 通知区域的行为都不受影响；
/// - ABS_AUTOHIDE(0x1) 表示开启自动隐藏，ABS_ALWAYSONTOP(0x2) 表示恢复常显，
///   两者是同一个 lParam 枚举，不要传 0（0 不会把自动隐藏关掉）。
/// </remarks>
internal static class Taskbar
{
    private const uint ABM_GETSTATE = 0x00000004;
    private const uint ABM_SETSTATE = 0x0000000A;

    private const int ABS_AUTOHIDE = 0x1;
    private const int ABS_ALWAYSONTOP = 0x2;

    [StructLayout(LayoutKind.Sequential)]
    private struct APPBARDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public RECT rc;
        public IntPtr lParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left, top, right, bottom;
    }

    [DllImport("shell32.dll")]
    private static extern UIntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowW(string? lpClassName, string? lpWindowName);

    /// <summary>任务栏当前是否处于自动隐藏。</summary>
    public static bool IsAutoHide()
    {
        APPBARDATA data = NewData();
        ulong state = SHAppBarMessage(ABM_GETSTATE, ref data).ToUInt64();
        return (state & ABS_AUTOHIDE) != 0;
    }

    /// <summary>设置任务栏自动隐藏。false 表示恢复常显。</summary>
    public static void SetAutoHide(bool autoHide)
    {
        APPBARDATA data = NewData();
        data.lParam = new IntPtr(autoHide ? ABS_AUTOHIDE : ABS_ALWAYSONTOP);
        SHAppBarMessage(ABM_SETSTATE, ref data);
    }

    /// <summary>翻转自动隐藏，返回翻转后的状态。</summary>
    public static bool Toggle()
    {
        bool next = !IsAutoHide();
        SetAutoHide(next);
        return next;
    }

    private static APPBARDATA NewData()
    {
        APPBARDATA data = new APPBARDATA();
        data.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
        data.hWnd = FindWindowW("Shell_TrayWnd", null);
        return data;
    }
}
