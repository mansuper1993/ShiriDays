using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Shiri
{
    public partial class MainWindow
    {
        internal FrameworkElement ProgressPanel()
        {
            var date = today.Date;
            var content = new StackPanel();
            content.Children.Add(TimeView.YearCard(date));
            content.Children.Add(TimeView.YearMap(date));
            content.Children.Add(new LifePlan(dataFile + ".life", date).Box);
            var scroll = Ui.Scroller(content);
            scroll.ScrollChanged += delegate {
                Thickness gap = new Thickness(0, 0, scroll.ComputedVerticalScrollBarVisibility == Visibility.Visible ? 7 : 0, 0);
                if (content.Margin != gap) content.Margin = gap;
            };
            return scroll;
        }

        internal FrameworkElement CompactYear(DateTime now)
        {
            int passed = now.DayOfYear - 1, length = TimeView.YearLength(now);
            var g = Ui.GridOf("*,a", "21,7,5");
            g.VerticalAlignment = VerticalAlignment.Center;
            Ui.Put(g, Ui.T("今年进度", 12, "Hint"));
            Ui.Put(g, Ui.T(TimeView.Percent(passed, length), 13, "Brand", true), 1);
            var line = TimeView.Meter(passed, length, 5, Ui.Dark ? "#324742" : "#D4E4DF");
            Grid.SetColumnSpan(line, 2);
            Ui.Put(g, line, 0, 2);
            return g;
        }

        private static class TimeView
        {
            internal static int YearLength(DateTime now) { return DateTime.IsLeapYear(now.Year) ? 366 : 365; }
            internal static string Percent(int passed, int total)
            {
                // Do not round a long plan up to 100% while some days are still left.
                double percent = passed >= total ? 100 : Math.Min(99.9, 100.0 * passed / total);
                return percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
            }

            internal static FrameworkElement Meter(int passed, int total, int height, string track)
            {
                var line = Ui.GridOf("*,*", "*");
                passed = Math.Min(total, Math.Max(0, passed));
                line.ColumnDefinitions[0].Width = new GridLength(passed, GridUnitType.Star);
                line.ColumnDefinitions[1].Width = new GridLength(total - passed, GridUnitType.Star);
                var fill = Ui.Block("Brand", height * .5);
                Ui.Put(line, fill);
                var bg = Ui.Block(track, height * .5, line);
                bg.Height = height;
                AutomationProperties.SetName(bg, Percent(passed, total));
                return bg;
            }

            internal static Border Card(UIElement contents)
            {
                var box = Ui.Block("Panel", 16, contents);
                box.Margin = Ui.M(0, 14);
                box.Padding = new Thickness(22, 17, 22, 18);
                box.BorderBrush = Ui.B("Hair");
                box.BorderThickness = new Thickness(1);
                return box;
            }

            // Keep the sun circular even as the hills stretch to the available width.
            private static DrawingBrush Landscape(ScaleTransform orb)
            {
                bool dark = Ui.Dark;
                var group = new DrawingGroup();
                using (var dc = group.Open())
                {
                    var sky = new LinearGradientBrush(Ui.Hex(dark ? "#193B38" : "#DDF3EB").Color,
                        Ui.Hex(dark ? "#243750" : "#E4F1F8").Color, 0);
                    dc.DrawRectangle(sky, null, new Rect(0, 0, 820, 194));
                    Action<string, string, string> paint = (day, night, path) =>
                        dc.DrawGeometry(Ui.Hex(dark ? night : day), null, Geometry.Parse(path));
                    var sun = new Point(676, 67);
                    dc.PushTransform(orb);
                    dc.DrawEllipse(Ui.Hex(dark ? "#114CE7E0" : "#66FFF6D8"), null, sun, 52, 52);
                    dc.DrawEllipse(Ui.Hex(dark ? "#315BEDDD" : "#9BFFF2C9"), null, sun, 42, 42);
                    dc.DrawEllipse(Ui.Hex(dark ? "#E3F3E5" : "#F6BE72"), null, sun, 31, 31);
                    if (dark) dc.DrawEllipse(Ui.Hex("#2C525F"), null, new Point(664, 58), 27, 27);
                    dc.Pop();
                    paint("#B3DCD6", "#315363", "M388,194 Q455,136 502,133 Q533,126 567,97 L616,69 650,91 695,108 759,62 820,78 820,194Z");
                    paint("#8BCBC3", "#306065", "M466,194 Q532,155 571,144 Q635,128 687,98 Q710,88 749,70 L790,49 820,43 820,194Z");
                    paint("#65B4AD", "#285057", "M426,194 Q472,168 516,161 Q586,150 630,157 Q689,146 732,125 Q779,105 820,100 L820,194Z");
                    paint("#CEEBDF", "#367273", "M388,194 Q470,161 526,166 Q575,171 618,160 Q645,154 731,143 L820,154 820,194Z");
                    paint("#39938D", "#1F4549", "M623,194 Q678,179 732,155 Q788,134 820,135 L820,194Z");
                    paint("#247770", "#17373D", "M717,194 Q781,173 820,163 L820,194Z");
                    foreach (var p in new[] { new Point(754, 153), new Point(777, 144), new Point(798, 138) })
                    {
                        dc.PushTransform(new TranslateTransform(p.X, p.Y));
                        double size = (p.X - 710) / 79;
                        dc.PushTransform(new ScaleTransform(size, size));
                        paint("#348B86", "#1F4549", "M0,-59 L-10,-33 -5,-34 -15,-14 -9,-16 -18,3 18,3 9,-16 15,-14 5,-34 10,-33Z");
                        dc.Pop(); dc.Pop();
                    }
                    var birds = new Pen(Ui.Hex(dark ? "#B9D7D7" : "#467B7C"), 1.8);
                    birds.StartLineCap = birds.EndLineCap = PenLineCap.Round;
                    dc.DrawGeometry(null, birds, Geometry.Parse("M501,61 Q508,59 515,65 Q519,57 527,56 M544,44 Q550,44 554,48 Q557,42 563,41 M564,73 Q569,72 573,76 Q575,71 580,70"));
                }
                return new DrawingBrush(group) { Stretch = Stretch.Fill };
            }

            internal static FrameworkElement YearCard(DateTime date)
            {
                int done = date.DayOfYear - 1, total = YearLength(date);
                var frame = Ui.GridOf("*,*", "*");
                frame.ColumnDefinitions[0].Width = new GridLength(1.15, GridUnitType.Star);
                var body = new StackPanel { Margin = new Thickness(25, 19, 6, 19) };
                Ui.Put(frame, body);
                string ink = Ui.Dark ? "#EFFBF8" : "#173F3B";
                string subtle = Ui.Dark ? "#C3DEDA" : "#406662";
                var label = Ui.T(date.Year + " 年进度", 17, ink, true);
                var length = Ui.T((total == 366 ? "闰年  ·  " : "") + total + " 天", 13, subtle);
                length.Margin = Ui.M(12, 2);
                body.Children.Add(Ui.Row(label, length));
                var number = Ui.T(Percent(done, total), 46, ink, true);
                number.FontFamily = new FontFamily("Segoe UI Semibold");
                number.Name = "YearPercent";
                number.Margin = Ui.M(0, 0, 0, 10);
                body.Children.Add(number);
                var meter = Meter(done, total, 8, Ui.Dark ? "#3A5958" : "#BDDED6");
                body.Children.Add(meter);
                var status = Ui.T("已过 " + done + " 天    ·    剩余 " + (total - done) + " 天（含今天）", 13, subtle);
                status.Margin = Ui.M(0, 11);
                body.Children.Add(status);
                var banner = Ui.Block("Tint", 17, frame);
                var orb = new ScaleTransform(1, 1, 676, 67);
                banner.Background = Landscape(orb);
                banner.SizeChanged += delegate {
                    if (banner.ActualWidth > 0) orb.ScaleX = Math.Min(2, 820 * banner.ActualHeight / (194 * banner.ActualWidth));
                };
                return banner;
            }

            private static FrameworkElement Legend(string text, string color)
            {
                var chip = Ui.Block(color, 3);
                chip.Width = chip.Height = 10;
                chip.Margin = Ui.M(15, 0, 6);
                return Ui.Row(chip, Ui.T(text, 12, "Hint"));
            }

            internal static FrameworkElement YearMap(DateTime date)
            {
                var panel = new StackPanel();
                var title = Ui.GridOf("*,a", "26");
                Ui.Put(title, Ui.T("这一年的每一天", 16, "Ink", true));
                Ui.Put(title, Ui.Row(Legend("已过", "Brand"), Legend("今天", DayTiles.Gold),
                    Legend("未来", DayTiles.Empty)), 1);
                panel.Children.Add(title);
                var map = new DayTiles(date);
                var calendar = Ui.GridOf("22,*", "25,*");
                calendar.Margin = Ui.M(0, 7, 0, 12);
                var ruler = new Grid();
                for (int i = 0; i < map.Columns; i++) ruler.ColumnDefinitions.Add(new ColumnDefinition());
                for (int month = 1; month <= 12; month++)
                {
                    int col = (map.Offset + new DateTime(date.Year, month, 1).DayOfYear - 1) / 7;
                    var m = Ui.T(month + "月", 11, month == date.Month ? "Brand" : "Hint", month == date.Month);
                    Grid.SetColumnSpan(m, 4);
                    Ui.Put(ruler, m, col);
                }
                Ui.Put(calendar, ruler, 1);
                var labels = Ui.GridOf("*", "*,*,*,*,*,*,*");
                for (int i = 0; i < 7; i += 2) Ui.Put(labels, Ui.T("一二三四五六日"[i].ToString(), 10, "Hint"), 0, i);
                Ui.Put(calendar, labels, 0, 1);
                Ui.Put(calendar, map, 1, 1);
                panel.Children.Add(calendar);
                var stats = Ui.GridOf("a,*,a", "21");
                int done = date.Day - 1, length = DateTime.DaysInMonth(date.Year, date.Month);
                Ui.Put(stats, Ui.T("本月进度  " + Percent(done, length), 13, "Brand", true));
                var line = Meter(done, length, 5, DayTiles.Empty);
                line.Margin = Ui.M(15, 0, 15);
                Ui.Put(stats, line, 1);
                Ui.Put(stats, Ui.T("已过 " + done + " 天  /  共 " + length + " 天", 12, "Hint"), 2);
                panel.Children.Add(stats);
                return Card(panel);
            }

            // One lightweight drawing for 365/366 cells. Columns follow calendar weeks, Monday first.
            private sealed class DayTiles : FrameworkElement
            {
                internal static string Empty { get { return Ui.Dark ? "#36434A" : "#E5ECEC"; } }
                internal static string Gold { get { return Ui.Dark ? "#FFBC76" : "#EC9443"; } }
                internal readonly int Columns, Offset;
                private readonly DateTime start, today;
                private readonly int total;
                private readonly TextBlock hover = Ui.T("", 13, "Ink");
                private readonly Brush[] greens;
                private readonly Brush future = Ui.B(Empty), current = Ui.B(Gold);

                internal DayTiles(DateTime now)
                {
                    today = now;
                    start = new DateTime(now.Year, 1, 1);
                    total = YearLength(now);
                    Offset = ((int)start.DayOfWeek + 6) % 7;
                    Columns = (total + Offset + 6) / 7;
                    greens = Ui.Dark
                        ? new[] { Ui.B("#418F83"), Ui.B("#52AE98"), Ui.B("#5EC6AD"), Ui.B("#65D4BC") }
                        : new[] { Ui.B("#79BCAD"), Ui.B("#52AB97"), Ui.B("#32917F"), Ui.B("#187865") };
                    ToolTip = new ToolTip { Content = hover, Background = Ui.B("Panel"), BorderBrush = Ui.B("Hair"), Padding = new Thickness(10, 6, 10, 6) };
                    ToolTipService.SetInitialShowDelay(this, 100);
                    AutomationProperties.SetName(this, "全年日历，今天是第 " + now.DayOfYear + " 天");
                }

                protected override Size MeasureOverride(Size available)
                {
                    return new Size(0, Math.Max(78, Math.Min(148, available.Width / Columns * 7)));
                }

                protected override void OnRender(DrawingContext dc)
                {
                    dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
                    double x = ActualWidth / Columns, y = ActualHeight / 7;
                    double gap = Math.Min(3.5, Math.Min(x, y) * .21);
                    for (int i = 0; i < total; i++)
                    {
                        int pos = i + Offset;
                        Brush tone = i == today.DayOfYear - 1 ? current : i >= today.DayOfYear ? future : greens[i * 4 / total];
                        var cell = new Rect(pos / 7 * x + gap / 2, pos % 7 * y + gap / 2, x - gap, y - gap);
                        dc.DrawRoundedRectangle(tone, null, cell, 2, 2);
                    }
                }

                protected override void OnMouseMove(MouseEventArgs e)
                {
                    base.OnMouseMove(e);
                    if (ActualWidth <= 0 || ActualHeight <= 0) return;
                    var p = e.GetPosition(this);
                    int index = (int)(p.X / ActualWidth * Columns) * 7 + (int)(p.Y / ActualHeight * 7) - Offset;
                    if (index < 0 || index >= total) { hover.Text = today.Year + " 年"; return; }
                    DateTime date = start.AddDays(index);
                    hover.Text = Ui.Stamp(date) + (Dates.HasLunar(date) ? "  ·  农历" + Dates.Lunar(date) : "") +
                        "  ·  " + Ui.Summary((date - today).Days);
                }
            }
        }

        private sealed class LifePlan
        {
            internal readonly Border Box;
            private readonly string path;
            private readonly DateTime today;
            private readonly StackPanel panel = new StackPanel();
            private readonly TextBlock error = Ui.T("", 13, "Danger");
            private DateTime birth;
            private int years = 80;
            private bool saved, unreadable;
            private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

            internal LifePlan(string settingsPath, DateTime date)
            {
                path = settingsPath;
                today = date;
                Box = TimeView.Card(panel);
                Read();
                if (saved) ShowPlan(); else Edit();
            }

            private bool Parse(string birthday, string count, out DateTime date, out int span)
            {
                span = 0;
                return LunarPicker.TryParse(birthday, out date)
                    && date <= today && Int32.TryParse(count.Trim(), NumberStyles.None, Culture, out span)
                    && span >= 1 && span <= 150 && date.Year + span <= 9999;
            }

            private void Read()
            {
                try
                {
                    if (!File.Exists(path)) return;
                    if (new FileInfo(path).Length > 128) { unreadable = true; return; }
                    var lines = File.ReadAllLines(path, Encoding.UTF8);
                    if (lines.Length == 0) return;
                    DateTime date;
                    int span;
                    if (lines.Length != 2 || !Parse(lines[0], lines[1], out date, out span)) { unreadable = true; return; }
                    birth = date;
                    years = span;
                    saved = true;
                }
                catch (IOException) { unreadable = true; }
                catch (UnauthorizedAccessException) { unreadable = true; }
            }

            private void Save(DateTime date, int span)
            {
                string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                    File.WriteAllLines(tmp, new[] { date.ToString("yyyy-MM-dd", Culture), span.ToString(Culture) }, new UTF8Encoding(false));
                    if (File.Exists(path)) File.Replace(tmp, path, null);
                    else File.Move(tmp, path);
                    birth = date;
                    years = span;
                    saved = true;
                    ShowPlan();
                }
                catch (IOException) { Notify("未能保存，请检查文件是否被占用。"); }
                catch (UnauthorizedAccessException) { Notify("没有写入权限，请检查数据目录。"); }
                finally
                {
                    try { if (File.Exists(tmp)) File.Delete(tmp); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }

            private void Clear()
            {
                try
                {
                    if (File.Exists(path)) File.Delete(path);
                    saved = unreadable = false;
                    birth = default(DateTime);
                    years = 80;
                    Edit();
                }
                catch (IOException) { Notify("未能清空，请检查文件是否被占用。"); }
                catch (UnauthorizedAccessException) { Notify("没有清空此文件的权限。"); }
            }

            private void Notify(string message)
            {
                error.Text = message;
                error.Visibility = message == "" ? Visibility.Collapsed : Visibility.Visible;
                error.Margin = Ui.M(0, 8);
            }

            private void Header(bool editing)
            {
                panel.Children.Clear();
                Notify("");
                var title = Ui.GridOf("*,a", "30");
                Ui.Put(title, Ui.T("人生进度", 16, "Ink", true));
                if (!editing || unreadable)
                {
                    var clear = Ui.Btn("清空", delegate { });
                    clear.Height = 30;
                    clear.FontSize = 13;
                    clear.Foreground = Ui.B("Hint");
                    var change = Ui.Btn("修改", Edit, "Secondary");
                    change.Height = 30;
                    change.FontSize = 13;
                    change.Visibility = unreadable ? Visibility.Collapsed : Visibility.Visible;
                    var cancel = Ui.Btn("取消", delegate { if (saved) ShowPlan(); else Edit(); });
                    cancel.Height = 30;
                    cancel.Visibility = Visibility.Collapsed;
                    clear.Click += delegate {
                        if (cancel.Visibility == Visibility.Visible) { Clear(); return; }
                        clear.Content = "确认清空";
                        clear.Foreground = Ui.B("Danger");
                        change.Visibility = Visibility.Collapsed;
                        cancel.Visibility = Visibility.Visible;
                    };
                    Ui.Put(title, Ui.Row(cancel, clear, change), 1);
                }
                else Ui.Put(title, Ui.T("仅保存在本机", 12, "Hint"), 1);
                panel.Children.Add(title);
            }

            private void Footer()
            {
                var hint = Ui.T("只按你设定的时间跨度计算，不预测健康或寿命。", 12, "Hint");
                hint.Margin = Ui.M(0, 11);
                panel.Children.Add(hint);
                panel.Children.Add(error);
            }

            private Border Field(TextBox field, string caption, string placeholder)
            {
                AutomationProperties.SetName(field, caption);
                field.FontSize = 14;
                field.BorderThickness = new Thickness(0);
                field.Padding = new Thickness(0);
                field.Foreground = Ui.B("Ink");
                field.CaretBrush = Ui.B("Brand");
                field.VerticalContentAlignment = VerticalAlignment.Center;
                field.Background = Brushes.Transparent;
                var layout = Ui.GridOf("a,*,a", "*");
                var name = Ui.T(caption, 13, "Hint");
                name.Margin = Ui.M(0, 0, 9);
                Ui.Put(layout, name);
                var hint = Ui.T(placeholder, 13, "Hint");
                hint.IsHitTestVisible = false;
                Ui.Put(layout, hint, 1);
                if (field.Name == "LifeBirth") Ui.Put(layout, LunarPicker.Field(field, today), 1);
                else Ui.Put(layout, field, 1);
                if (field.Name == "LifeYears") Ui.Put(layout, Ui.T("岁", 13, "Hint"), 2);
                var block = Ui.Block("Page", 9, layout);
                block.Height = 40;
                block.BorderThickness = new Thickness(1);
                block.BorderBrush = Ui.B("Hair");
                block.Padding = new Thickness(11, 0, 8, 0);
                Action update = () => hint.Visibility = field.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                field.TextChanged += delegate { update(); };
                field.GotKeyboardFocus += delegate { block.BorderBrush = Ui.B("Brand"); field.SelectAll(); };
                field.LostKeyboardFocus += delegate { block.BorderBrush = Ui.B("Hair"); };
                update();
                return block;
            }

            private void Edit()
            {
                Header(true);
                if (unreadable)
                {
                    Footer();
                    Notify("无法读取人生进度设置。原文件已保留，清空后可重新填写。");
                    return;
                }
                var inputs = Ui.GridOf("*,10,137,10,a,a", "42");
                inputs.Margin = Ui.M(0, 11);
                var day = new TextBox { Name = "LifeBirth", MaxLength = 20, Text = saved ? birth.ToString("yyyy-MM-dd", Culture) : "" };
                var age = new TextBox { Name = "LifeYears", MaxLength = 4, Text = years.ToString(Culture) };
                var lunar = Ui.T("", 12, "Brand");
                lunar.Margin = Ui.M(0, 8);
                Action preview = delegate {
                    DateTime date;
                    bool valid = LunarPicker.TryParse(day.Text, out date) && date <= today && Dates.HasLunar(date);
                    lunar.Text = valid ? "农历" + Dates.Lunar(date) : "";
                    lunar.Visibility = valid ? Visibility.Visible : Visibility.Collapsed;
                };
                day.TextChanged += delegate { preview(); };
                preview();
                Ui.Put(inputs, Field(day, "出生日期", "年-月-日"), 0);
                Ui.Put(inputs, Field(age, "目标年龄", ""), 2);
                age.ToolTip = "可设 1 至 150 岁";
                var submit = Ui.Btn(saved ? "保存" : "保存并查看", delegate {
                    DateTime date;
                    int span;
                    if (!Parse(day.Text, age.Text, out date, out span))
                    {
                        bool badDay = date == default(DateTime) || date > today;
                        Notify(badDay ? "请输入有效的出生日期，不能晚于今天。可使用 8 位年月日。" : "目标年龄应为 1 至 150 之间的整数。");
                        (badDay ? day : age).Focus();
                        return;
                    }
                    Save(date, span);
                }, "Primary");
                submit.Name = "SaveLife";
                submit.Height = 40;
                if (saved) Ui.Put(inputs, Ui.Btn("取消", ShowPlan), 4);
                Ui.Put(inputs, submit, 5);
                inputs.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                    if (e.Key != Key.Enter || (!day.IsKeyboardFocused && !age.IsKeyboardFocused)) return;
                    e.Handled = true;
                    submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                };
                panel.Children.Add(inputs);
                panel.Children.Add(lunar);
                Footer();
            }

            private void ShowPlan()
            {
                Header(false);
                DateTime target = birth.AddYears(years);
                int total = (target - birth).Days, passed = (today - birth).Days;
                var stats = Ui.GridOf("a,*,a", "41");
                stats.Margin = Ui.M(0, 3, 0, 7);
                var pct = Ui.T(TimeView.Percent(passed, total), 25, "Brand", true);
                pct.Name = "LifePercent";
                pct.FontFamily = new FontFamily("Segoe UI Semibold");
                Ui.Put(stats, pct);
                var label = Ui.T("目标 " + years + " 岁", 14, "Ink", true);
                label.Margin = Ui.M(13, 4);
                Ui.Put(stats, label, 1);
                string remaining = passed >= total ? "已到达目标日期" : "还有 " + (total - passed) + " 天";
                Ui.Put(stats, Ui.T(remaining, 13, "Hint"), 2);
                panel.Children.Add(stats);
                panel.Children.Add(TimeView.Meter(passed, total, 8, "Soft"));
                var timeline = Ui.GridOf("*,a", "21");
                timeline.Margin = Ui.M(0, 8);
                Ui.Put(timeline, Ui.T(birth.ToString("yyyy.MM.dd", Culture) + "  ·  出生", 12, "Hint"));
                Ui.Put(timeline, Ui.T("目标  ·  " + target.ToString("yyyy.MM.dd", Culture), 12, "Hint"), 1);
                panel.Children.Add(timeline);
                Footer();
            }
        }
    }
}
