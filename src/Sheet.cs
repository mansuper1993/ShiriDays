using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace Shiri
{
    // The window owns its form directly. The caption lives outside the form's
    // namescope and scroll area, so short screens retain a reachable close button.
    public static class Sheet
    {
        private const string Shell = @"
<ControlTemplate TargetType='Window'
 xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <Border x:Name='SheetFrame' BorderThickness='1' CornerRadius='14'
         Background='{DynamicResource Panel}' BorderBrush='{DynamicResource Hair}'>
  <Grid x:Name='SheetSurface'>
   <Grid.RowDefinitions><RowDefinition Height='49'/><RowDefinition/></Grid.RowDefinitions>
   <Border Background='{DynamicResource Panel}' BorderBrush='{DynamicResource Hair}' BorderThickness='0,0,0,1'>
    <Grid>
     <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
     <Grid x:Name='SheetDrag' Background='Transparent'>
      <Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition/></Grid.ColumnDefinitions>
      <Border x:Name='SheetIcon' Background='{DynamicResource Tint}' CornerRadius='9'
              Width='28' Height='28' Margin='19,0,10,0' IsHitTestVisible='False'/>
      <TextBlock x:Name='SheetTitle' Grid.Column='1' Foreground='{DynamicResource Ink}'
                 VerticalAlignment='Center' TextTrimming='CharacterEllipsis' IsHitTestVisible='False'
                 FontSize='16' FontWeight='SemiBold' Text='{TemplateBinding Title}'/>
     </Grid>
     <Button x:Name='SheetClose' Grid.Column='1' Width='32' Height='32' Padding='0' Margin='5,0,11,0'
             Style='{DynamicResource Plain}' Focusable='False' ToolTip='关闭' AutomationProperties.Name='关闭'>
      <Path Data='M1,1 L11,11 M11,1 L1,11' Stroke='{DynamicResource Hint}'
            StrokeThickness='1.6' StrokeStartLineCap='Round' StrokeEndLineCap='Round'/>
     </Button>
    </Grid>
   </Border>
   <AdornerDecorator Grid.Row='1'>
    <ContentPresenter ContentSource='Content' HorizontalAlignment='Stretch' VerticalAlignment='Stretch'/>
   </AdornerDecorator>
  </Grid>
 </Border>
</ControlTemplate>";

        public static void Apply(Window w)
        {
            w.WindowStyle = WindowStyle.None;
            w.ResizeMode = ResizeMode.NoResize;
            w.AllowsTransparency = true;
            w.Background = Brushes.Transparent;
            var content = w.Content as Control;
            if (content != null && content.Background == null)
                content.SetResourceReference(Control.BackgroundProperty, "Panel");
            var template = (ControlTemplate)XamlReader.Parse(Shell);
            w.Template = template;
            w.ApplyTemplate();
            var surface = (Grid)template.FindName("SheetSurface", w);
            surface.SizeChanged += delegate
            {
                surface.Clip = new RectangleGeometry(new Rect(surface.RenderSize), 13, 13);
            };
            var label = (TextBlock)template.FindName("SheetTitle", w);
            string title = w.Title ?? "";
            const string suffix = " · 拾日";
            if (title.EndsWith(suffix, StringComparison.Ordinal))
                title = title.Substring(0, title.Length - suffix.Length);
            label.Text = title;
            string glyph = title == "偏好设置" ? "settings" : title == "日期计算器" ? "calc" :
                title == "编辑日子" ? "pen" : title == "添加日子" ? "plus" :
                title.Contains("见面") ? "hourglass" : "calendar";
            ((Border)template.FindName("SheetIcon", w)).Child = Ui.Icon(glyph, 17, "Brand");
            var drag = (Grid)template.FindName("SheetDrag", w);
            drag.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.LeftButton != MouseButtonState.Pressed) return;
                e.Handled = true;
                w.DragMove();
            };
            ((Button)template.FindName("SheetClose", w)).Click += delegate { w.Close(); };
            // Let the calendar and combo boxes dismiss their own popups first.
            w.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key != Key.Escape || !w.IsVisible) return;
                e.Handled = true;
                w.Close();
            };
        }
    }
}
