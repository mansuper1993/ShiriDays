using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shiri
{
    internal static class DateToolTest
    {
        private static int tests;
        private static IEnumerable<DependencyObject> Children(DependencyObject root)
        {
            yield return root;
            foreach (var c in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
                foreach (var i in Children(c)) yield return i;
        }
        private static void Assert(bool passed, string key)
        {
            if (!passed) throw new InvalidOperationException(key);
            tests++;
        }
        private static void Shot(Window w, string file)
        {
            w.UpdateLayout();
            var root = (FrameworkElement)w.Content;
            var target = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            var bg = new DrawingVisual();
            using (var dc = bg.RenderOpen()) dc.DrawRectangle(w.Background, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
            target.Render(bg);
            target.Render(root);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(target));
            using (var stream = File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DateTool" + file + ".png"))) png.Save(stream);
        }
        private static void Pick(TextBox field, DateTime date)
        {
            var grid = (Grid)field.Parent;
            var popup = grid.Children.OfType<Popup>().Single();
            var button = grid.Children.OfType<Button>().Single();
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            field.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
            var cal = Children(popup.Child).OfType<Calendar>().Single();
            var labels = Children(popup.Child).OfType<Button>().Select(b => b.Content as string).ToList();
            Assert(labels.Contains("今天") && labels.Contains("明天") && !labels.Contains("公历") && !labels.Contains("农历"), "calculator popup controls");
            Assert(popup.IsOpen && cal.SelectedDate == DateTime.Parse(field.Text), "opened " + field.Name);
            cal.SelectedDate = date;
            cal.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(cal),
                Environment.TickCount, Key.Enter) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            Assert(!popup.IsOpen && field.Text == LunarPicker.Format(date), "selected " + field.Name);
        }
        private static void CheckTheme(bool dark)
        {
            var book = Store.Demo(DateTime.Today);
            book.Dark = dark;
            var owner = new MainWindow(book, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DateTool.json"), true);
            owner.ShowActivated = owner.ShowInTaskbar = false;
            owner.WindowStartupLocation = WindowStartupLocation.Manual;
            owner.Left = owner.Top = -10000;
            owner.Opacity = 0;
            owner.Show();
            var w = owner.MakeDateTool();
            w.ShowActivated = w.ShowInTaskbar = false;
            w.WindowStartupLocation = WindowStartupLocation.Manual;
            w.Left = w.Top = -10000;
            w.Opacity = 0;
            w.Show();
            string mode = dark ? "Dark" : "Light";
            Shot(w, mode);
            var nodes = Children(w).OfType<FrameworkElement>().ToList();
            var start = (TextBox)nodes.Single(n => n.Name == "CalcStart");
            var end = (TextBox)nodes.Single(n => n.Name == "CalcEnd");
            var days = (TextBox)nodes.Single(n => n.Name == "CalcDays");
            var result = (TextBlock)nodes.Single(n => n.Name == "CalcResult");
            var checks = nodes.OfType<CheckBox>().ToArray();
            var create = nodes.OfType<Button>().Single(b => b.IsDefault);
            Action<string> click = label => nodes.OfType<Button>().Single(b => b.Content as string == label).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            start.Text = "2024/2/28";
            days.Text = "1";
            Assert(result.Text == "2024 年 2 月 29 日", "leap shift");
            checks[0].IsChecked = true;
            Assert(result.Text == "2024 年 2 月 28 日", "inclusive start");
            days.Text = "0";
            Assert(!create.IsEnabled, "reject zero inclusive");
            checks[0].IsChecked = false;
            Assert(create.IsEnabled && result.Text == "2024 年 2 月 28 日", "zero distance");
            click("－ 减");
            click("7 天");
            Assert(result.Text == "2024 年 2 月 21 日", "subtract preset");
            start.Text = "19010219";
            Assert(!create.IsEnabled, "lower boundary");
            start.Text = "2099-12-31";
            click("＋ 加");
            Assert(!create.IsEnabled, "upper boundary");
            start.Text = "2026-02-29";
            Assert(!create.IsEnabled, "invalid leap day");
            start.Text = "2024-03-01";
            days.Text = "2147483647";
            Assert(!create.IsEnabled, "overflow prevention");
            click("日期间隔");
            end.Text = "2024-02-28";
            Assert(create.IsEnabled && result.Text == "2 天", "reverse interval");
            checks[1].IsChecked = true;
            Assert(result.Text == "3 天", "reverse interval including both");
            Shot(w, mode + "Interval");
            end.Text = start.Text;
            Assert(result.Text == "1 天", "inclusive same date");
            checks[1].IsChecked = false;
            Assert(result.Text == "0 天", "identical dates");
            Pick(start, new DateTime(2025, 7, 25));
            Pick(end, new DateTime(2025, 7, 26));
            Assert(result.Text == "1 天" && nodes.OfType<TextBlock>().Any(t => t.Text.Contains("农历闰六月初一"))
                && nodes.OfType<TextBlock>().Any(t => t.Text.Contains("农历闰六月初二")), "lunar interval previews");
            end.Text = "1901-02-18";
            Assert(!create.IsEnabled, "invalid end");
            click("重置");
            Assert(create.IsEnabled && result.Text == "30 天", "reset interval");
            w.Close();
            owner.Close();
        }
        [STAThread]
        public static int Main()
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            try
            {
                CheckTheme(false);
                CheckTheme(true);
                Console.WriteLine("PASS " + tests + " date tool checks");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
            finally { app.Shutdown(); }
        }
    }
}
