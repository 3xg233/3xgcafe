using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace AgentHud
{
    /// <summary>
    /// 右键菜单的暗色主题。WPF 默认菜单是浅色的，和整个 HUD 不搭，
    /// 所以这里用一份精简的 ControlTemplate 重画：无圆角、1px 描边、Consolas、
    /// 勾选用荧光方块、子菜单箭头用右三角。
    /// </summary>
    public static class MenuStyles
    {
        const string ItemXaml = @"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
       TargetType='MenuItem'>
  <Setter Property='FontFamily' Value='Consolas'/>
  <Setter Property='FontSize' Value='10.5'/>
  <Setter Property='Foreground' Value='#DEDEDE'/>
  <Setter Property='SnapsToDevicePixels' Value='True'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='MenuItem'>
        <Grid>
          <Border x:Name='Bd' Background='Transparent' Padding='6,4,18,4'>
            <Grid>
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width='16'/>
                <ColumnDefinition Width='*'/>
                <ColumnDefinition Width='14'/>
              </Grid.ColumnDefinitions>
              <TextBlock x:Name='Mark' Grid.Column='0' Text='&#x25AA;' FontSize='8'
                         Foreground='#DFFF32' VerticalAlignment='Center' Visibility='Collapsed'/>
              <ContentPresenter Grid.Column='1' ContentSource='Header' RecognizesAccessKey='False'
                                VerticalAlignment='Center'/>
              <TextBlock x:Name='Arrow' Grid.Column='2' Text='&#x25B8;' FontSize='9'
                         Foreground='#6A6A6A' HorizontalAlignment='Right'
                         VerticalAlignment='Center' Visibility='Collapsed'/>
            </Grid>
          </Border>
          <Popup x:Name='PART_Popup' Placement='Right' HorizontalOffset='-2'
                 IsOpen='{TemplateBinding IsSubmenuOpen}' AllowsTransparency='True'
                 Focusable='False' PopupAnimation='Fade'>
            <Border Background='#F20E0E10' BorderBrush='#2A2A2A' BorderThickness='1' Padding='0,3'>
              <ItemsPresenter/>
            </Border>
          </Popup>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsHighlighted' Value='True'>
            <Setter TargetName='Bd' Property='Background' Value='#1FE8E8E8'/>
          </Trigger>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='Mark' Property='Visibility' Value='Visible'/>
          </Trigger>
          <Trigger Property='Role' Value='SubmenuHeader'>
            <Setter TargetName='Arrow' Property='Visibility' Value='Visible'/>
          </Trigger>
          <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.4'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";


        const string MenuXaml = @"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
       TargetType='ContextMenu'>
  <Setter Property='SnapsToDevicePixels' Value='True'/>
  <Setter Property='FontFamily' Value='Consolas'/>
  <Setter Property='FontSize' Value='10.5'/>
  <Setter Property='Foreground' Value='#DEDEDE'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='ContextMenu'>
        <Border Background='#F70E0E10' BorderBrush='#2A2A2A' BorderThickness='1' Padding='0,3'>
          <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>
        </Border>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";

        static Style _item;
        static Style _menu;
        static Style _separator;

        public static Style Item
        {
            get
            {
                if (_item == null)
                {
                    _item = (Style)XamlReader.Parse(ItemXaml);
                    _item.Seal();
                }
                return _item;
            }
        }

        public static Style Menu
        {
            get
            {
                if (_menu == null)
                {
                    _menu = (Style)XamlReader.Parse(MenuXaml);
                    _menu.Seal();
                }
                return _menu;
            }
        }

        public static Style Separator
        {
            get
            {
                if (_separator == null)
                {
                    var s = new Style(typeof(Separator));
                    var border = new FrameworkElementFactory(typeof(Border));
                    border.SetValue(Border.BackgroundProperty, Frozen(0xFF, 0x26, 0x26, 0x26));
                    border.SetValue(FrameworkElement.HeightProperty, 1.0);
                    border.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 4, 6, 4));
                    var tpl = new ControlTemplate(typeof(Separator)) { VisualTree = border };
                    s.Setters.Add(new Setter(Control.TemplateProperty, tpl));
                    s.Seal();
                    _separator = s;
                }
                return _separator;
            }
        }

        static SolidColorBrush Frozen(byte a, byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            brush.Freeze();
            return brush;
        }
    }
}
