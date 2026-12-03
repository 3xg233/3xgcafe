using System;
using System.Windows.Controls;

namespace AgentHud
{
    /// <summary>右键菜单需要窗口提供的全部能力。HudWindow 实现它，菜单只管排版。</summary>
    public interface IHudHost
    {
        bool Topmost { get; set; }
        bool Locked { get; set; }
        bool AutoStart { get; set; }
        double Opacity { get; set; }
        int BgAlpha { get; set; }
        bool Pinned { get; }
        bool Dark { get; set; }
        void Restart();
        void PeekOrRetract();
        void ResetPosition();
        void HideHud();
        void Quit();
        void Persist();

        /// <summary>桌面图标当前是否可见（每次开菜单现查，避免缓存过期）。</summary>

    }

    /// <summary>右键菜单。每次打开时重建，勾选状态永远和真实状态一致。</summary>
    public static class HudMenu
    {
        static readonly double[] Opacities = { 1.0, 0.85, 0.70, 0.55, 0.40 };
        static readonly int[] Backgrounds = { 255, 222, 190, 160 };

        public static ContextMenu Build(IHudHost host)
        {
            var menu = new ContextMenu { Style = MenuStyles.Menu, Foreground = Palette.DockInkBrush };

            var top = new MenuItem { Header = "窗口置顶", IsCheckable = true, IsChecked = host.Topmost };
            top.Click += (s, e) => { host.Topmost = !host.Topmost; host.Persist(); };
            menu.Items.Add(top);

            var lockPos = new MenuItem { Header = "锁定位置", IsCheckable = true, IsChecked = host.Locked };
            lockPos.Click += (s, e) => { host.Locked = !host.Locked; host.Persist(); };
            menu.Items.Add(lockPos);

            // 只保留墨面：主题切换项已移除（Palette 恒为深色）

            var peek = new MenuItem
            {
                Header = host.Pinned ? "收回到后台 (Alt+Shift+S)" : "呼出到最前 (Alt+Shift+S)"
            };
            peek.Click += (s, e) => host.PeekOrRetract();
            menu.Items.Add(peek);

            var auto = new MenuItem { Header = "开机自启", IsCheckable = true, IsChecked = host.AutoStart };
            auto.Click += (s, e) => { host.AutoStart = !host.AutoStart; };
            menu.Items.Add(auto);

            var opacity = new MenuItem { Header = "窗口透明度" };
            foreach (var v in Opacities)
            {
                double value = v;
                var item = new MenuItem
                {
                    Header = ((int)Math.Round(v * 100)).ToString() + "%",
                    IsCheckable = true,
                    IsChecked = Math.Abs(host.Opacity - v) < 0.001
                };
                item.Click += (s, e) => { host.Opacity = value; host.Persist(); };
                opacity.Items.Add(item);
            }
            menu.Items.Add(opacity);

            var bg = new MenuItem { Header = "背景浓度" };
            foreach (var v in Backgrounds)
            {
                int value = v;
                var item = new MenuItem
                {
                    Header = ((int)Math.Round(v / 255.0 * 100)).ToString() + "%",
                    IsCheckable = true,
                    IsChecked = host.BgAlpha == v
                };
                item.Click += (s, e) => { host.BgAlpha = value; host.Persist(); };
                bg.Items.Add(item);
            }
            menu.Items.Add(bg);

            menu.Items.Add(new Separator());

            var reset = new MenuItem { Header = "复位到左上角" };
            reset.Click += (s, e) => host.ResetPosition();
            menu.Items.Add(reset);

            var hide = new MenuItem { Header = "隐藏窗口 (Ctrl+Alt+H)" };
            hide.Click += (s, e) => host.HideHud();
            menu.Items.Add(hide);

            var exit = new MenuItem { Header = "退出" };
            exit.Click += (s, e) => host.Quit();
            menu.Items.Add(exit);

            foreach (var item in menu.Items) Skin(item);
            return menu;
        }

        static void Skin(object item)
        {
            var mi = item as MenuItem;
            if (mi != null)
            {
                mi.Style = MenuStyles.Item;
                mi.Foreground = Palette.InkBrush;
                foreach (var child in mi.Items) Skin(child);
            }
            var sep = item as Separator;
            if (sep != null) sep.Style = MenuStyles.Separator;
        }
    }
}