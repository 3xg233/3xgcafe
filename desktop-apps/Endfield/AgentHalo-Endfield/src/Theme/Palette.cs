using System;
using System.Windows;
using System.Windows.Media;

namespace AgentHud
{
    /// <summary>
    /// 终末地（Endfield）配色：现场工程系统。
    /// 依据 ark-ui-skill 的 Endfield 配方与 design-language 的语义色表：
    /// ink #191919 / paper #f2f2f0 / signal #fffa00，
    /// 壳层规律是"浅色主面 + 黑色 utility dock"，绝大多面积保持中性，只有一处信号色。
    ///
    /// 支持日间（纸）与夜间（墨）两种主题：<see cref="ApplyTheme"/> 在窗口构造前调用一次，
    /// 之后所有控件都从这里的静态字段取色（视图层不出现字面色值）。
    /// </summary>
    public static class Palette
    {
        /// <summary>当前是否夜间主题。视图层可据此调整"吃墨/吃光"的补偿系数。</summary>
        public static bool IsDark { get; private set; }

        // ---- 纸（主面，占画面 >75%）----------------------------------------
        public static Color Back;
        public static Color Raised;
        public static Color Muted;

        // ---- 墨 ------------------------------------------------------------
        public static Color Ink;
        public static Color Dim;
        public static Color Faint;
        public static Color Rule;
        public static Color Corner;

        // ---- 黑坞（utility dock：操作条、状态条、菜单）----------------------
        public static Color Dock;
        public static Color DockInk;
        public static Color DockDim;
        public static Color DockRule;

        // ---- 信号色 --------------------------------------------------------
        public static Color Work;
        public static Color WorkPressed;
        public static Color WorkDeep;
        public static Color WorkInk;
        public static Color Refuse;
        public static Color Data;
        public static Color Gain;

        // ---- 常用笔刷（随主题重建）-----------------------------------------
        public static Brush InkBrush, DimBrush, FaintBrush, RuleBrush, CornerBrush;
        public static Brush WorkBrush, WorkInkBrush, BackBrush, RaisedBrush;
        public static Brush DockBrush, DockInkBrush, DockDimBrush;

        // ---- 字体 ----------------------------------------------------------
        /// <summary>结构字：编号、分节名、读数等宽，开表格数字。</summary>
        public static readonly FontFamily Mono = new FontFamily("Consolas");

        /// <summary>展示字：超大分区编号（窄体，紧字距）。</summary>
        public static readonly Typeface Display =
            new Typeface(new FontFamily("Arial Narrow, Roboto Condensed, Segoe UI"),
                FontStyles.Normal, FontWeights.Bold, FontStretches.Condensed);

        static Palette()
        {
            ApplyTheme(false);
        }

        /// <summary>切换主题并重建笔刷。必须在创建任何控件之前调用。</summary>
        public static void ApplyTheme(bool dark)
        {
            IsDark = dark;

            if (!dark)
            {
                // 日间：纸与墨
                Back = C(0xF2, 0xF2, 0xF0);
                Raised = C(0xE6, 0xE6, 0xE2);
                Muted = C(0xDC, 0xDC, 0xD5);

                Ink = C(0x19, 0x19, 0x19);
                Dim = C(0x4C, 0x4C, 0x47);
                Faint = C(0x86, 0x86, 0x7C);
                Rule = C(0xC6, 0xC6, 0xBC);
                Corner = C(0x99, 0x99, 0x8F);

                Dock = C(0x10, 0x10, 0x10);
                DockInk = C(0xF2, 0xF2, 0xF0);
                DockDim = C(0x9A, 0x9A, 0x92);
                DockRule = C(0x33, 0x33, 0x31);

                WorkInk = C(0x6B, 0x5D, 0x00);
                Data = C(0x1B, 0x6B, 0x8A);
                Gain = C(0x0F, 0x8A, 0x5A);
                Refuse = C(0xD8, 0x1E, 0x1E);
            }
            else
            {
                // 夜间：墨底与纸字（同一套语义，左右互换）
                Back = C(0x12, 0x12, 0x12);
                Raised = C(0x1C, 0x1C, 0x1C);
                Muted = C(0x26, 0x26, 0x26);

                Ink = C(0xF2, 0xF2, 0xF0);
                Dim = C(0xB4, 0xB4, 0xAE);
                Faint = C(0x7E, 0x7E, 0x78);
                Rule = C(0x35, 0x35, 0x2F);
                Corner = C(0x6A, 0x6A, 0x62);

                Dock = C(0x02, 0x02, 0x02);
                DockInk = C(0xF2, 0xF2, 0xF0);
                DockDim = C(0x8E, 0x8E, 0x86);
                DockRule = C(0x2A, 0x2A, 0x28);

                WorkInk = C(0xFF, 0xFA, 0x00);   // 暗底上黄字可用
                Data = C(0x7C, 0xC3, 0xDE);
                Gain = C(0x4F, 0xD3, 0x9A);
                Refuse = C(0xFF, 0x4A, 0x4A);
            }

            // 信号黄两端一致
            Work = C(0xFF, 0xFA, 0x00);
            WorkPressed = C(0xEE, 0xEA, 0x00);
            WorkDeep = C(0xE6, 0xDE, 0x01);

            InkBrush = Frozen(Ink);
            DimBrush = Frozen(Dim);
            FaintBrush = Frozen(Faint);
            RuleBrush = Frozen(Rule);
            CornerBrush = Frozen(Corner);
            WorkBrush = Frozen(Work);
            WorkInkBrush = Frozen(WorkInk);
            BackBrush = Frozen(Back);
            RaisedBrush = Frozen(Raised);
            DockBrush = Frozen(Dock);
            DockInkBrush = Frozen(DockInk);
            DockDimBrush = Frozen(DockDim);
        }

        static Color C(int r, int g, int b) { return Color.FromRgb((byte)r, (byte)g, (byte)b); }

        public static Brush Frozen(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        /// <summary>按比例淡化颜色（0 = 全透明，1 = 原样）。</summary>
        public static Color Alpha(Color c, double a)
        {
            if (a < 0) a = 0;
            if (a > 1) a = 1;
            return Color.FromArgb((byte)(a * 255), c.R, c.G, c.B);
        }

        public static Brush AlphaBrush(Color c, double a)
        {
            return Frozen(Alpha(c, a));
        }
    }
}
