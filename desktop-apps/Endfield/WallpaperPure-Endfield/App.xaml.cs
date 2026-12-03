using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using WallpaperPure.Ipc;
using WallpaperPure.Native;

namespace WallpaperPure;

public partial class App : Application
{
    private TrayIcon? _tray;
    private MainWindow? _window;
    private ToolIpcServer? _ipc;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
            AgentHud.Theme.EndfieldTheme.Initialize(this);

        // 程序被移动后，注册表里的自启路径会失效 —— 启动时顺手修正
        AutoStart.HealPath();

        _window = new MainWindow();
        _window.Show();
        _tray = CreateTrayIcon();

        // 3xgcafe Console 管理通道（命名管道 3xgcafe-Wallpaper）
        _ipc = new ToolIpcServer("Wallpaper-Endfield", HandleIpc);

        // 向正在运行的管理面板登记自己（面板没开就静默跳过）
        ConsoleRegistrar.Announce("Wallpaper-Endfield", ("切换图标", "toggle_icons"), ("切换任务栏", "toggle_taskbar"));
    }

    /// <summary>管理面板指令：status / toggle_icons / show_icons / hide_icons / quit。</summary>
    private string HandleIpc(string cmd, IReadOnlyDictionary<string, string> args)
    {
        switch (cmd)
        {
            case "status":
            {
                bool visible = NativeMethods.AreDesktopIconsVisible();
                var data = new Dictionary<string, string>
                {
                    ["iconsVisible"] = visible ? "1" : "0",
                    ["autostart"] = AutoStart.IsEnabled() ? "1" : "0"
                };
                return ToolIpc.Response(true, "running", visible ? "桌面图标：显示中" : "桌面图标：已隐藏", data);
            }

            case "toggle_icons":
                Dispatcher.BeginInvoke(new Action(() => _window?.IpcToggleIcons()));
                return ToolIpc.Response(true, "running", "已切换桌面图标显隐", null);

            case "show_icons":
                Dispatcher.BeginInvoke(new Action(() => _window?.IpcSetIconsVisible(true)));
                return ToolIpc.Response(true, "running", "已显示桌面图标", null);

            case "hide_icons":
                Dispatcher.BeginInvoke(new Action(() => _window?.IpcSetIconsVisible(false)));
                return ToolIpc.Response(true, "running", "已隐藏桌面图标", null);

            case "toggle_taskbar":
            {
                bool on = Taskbar.Toggle();
                return ToolIpc.Response(true, "running", on ? "任务栏：自动隐藏" : "任务栏：常显", null);
            }

            case "hide_taskbar":
                Taskbar.SetAutoHide(true);
                return ToolIpc.Response(true, "running", "任务栏：自动隐藏", null);

            case "show_taskbar":
                Taskbar.SetAutoHide(false);
                return ToolIpc.Response(true, "running", "任务栏：常显", null);

            case "quit":
                Dispatcher.BeginInvoke(new Action(() => Current.Shutdown()));
                return ToolIpc.Response(true, "stopping", "正在退出", null);

            default:
                return ToolIpc.Response(false, "error", "未知命令: " + cmd, null);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _ipc?.Dispose();
        _tray?.Dispose();
        base.OnExit(e);
    }

    private static TrayIcon CreateTrayIcon()
    {
        var hicon = TrayIconHelper.CreateIconHandle();

        // 开机自启勾选项：点击时 IsChecked 已由 MenuItem 自动翻转，据此同步注册表
        var autoStartItem = new MenuItem
        {
            Header = "开机自启",
            IsCheckable = true,
            IsChecked = AutoStart.IsEnabled()
        };
        autoStartItem.Click += (_, _) => AutoStart.SetEnabled(autoStartItem.IsChecked);

        // 任务栏自动隐藏：勾选状态按当前系统状态初始化，点击时同样靠 IsChecked 同步
        var taskbarItem = new MenuItem
        {
            Header = "自动隐藏任务栏",
            IsCheckable = true,
            IsChecked = Taskbar.IsAutoHide()
        };
        taskbarItem.Click += (_, _) => Taskbar.SetAutoHide(taskbarItem.IsChecked);

        var tray = new TrayIcon("3xgcafe Wallpaper - 一键隐藏/显示桌面图标", hicon)
        {
            ContextMenu = new ContextMenu
            {
                Items =
                {
                    autoStartItem,
                    new MenuItem
                    {
                        Header = "退出",
                        Command = new RelayCommand(() => Current.Shutdown())
                    }
                }
            }
        };
        return tray;
    }
}
