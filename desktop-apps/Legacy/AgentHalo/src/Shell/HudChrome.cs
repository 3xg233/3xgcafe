using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AgentHud
{
    /// <summary>
    /// 卡片里所有静态部件的构造器。
    ///
    /// 只负责"造控件 + 摆位置 + 定样式"，不持有状态、不订阅业务事件。
    /// 每个区块返回一个已经排好版的 Grid，HudWindow 只把它们放进对应的行。
    /// 想调字号、间距、留白，只改这一个文件。
    /// </summary>
    public sealed class HudChrome
    {
        // 头部
        public Canvas Header;
        // ACT：输入 + 确认条
        public Border InputHost;
        public TextBox Input;
        public TextBlock Placeholder;
        public DragConfirm Confirm;
        public TextBlock ActStatus;
        public Grid ActSection;
        // NOW
        public TextBlock NowMeta, NowTool, NowTok, NowPrompt;
        public Grid NowSection;
        // SUMMARY
        public TextBlock SumAt, SumText;
        public Grid SummarySection;
        // TICKER
        public Grid TickerHost;
        public TextBlock Ticker;
        public TranslateTransform TickerShift;
        // FOOTER
        public TextBlock StatusText, Cost;
        public Rectangle StatusDot;
        public Grid FooterSection;

        public static HudChrome Build(double width, Action onInputChanged)
        {
            var chrome = new HudChrome();
            chrome.Header = BuildHeader(width);
            chrome.ActSection = BuildAct(chrome, onInputChanged);
            chrome.NowSection = BuildNow(chrome);
            chrome.SummarySection = BuildSummary(chrome);
            chrome.TickerHost = BuildTicker(chrome);
            chrome.FooterSection = BuildFooter(chrome);
            return chrome;
        }

        // ================================================================ header
        static Canvas BuildHeader(double width)
        {
            var canvas = new Canvas { Height = Layout.HeaderRow };

            var chip = new Rectangle { Width = 3, Height = 3, Fill = Palette.InkBrush, Opacity = 0.9 };
            Canvas.SetLeft(chip, 12);
            Canvas.SetTop(chip, 11);
            canvas.Children.Add(chip);

            var title = new TextBlock
            {
                Text = "AGENT HALO",
                FontFamily = Palette.Mono,
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = Palette.DimBrush,
                TextDecorations = TextDecorations.Underline
            };
            Canvas.SetLeft(title, 22);
            Canvas.SetTop(title, 3);
            canvas.Children.Add(title);

            var subtitle = new TextBlock
            {
                Text = "DEEPSEEK HARNESS \u00B7 LIVE SESSION",
                FontFamily = Palette.Mono,
                FontSize = 7.5,
                Foreground = Palette.FaintBrush
            };
            Canvas.SetLeft(subtitle, 22);
            Canvas.SetTop(subtitle, 20);
            canvas.Children.Add(subtitle);

            double right = width - 24;
            AddDash(canvas, right - 3, 12, 2);
            AddDash(canvas, right - 11, 11, 3);
            AddDash(canvas, right - 19, 10, 4);
            return canvas;
        }

        static void AddDash(Canvas canvas, double x, double y, double size)
        {
            var dash = new Rectangle { Width = size, Height = size, Fill = Palette.DimBrush, Opacity = 0.85 };
            Canvas.SetLeft(dash, x);
            Canvas.SetTop(dash, y);
            canvas.Children.Add(dash);
        }

        // =================================================================== act
        static Grid BuildAct(HudChrome c, Action onInputChanged)
        {
            c.Input = new TextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Palette.InkBrush,
                CaretBrush = Palette.InkBrush,
                FontFamily = Palette.Mono,
                FontSize = 10.5,
                Padding = new Thickness(8, 3, 8, 3),
                VerticalContentAlignment = VerticalAlignment.Center
            };

            c.Placeholder = new TextBlock
            {
                Text = "\u5411 DSH \u53d1\u9001\u6307\u4ee4\u2026",
                FontFamily = Palette.Mono,
                FontSize = 10.5,
                Foreground = Palette.FaintBrush,
                Margin = new Thickness(9, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };

            c.Input.TextChanged += (s, e) =>
            {
                c.Placeholder.Visibility = string.IsNullOrEmpty(c.Input.Text)
                    ? Visibility.Visible : Visibility.Collapsed;
                if (onInputChanged != null) onInputChanged();
            };

            var inputStack = new Grid();
            inputStack.Children.Add(c.Input);
            inputStack.Children.Add(c.Placeholder);

            c.InputHost = new Border
            {
                Background = Palette.AlphaBrush(Palette.Ink, 0.08),
                BorderBrush = Palette.RuleBrush,
                BorderThickness = new Thickness(1),
                Child = inputStack
            };

            c.Confirm = new DragConfirm
            {
                Width = Layout.DragWidth,
                Label = "\u6309\u4f4f\u62d6\u52a8 \u2192 \u63d0\u4ea4",
                HorizontalAlignment = HorizontalAlignment.Left
            };

            c.ActStatus = new TextBlock
            {
                FontFamily = Palette.Mono,
                FontSize = 9,
                Foreground = Palette.FaintBrush,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var buttons = new Grid();
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Layout.DragWidth) });
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Layout.DragGap) });
            buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(c.Confirm, 0);
            Grid.SetColumn(c.ActStatus, 2);
            buttons.Children.Add(c.Confirm);
            buttons.Children.Add(c.ActStatus);

            var section = new Grid();
            section.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.ActInputRow) });
            section.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.ActButtonRow) });
            Grid.SetRow(c.InputHost, 0);
            Grid.SetRow(buttons, 1);
            section.Children.Add(c.InputHost);
            section.Children.Add(buttons);
            return section;
        }

        // =================================================================== now
        static Grid BuildNow(HudChrome c)
        {
            c.NowMeta = new TextBlock
            {
                FontFamily = Palette.Mono,
                FontSize = 8.5,
                Foreground = Palette.FaintBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom
            };

            c.NowTool = new TextBlock
            {
                FontFamily = Palette.Mono,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Palette.WorkBrush,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            c.NowTok = new TextBlock
            {
                FontFamily = Palette.Mono,
                FontSize = 9,
                Foreground = Palette.DimBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };

            c.NowPrompt = new TextBlock
            {
                FontFamily = Palette.Mono,
                FontSize = 9,
                Foreground = Palette.FaintBrush,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Bottom
            };

            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var headLabel = Label("NOW", 7.5, Palette.FaintBrush);
            headLabel.VerticalAlignment = VerticalAlignment.Bottom;
            Grid.SetColumn(headLabel, 0);
            Grid.SetColumn(c.NowMeta, 1);
            head.Children.Add(headLabel);
            head.Children.Add(c.NowMeta);

            var toolRow = new Grid();
            toolRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(c.NowTool, 0);
            Grid.SetColumn(c.NowTok, 1);
            toolRow.Children.Add(c.NowTool);
            toolRow.Children.Add(c.NowTok);

            var section = new Grid();
            section.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.NowHeadRow) });
            section.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.NowToolRow) });
            section.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.NowPromptRow) });
            Grid.SetRow(head, 0);
            Grid.SetRow(toolRow, 1);
            Grid.SetRow(c.NowPrompt, 2);
            section.Children.Add(head);
            section.Children.Add(toolRow);
            section.Children.Add(c.NowPrompt);
            return section;
        }

        // =============================================================== summary
        static Grid BuildSummary(HudChrome c)
        {
            c.SumAt = new TextBlock
            {
                FontFamily = Palette.Mono,
                FontSize = 7.5,
                Foreground = Palette.FaintBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom
            };

            c.SumText = new TextBlock
            {
                Text = "\u5c1a\u672a\u56de\u4f20\u6458\u8981",
                FontFamily = Palette.Mono,
                FontSize = 12,
                FontWeight = FontWeights.Light,
                Foreground = Palette.DimBrush,
                TextWrapping = TextWrapping.Wrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxHeight = Layout.SummaryTextMax,
                Margin = new Thickness(0, 6, 0, 0)
            };

            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var headLabel = Label("SUMMARY", 7.5, Palette.FaintBrush);
            headLabel.VerticalAlignment = VerticalAlignment.Bottom;
            Grid.SetColumn(headLabel, 0);
            Grid.SetColumn(c.SumAt, 1);
            head.Children.Add(headLabel);
            head.Children.Add(c.SumAt);

            var section = new Grid();
            section.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Layout.NowHeadRow) });
            section.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Grid.SetRow(head, 0);
            Grid.SetRow(c.SumText, 1);
            section.Children.Add(head);
            section.Children.Add(c.SumText);
            return section;
        }

        // ================================================================ ticker
        static Grid BuildTicker(HudChrome c)
        {
            c.TickerShift = new TranslateTransform();
            c.Ticker = new TextBlock
            {
                FontFamily = Palette.Mono,
                FontSize = 9,
                Foreground = Palette.FaintBrush,
                RenderTransform = c.TickerShift,
                VerticalAlignment = VerticalAlignment.Center
            };

            var host = new Grid { ClipToBounds = true };
            host.Children.Add(c.Ticker);
            return host;
        }

        // ================================================================ footer
        static Grid BuildFooter(HudChrome c)
        {
            c.StatusDot = new Rectangle
            {
                Width = 4,
                Height = 4,
                Fill = Palette.InkBrush,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 3)
            };

            c.StatusText = new TextBlock
            {
                FontFamily = Palette.Mono,
                FontSize = 8.5,
                Foreground = Palette.DimBrush,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(6, 0, 0, 2)
            };

            c.Cost = new TextBlock
            {
                FontFamily = Palette.Mono,
                FontSize = 8.5,
                Foreground = Palette.FaintBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 2)
            };

            var section = new Grid();
            section.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            section.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            section.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            section.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(c.StatusDot, 0);
            Grid.SetColumn(c.StatusText, 1);
            Grid.SetColumn(c.Cost, 3);
            section.Children.Add(c.StatusDot);
            section.Children.Add(c.StatusText);
            section.Children.Add(c.Cost);
            return section;
        }

        // ============================================================ 公用零件
        public static TextBlock Label(string text, double size, Brush brush)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = Palette.Mono,
                FontSize = size,
                Foreground = brush
            };
        }

        public static Rectangle Rule()
        {
            return new Rectangle
            {
                Height = 1,
                Fill = Palette.RuleBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        /// <summary>1px 亮线 + 2px 空白的扫描线纹理，铺满整张卡片。</summary>
        public static DrawingBrush Scanlines()
        {
            var brush = new DrawingBrush
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, 1, 3),
                ViewportUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(0, 0, 1, 3),
                ViewboxUnits = BrushMappingMode.Absolute
            };

            var group = new DrawingGroup();
            group.Children.Add(new GeometryDrawing(
                Palette.AlphaBrush(Palette.Ink, 0.04), null,
                new RectangleGeometry(new Rect(0, 0, 1, 1))));
            brush.Drawing = group;
            brush.Freeze();
            return brush;
        }

        /// <summary>四角制表符。</summary>
        public static TextBlock Corner(string glyph)
        {
            return new TextBlock
            {
                Text = glyph,
                FontFamily = Palette.Mono,
                FontSize = 13,
                Foreground = Palette.AlphaBrush(Palette.Corner, 0.55),
                IsHitTestVisible = false
            };
        }
    }
}
