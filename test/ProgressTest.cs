using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shiri
{
#if PROGRESS_ONLY
    public partial class MainWindow
    {
        internal DateTime today;
        internal string dataFile;
    }
#endif
    internal static class ProgressTest
    {
        private static readonly string PathBase = AppDomain.CurrentDomain.BaseDirectory;
        private static int tests;
        private static FrameworkElement page;
        private static MainWindow owner;
        private static IEnumerable<FrameworkElement> Children(DependencyObject parent)
        {
            if (parent is FrameworkElement) yield return (FrameworkElement)parent;
            foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
                foreach (var node in Children(child)) yield return node;
        }

        private static T Named<T>(string name) where T : FrameworkElement
        {
            return Children(page).OfType<T>().Single(x => x.Name == name);
        }
        private static void Press(string title)
        {
            Children(page).OfType<Button>().Single(b => b.Content as string == title).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        private static void Check(bool b, string key)
        {
            if (!b) throw new Exception(key);
            tests++;
        }
        private static bool Text(string s) { return Children(page).OfType<TextBlock>().Any(t => t.Text.Contains(s)); }
        private static void CheckLife(string actual, string perceived)
        {
            Check(Named<TextBlock>("LifePercent").Text == actual, "actual progress " + actual);
            Check(Named<TextBlock>("LifePerceivedPercent").Text == perceived, "perceived progress " + perceived);
        }
        private static void Snap(string name, int width, int height)
        {
            var body = Ui.Block("Page", 0, page);
            var size = new Size(width, height);
            body.SetValue(TextBlock.FontFamilyProperty, new FontFamily("Microsoft YaHei UI"));
            body.SetValue(TextBlock.FontSizeProperty, 14.0);
            body.UseLayoutRounding = true;
            body.SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(body, TextFormattingMode.Display);
            body.Measure(size);
            body.Arrange(new Rect(size));
            body.UpdateLayout();
            var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            target.Render(body);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(target));
            using (var file = File.Create(Path.Combine(PathBase, "Progress" + name + ".png"))) png.Save(file);
            body.Child = null;
        }

        private static void Run(string file)
        {
            string life = file + ".life";
            Ui.Theme(false);
#if PROGRESS_ONLY
            owner = new MainWindow { dataFile = file };
#else
            owner = new MainWindow(Store.Demo(DateTime.Today), file, true);
#endif
            owner.today = new DateTime(2026, 12, 26);
            page = owner.ProgressPanel();
            Check(Text("359 天") && Text("6 天（含今天）") && Text("98.4%"), "year end");
            Check(!File.Exists(life), "no writes on open");
            Snap("First", 756, 655);
            Check(Named<TextBox>("LifeBirth").Text == "" && Named<TextBox>("LifeYears").Text == "80", "absence defaults");
            Named<TextBox>("LifeBirth").Text = "2026-12-27";
            Check(!Text("农历") && Named<Button>("LifeBirthCalendar") != null, "birth picker without future preview");
            var picker = Named<System.Windows.Controls.Primitives.Popup>("LifeBirthPicker");
            Check(Children(picker.Child).OfType<Calendar>().Single().DisplayDateEnd == owner.today, "birth date limit");
            Check(Children(picker.Child).OfType<Button>().Single(b => b.Name == "Tomorrow").Visibility == Visibility.Collapsed,
                "hide tomorrow on birthday picker");
            Press("保存并查看");
            Check(!File.Exists(life) && Text("不能晚于今天"), "future date");
            Named<TextBox>("LifeBirth").Text = "2025-02-29";
            Press("保存并查看");
            Check(!File.Exists(life), "not a leap day");
            Named<TextBox>("LifeBirth").Text = "20000229";
            Check(Text("农历" + Dates.Lunar(new DateTime(2000, 2, 29))), "birth lunar preview");
            Named<TextBox>("LifeYears").Text = "151";
            Press("保存并查看");
            Check(!File.Exists(life) && Text("150"), "age limit");
            Named<TextBox>("LifeYears").Text = "81";
            Press("保存并查看");
            Check(File.Exists(life) && Text("2081.02.28"), "leap day anniversary clamp");
            Ui.Theme(true);
            owner.today = new DateTime(2024, 2, 29);
            page = owner.ProgressPanel();
            Check(Text("366 天") && Text("59 天") && Text("307 天") && Text("16.1%"), "leap day ratio");
            Check(Text("2081.02.28"), "persists across creation");
            CheckLife("29.6%", "54.4%");
            Snap("Dark", 756, 675);
            Press("修改");
            Check(Named<TextBox>("LifeBirth").Text == "2000-02-29", "saved value");
            Named<TextBox>("LifeYears").Text = "50";
            Press("取消");
            Check(Text("2081.02.28"), "cancel editing");
            CheckLife("29.6%", "54.4%");
            Press("修改");
            Named<TextBox>("LifeYears").Text = "24";
            Press("保存");
            Check(Text("已到达目标日期") && Text("100.0%"), "end date exactly");
            CheckLife("100.0%", "100.0%");
            Check(File.ReadAllLines(life)[1] == "24", "atomic replacement");
            Press("清空");
            Check(File.Exists(life), "confirm before clearing");
            Press("取消");
            Check(File.Exists(life), "clear cancelled");
            Press("清空");
            Press("确认清空");
            Check(!File.Exists(life) && Named<TextBox>("LifeBirth").Text == "", "clear removes life only");
            Check(!Text("体感进度"), "clear removes perceived progress");
            Ui.Theme(false);
            owner.today = new DateTime(2012, 1, 1);
            page = owner.ProgressPanel();
            Check(Text("0.0%") && Text("366 天（含今天）"), "Sunday leap year");
            Snap("Small", 550, 420);
            Check(((ScrollViewer)page).ScrollableHeight > 0, "scrollable");
            owner.today = new DateTime(2026, 6, 12);
            page = owner.ProgressPanel();
            Snap("Wide", 1190, 810);
            var birth = new DateTime(1986, 6, 12);
            Named<TextBox>("LifeBirth").Text = "19860612";
            Press("保存并查看");
            CheckLife("50.0%", "70.7%");
            Check(Text("实际进度") && Text("体感进度") && Text("还有 14610 天"), "comparison and unchanged days");
            Snap("Life", 756, 660);
            Action<int, string, string> atDay = (days, actual, perceived) => {
                owner.today = birth.AddDays(days);
                page = owner.ProgressPanel();
                CheckLife(actual, perceived);
            };
            atDay(0, "0.0%", "0.0%");
            atDay(7305, "25.0%", "50.0%");
            atDay(21915, "75.0%", "86.6%");
            atDay(29219, "99.9%", "99.9%");
            Check(Text("还有 1 天"), "no premature completion");
            atDay(29220, "100.0%", "100.0%");
            atDay(29221, "100.0%", "100.0%");
            Snap("LifeNarrow", 550, 660);
            page = owner.CompactYear(new DateTime(2024, 12, 31));
            Snap("Compact", 128, 42);
            Check(Text("99.7%") && page.ActualHeight <= 65, "compact");
            File.WriteAllText(life, "corrupt");
            page = owner.ProgressPanel();
            Check(Text("原文件已保留") && File.ReadAllText(life) == "corrupt", "invalid file preserved");
            Press("清空");
            Press("确认清空");
            Check(!File.Exists(life) && !File.Exists(file), "date book remains untouched");
        }

        [STAThread]
        public static int Main()
        {
            string path = Path.Combine(PathBase, "Progress" + Guid.NewGuid().ToString("N") + ".json");
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            try { Run(path); Console.WriteLine("PASS " + tests + " progress checks"); return 0; }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
            finally
            {
                if (File.Exists(path + ".life")) File.Delete(path + ".life");
                app.Shutdown();
            }
        }
    }
}
