using System;

namespace AgentHud
{
    /// <summary>
    /// 卡片尺寸与行高的唯一来源。所有数字集中在这里，视图不再各写各的。
    /// 行序（自上而下）：header / rule / halo / rule / gauges / rule / wave / rule /
    ///                   act / rule / now / rule / summary / rule / ticker / rule / footer
    /// </summary>
    public static class Layout
    {
        public const double Width = 480.0;

        /// <summary>光环区域高度：环形视图的最大直径由此推出。</summary>
        public const double HaloHeight = 400.0;

        public const double HeaderRow = 24.0;
        public const double GaugeRow = 100.0;
        public const double WaveRow = 36.0;
        public const double ActRow = 56.0;
        public const double NowRow = 56.0;
        public const double SummaryRow = 104.0;
        public const double TickerRow = 18.0;
        public const double FooterRow = 20.0;
        public const double RuleRow = 1.0;

        /// <summary>body 外边距：左右 10，上 2，下 8。</summary>
        public const double SideMargin = 10.0;
        public const double TopMargin = 2.0;
        public const double BottomMargin = 8.0;

        /// <summary>除光环之外的全部行高（含上下外边距）。</summary>
        public const double FixedHeight =
            HeaderRow + RuleRow +
            GaugeRow + RuleRow +
            WaveRow + RuleRow +
            ActRow + RuleRow +
            NowRow + RuleRow +
            SummaryRow + RuleRow +
            TickerRow + RuleRow +
            FooterRow + TopMargin + BottomMargin;

        /// <summary>按屏幕可用高度取整张卡片的高度：贴到工作区底部但不超过内容高度。</summary>
        public static double Height(double workAreaHeight)
        {
            double wanted = HaloHeight + FixedHeight;
            double limit = workAreaHeight - 16.0;
            return Math.Min(limit, wanted);
        }

        // ---- 行内布局 -------------------------------------------------------
        public const double ActInputRow = 26.0;
        public const double ActButtonRow = 28.0;
        public const double DragWidth = 196.0;
        public const double DragGap = 10.0;
        public const double NowHeadRow = 14.0;
        public const double NowToolRow = 24.0;
        public const double NowPromptRow = 16.0;
        public const double SummaryTextMax = 86.0;

        // ---- 动画节拍 -------------------------------------------------------
        public const double FrameMs = 33.0;        // 视图时钟
        public const double DataSeconds = 0.70;    // 数据刷新
        public const double GateSeconds = 0.40;    // 发送闸门
    }
}
