using System;
using System.Windows.Media;

namespace AgentHud
{
    /// <summary>全项目唯一的颜色与笔刷来源。视图层不再出现字面色值。</summary>
    public static class Palette
    {
        // ---- 基色 ----------------------------------------------------------
        public static readonly Color Back = Color.FromRgb(0x0E, 0x0E, 0x10);
        public static readonly Color Ink = Color.FromRgb(0xE8, 0xE8, 0xE8);
        public static readonly Color Dim = Color.FromRgb(0x9A, 0x9A, 0x9A);
        public static readonly Color Faint = Color.FromRgb(0x6A, 0x6A, 0x6A);
        public static readonly Color Rule = Color.FromRgb(0x26, 0x26, 0x26);
        public static readonly Color Corner = Color.FromRgb(0x8A, 0x8A, 0x8A);

        /// <summary>工作态强调色（荧光黄）。空闲态用 Ink。</summary>
        public static readonly Color Work = Color.FromRgb(0xDF, 0xFF, 0x32);

        /// <summary>拒绝/失败提示色（仅用于边框闪烁）。</summary>
        public static readonly Color Refuse = Color.FromRgb(0xFF, 0x3B, 0x30);

        // ---- 常用笔刷 ------------------------------------------------------
        public static readonly Brush InkBrush = Frozen(Ink);
        public static readonly Brush DimBrush = Frozen(Dim);
        public static readonly Brush FaintBrush = Frozen(Faint);
        public static readonly Brush RuleBrush = Frozen(Rule);
        public static readonly Brush CornerBrush = Frozen(Corner);
        public static readonly Brush WorkBrush = Frozen(Work);

        // ---- 字体 ----------------------------------------------------------
        public static readonly FontFamily Mono = new FontFamily("Consolas");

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
