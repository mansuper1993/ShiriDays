using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Shiri
{
    public partial class MainWindow
    {
        internal void ShowDateTool() { MakeDateTool().ShowDialog(); }

        internal Window MakeDateTool()
        {
            var panel = new StackPanel();
            var dialog = Dialog("日期计算器", 510, panel);
            new DateCalculator(this, dialog, panel);
            return dialog;
        }

        private sealed class DateCalculator
        {
            private static readonly DateTime First = new DateTime(1901, 2, 19);
            private static readonly DateTime Last = new DateTime(2099, 12, 31);
            private static readonly string[] Formats = { "yyyy-M-d", "yyyy/M/d", "yyyy.M.d", "yyyyMMdd", "yyyy年M月d日" };
            private static readonly int[] Presets = { 7, 30, 100, 365 };
            private readonly Button forward, backward, shift, interval, create;
            private readonly Button[] shortcuts = new Button[Presets.Length];
            private readonly StackPanel offsets = new StackPanel(), ending = new StackPanel();
            private readonly TextBox start = Input("基准日", "CalcStart"), end = Input("结束日", "CalcEnd");
            private readonly TextBox count = Input("天数", "CalcDays");
            private readonly TextBlock startLabel = Ui.T("基准日", 14, "Ink", true);
            private readonly TextBlock startInfo = Ui.T("", 12, "Hint"), endInfo = Ui.T("", 12, "Hint");
            private readonly TextBlock caption = Ui.T("", 13, "Brand", true);
            private readonly TextBlock result = Ui.T("", 28, "Ink", true);
            private readonly TextBlock summary = Ui.T("", 13, "Ink");
            private readonly CheckBox includeStart, includeBoth;
            private readonly Border card;
            private bool measuring, subtract;
            private DateTime selected;

            internal DateCalculator(MainWindow owner, Window dialog, StackPanel panel)
            {
                shift = Ui.Btn("日期推算", () => SetMode(false));
                interval = Ui.Btn("日期间隔", () => SetMode(true));
                panel.Children.Add(Segment(shift, interval));
                start.Text = Format(DateTime.Today);
                end.Text = Format(DateTime.Today.AddDays(30));
                panel.Children.Add(DateRow(start, startLabel, startInfo));

                var label = Ui.T("推算天数", 14, "Ink", true);
                label.Margin = Ui.M(0, 17, 0, 8);
                offsets.Children.Add(label);
                var line = Ui.GridOf("158,12,*", "42");
                forward = Ui.Btn("＋ 加", () => { subtract = false; Refresh(); });
                backward = Ui.Btn("－ 减", () => { subtract = true; Refresh(); });
                Ui.Put(line, Segment(forward, backward));
                count.Text = "30";
                count.MaxLength = 10;
                var amount = Ui.GridOf("*,30", "*");
                Ui.Put(amount, count);
                Ui.Put(amount, Ui.T("天", 14, "Hint"), 1);
                Ui.Put(line, InputBorder(amount, count), 2);
                offsets.Children.Add(line);
                var quick = Ui.GridOf("*,*,*,*", "32");
                quick.Margin = Ui.M(0, 10);
                for (int i = 0; i < Presets.Length; i++)
                {
                    string days = Presets[i].ToString(CultureInfo.InvariantCulture);
                    var b = shortcuts[i] = Ui.Btn(days + " 天", () => count.Text = days);
                    b.Height = 32;
                    b.FontSize = 13;
                    b.Margin = Ui.M(i == 0 ? 0 : 4, 0, i == Presets.Length - 1 ? 0 : 4);
                    Ui.Put(quick, b, i);
                }
                offsets.Children.Add(quick);
                includeStart = owner.Check("把基准日算作第 1 天", false);
                includeBoth = owner.Check("包含首尾两天", false);
                includeBoth.Margin = includeStart.Margin = Ui.M(1, 16, 0, 17);
                offsets.Children.Add(includeStart);
                panel.Children.Add(offsets);
                ending.Children.Add(DateRow(end, Ui.T("结束日", 14, "Ink", true), endInfo));
                ending.Children.Add(includeBoth);
                panel.Children.Add(ending);

                var readout = new StackPanel();
                result.Name = "CalcResult";
                result.Margin = Ui.M(0, 4, 0, 5);
                readout.Children.Add(caption);
                readout.Children.Add(result);
                readout.Children.Add(summary);
                card = Ui.Block("Tint", 14, readout);
                card.Padding = new Thickness(19, 14, 19, 16);
                panel.Children.Add(card);
                var bar = Ui.GridOf("a,*,a,a", "40");
                bar.Margin = Ui.M(0, 19);
                var reset = Ui.Btn("重置", delegate {
                    start.Text = Format(DateTime.Today);
                    end.Text = Format(DateTime.Today.AddDays(30));
                    count.Text = "30";
                    subtract = false;
                    includeBoth.IsChecked = includeStart.IsChecked = false;
                    Refresh();
                });
                reset.Foreground = Ui.B("Hint");
                Ui.Put(bar, reset);
                var close = Ui.Btn("关闭", dialog.Close);
                close.Margin = Ui.M(0, 0, 9);
                Ui.Put(bar, close, 2);
                create = Ui.Btn("", delegate {
                    DateTime chosen = selected;
                    dialog.Close();
                    owner.NewOn(chosen);
                }, "Primary");
                create.IsDefault = true;
                Ui.Put(bar, create, 3);
                panel.Children.Add(bar);
                foreach (var input in new[] { start, end, count }) input.TextChanged += delegate { Refresh(); };
                foreach (var box in new[] { includeStart, includeBoth })
                {
                    box.Checked += delegate { Refresh(); };
                    box.Unchecked += delegate { Refresh(); };
                }
                SetMode(false);
            }

            private static string Format(DateTime date)
            {
                return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            private static bool Read(TextBox input, out DateTime date)
            {
                return DateTime.TryParseExact(input.Text.Trim(), Formats, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out date) && date >= First && date <= Last;
            }

            private static string LunarInfo(DateTime d)
            {
                return "星期" + "日一二三四五六"[(int)d.DayOfWeek] + "  ·  农历" + Dates.Lunar(d);
            }

            private static TextBox Input(string label, string name)
            {
                var field = new TextBox {
                    Name = name, FontSize = 16, MaxLength = 20, Background = Ui.B("Panel"),
                    Foreground = Ui.B("Ink"), CaretBrush = Ui.B("Brand"), BorderThickness = new Thickness(0),
                    Padding = Ui.M(11, 0, 4), VerticalContentAlignment = VerticalAlignment.Center
                };
                AutomationProperties.SetName(field, label);
                field.GotKeyboardFocus += delegate { field.SelectAll(); };
                return field;
            }

            private static Border InputBorder(UIElement child, TextBox field)
            {
                var box = Ui.Block("Panel", 9, child);
                box.BorderBrush = Ui.B("Hair");
                box.BorderThickness = new Thickness(1);
                box.Padding = Ui.M(2, 2, 2, 2);
                field.GotKeyboardFocus += delegate { box.BorderBrush = Ui.B("Brand"); };
                field.LostKeyboardFocus += delegate { box.BorderBrush = Ui.B("Hair"); };
                return box;
            }

            private static Border Segment(Button left, Button right)
            {
                var pair = Ui.GridOf("*,*", "34");
                left.Height = right.Height = 34;
                Ui.Put(pair, left);
                Ui.Put(pair, right, 1);
                var border = Ui.Block("Soft", 12, pair);
                border.Padding = new Thickness(4);
                return border;
            }

            private static void Highlight(Button b, bool active, bool preset = false)
            {
                b.Foreground = Ui.B(active ? "Brand" : "Hint");
                b.Background = Ui.B(preset ? (active ? "Tint" : "Page") : (active ? "Panel" : "Soft"));
                b.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
            }

            private static Grid DateRow(TextBox value, TextBlock label, TextBlock hint)
            {
                var row = Ui.GridOf("*,10,38,60,38", "21,8,42");
                row.Margin = Ui.M(0, 17);
                Ui.Put(row, label);
                hint.HorizontalAlignment = HorizontalAlignment.Right;
                Ui.Put(row, hint);
                Grid.SetColumnSpan(hint, 5);
                Ui.Put(row, InputBorder(value, value), 0, 2);
                Action<int> step = delegate(int days) {
                    DateTime date;
                    if (!Read(value, out date)) return;
                    date = date.AddDays(days);
                    if (date >= First && date <= Last) value.Text = Format(date);
                };
                var prev = Ui.IconBtn("left", () => step(-1), "前一天", 36);
                var next = Ui.IconBtn("right", () => step(1), "后一天", 36);
                Ui.Put(row, prev, 2, 2);
                Ui.Put(row, Ui.Btn("今天", () => value.Text = Format(DateTime.Today), "Secondary"), 3, 2);
                Ui.Put(row, next, 4, 2);
                value.LostKeyboardFocus += delegate {
                    DateTime date;
                    if (Read(value, out date)) value.Text = Format(date);
                };
                value.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                    if (e.Key != Key.Up && e.Key != Key.Down) return;
                    step(e.Key == Key.Up ? 1 : -1);
                    e.Handled = true;
                };
                return row;
            }

            private void SetMode(bool measure)
            {
                measuring = measure;
                Highlight(shift, !measure);
                Highlight(interval, measure);
                offsets.Visibility = measure ? Visibility.Collapsed : Visibility.Visible;
                ending.Visibility = measure ? Visibility.Visible : Visibility.Collapsed;
                startLabel.Text = measure ? "起始日" : "基准日";
                AutomationProperties.SetName(start, startLabel.Text);
                create.Content = measure ? "用结束日新建" : "用此日期新建";
                Refresh();
            }

            private static bool Preview(TextBox input, TextBlock hint, out DateTime date)
            {
                bool valid = Read(input, out date);
                hint.Foreground = Ui.B(valid ? "Hint" : "Danger");
                hint.Text = valid ? LunarInfo(date) : "请输入有效日期，如 2026-01-31";
                return valid;
            }

            private void Invalid(string message)
            {
                create.IsEnabled = false;
                card.Background = Ui.B("Soft");
                caption.Foreground = Ui.B("Danger");
                caption.Text = "请检查输入";
                result.FontSize = 17;
                result.Text = message;
                summary.Text = "支持 1901-02-19 至 2099-12-31";
            }

            private void Refresh()
            {
                DateTime a, b;
                bool validStart = Preview(start, startInfo, out a);
                bool validEnd = Preview(end, endInfo, out b);
                int n;
                bool validCount = Int32.TryParse(count.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n);
                Highlight(forward, !subtract);
                Highlight(backward, subtract);
                for (int i = 0; i < shortcuts.Length; i++) Highlight(shortcuts[i], validCount && n == Presets[i], true);
                if (!validStart || (measuring && !validEnd)) { Invalid("日期格式有误或超出范围"); return; }

                if (measuring)
                {
                    selected = b;
                    bool inclusive = includeBoth.IsChecked == true;
                    int days = Math.Abs((b - a).Days) + (inclusive ? 1 : 0);
                    caption.Text = inclusive ? "包含首尾两天" : "相隔天数";
                    result.Text = days + " 天";
                    string direction = b < a ? "结束日早于起始日" : b == a ? "起止为同一天" : "结束日晚于起始日";
                    string weeks = days / 7 + " 周" + (days % 7 == 0 ? "" : " " + days % 7 + " 天");
                    summary.Text = days >= 7 ? weeks + "  ·  " + direction : direction;
                }
                else
                {
                    bool inclusive = includeStart.IsChecked == true;
                    if (!validCount || (inclusive && n == 0))
                    {
                        Invalid(inclusive ? "计入基准日时，天数至少为 1" : "请输入 0 或正整数天数");
                        return;
                    }
                    int distance = n - (inclusive ? 1 : 0);
                    if (distance > (subtract ? (a - First).Days : (Last - a).Days))
                    {
                        Invalid("推算结果超出日期范围");
                        return;
                    }
                    selected = a.AddDays(subtract ? -distance : distance);
                    caption.Text = distance == 0 ? "与基准日相同" : "基准日 " + distance + (subtract ? " 天前" : " 天后");
                    result.Text = selected.ToString("yyyy 年 M 月 d 日", CultureInfo.InvariantCulture);
                    summary.Text = LunarInfo(selected);
                }
                result.FontSize = 28;
                card.Background = Ui.B("Tint");
                caption.Foreground = Ui.B("Brand");
                create.IsEnabled = true;
                create.ToolTip = "新建日子  ·  " + Format(selected);
            }
        }
    }
}
