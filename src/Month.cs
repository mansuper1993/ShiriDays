using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Shiri
{
    public partial class MainWindow
    {
        internal DateTime monthPick = DateTime.Today;

        internal FrameworkElement MonthPanel(List<DayItem> source)
        {
            return new MonthView(this, source).View;
        }

        // Always advance from the original item, preserving month ends and lunar dates.
        internal static Dictionary<DateTime, List<DayItem>> MonthOccurrences(
            IEnumerable<DayItem> items, DateTime first, DateTime last)
        {
            var index = new Dictionary<DateTime, List<DayItem>>();
            foreach (var item in items.OrderByDescending(x => x.Pinned))
            {
                if (item.Date.Date > last) continue;
                DateTime cursor = first;
                while (cursor <= last)
                {
                    DateTime hit = Dates.Occurs(item, cursor);
                    if (hit < cursor || hit > last) break;
                    List<DayItem> bucket;
                    if (!index.TryGetValue(hit, out bucket))
                        index[hit] = bucket = new List<DayItem>();
                    bucket.Add(item);
                    if (item.Frequency == 0 || hit == last) break;
                    cursor = hit.AddDays(1);
                }
            }
            return index;
        }

        private sealed class MonthView
        {
            static readonly DateTime First = LunarPicker.First;
            static readonly DateTime Last = LunarPicker.Last;
            readonly MainWindow owner;
            readonly List<DayItem> source;
            readonly UniformGrid dates = new UniformGrid { Columns = 7 };
            readonly TextBlock caption = Ui.T("", 19, "Ink", true);
            readonly TextBlock summary = Ui.T("", 12, "Hint");
            readonly TextBlock dayLabel = Ui.T("", 15, "Ink", true);
            readonly TextBlock description = Ui.T("", 12, "Hint");
            readonly Button prev, next;
            readonly ScrollViewer records;
            readonly StackPanel contents = new StackPanel();
            readonly Dictionary<DateTime, Button> buttons = new Dictionary<DateTime, Button>();
            Dictionary<DateTime, List<DayItem>> entries;
            DateTime first;
            bool compact;
            internal readonly FrameworkElement View;

            static Border Card(UIElement child)
            {
                var box = Ui.Block("Panel", 15, child);
                box.BorderBrush = Ui.B("Hair");
                box.BorderThickness = new Thickness(1);
                return box;
            }

            internal MonthView(MainWindow window, List<DayItem> items)
            {
                owner = window;
                source = items;
                var layout = Ui.GridOf("*", "*,10,*");
                layout.RowDefinitions[2].Height = new GridLength(.34, GridUnitType.Star);
                layout.RowDefinitions[2].MinHeight = 96;
                layout.RowDefinitions[2].MaxHeight = 185;
                var grid = Ui.GridOf("*", "46,27,*");
                grid.Margin = new Thickness(12, 3, 12, 5);
                var top = Ui.GridOf("*,a", "*");
                caption.Margin = Ui.M(6);
                summary.Margin = Ui.M(13, 4);
                Ui.Put(top, Ui.Row(caption, summary));
                prev = Ui.IconBtn("left", () => Choose(owner.monthPick.AddMonths(-1)), "上个月");
                next = Ui.IconBtn("right", () => Choose(owner.monthPick.AddMonths(1)), "下个月");
                var now = Ui.Btn(Ui.T("今天", 13, "Brand", true), () => Choose(DateTime.Today), "Secondary", "回到今天");
                now.Height = 30;
                now.Margin = Ui.M(4, 0, 4);
                Ui.Put(top, Ui.Row(prev, now, next), 1);
                Ui.Put(grid, top);
                var weekdays = new UniformGrid { Columns = 7 };
                for (int i = 0; i < 7; i++)
                {
                    var text = Ui.T("一二三四五六日"[i].ToString(), 14, "Ink", true);
                    text.TextAlignment = TextAlignment.Center;
                    weekdays.Children.Add(text);
                }
                Ui.Put(grid, weekdays, 0, 1);
                dates.SizeChanged += delegate
                {
                    bool nextCompact = UseCompactRows();
                    if (compact == nextCompact) return;
                    compact = nextCompact;
                    foreach (var date in buttons.Keys) UpdateButton(date);
                };
                Ui.Put(grid, dates, 0, 2);
                Ui.Put(layout, Card(grid));

                var bottom = Ui.GridOf("*", "42,*");
                bottom.Margin = new Thickness(10, 3, 10, 6);
                var heading = Ui.GridOf("a,*,a", "*");
                dayLabel.Margin = Ui.M(8);
                description.Margin = Ui.M(11, 2, 5);
                Ui.Put(heading, dayLabel);
                Ui.Put(heading, description, 1);
                var add = Ui.Btn(Ui.Row(Ui.Icon("plus", 15, "Brand"), Ui.T(" 在当天新建", 13, "Brand", true)),
                    () => owner.NewOn(owner.monthPick), "Plain", "在当天新建");
                add.Height = 32;
                add.Padding = new Thickness(9, 0, 9, 0);
                Ui.Put(heading, add, 2);
                Ui.Put(bottom, heading);
                records = Ui.Scroller(contents);
                Ui.Put(bottom, records, 0, 1);
                Ui.Put(layout, Card(bottom), 0, 2);
                var viewport = Ui.Scroller(layout);
                layout.Height = 422;
                viewport.SizeChanged += delegate { layout.Height = Math.Max(422, viewport.ActualHeight); };
                View = viewport;
                Choose(owner.monthPick);
            }

            // Always stack both dates. On short rows mark events beside the
            // circle and leave their full titles in the agenda below.
            bool UseCompactRows()
            {
                return dates.ActualHeight < dates.Rows * 66;
            }

            void Choose(DateTime date)
            {
                DateTime previous = owner.monthPick;
                owner.monthPick = date = date < First ? First : date > Last ? Last : date.Date;
                var month = new DateTime(date.Year, date.Month, 1);
                if (month != first)
                {
                    first = month;
                    Populate();
                }
                else if (previous != date)
                {
                    UpdateButton(previous);
                    UpdateButton(date);
                }
                ShowItems(date);
            }

            void Populate()
            {
                var last = first.AddMonths(1).AddDays(-1);
                int offset = ((int)first.DayOfWeek + 6) % 7;
                int rows = (offset + last.Day + 6) / 7;
                var start = first.AddDays(-offset);
                var stop = start.AddDays(rows * 7 - 1);
                entries = MonthOccurrences(source, start < First ? First : start, stop > Last ? Last : stop);
                caption.Text = first.Year + " 年 " + first.Month + " 月";
                int count = entries.Where(x => x.Key >= first && x.Key <= last).Sum(x => x.Value.Count);
                summary.Text = "本月 " + count + " 项";
                prev.IsEnabled = first > First;
                next.IsEnabled = last < Last;
                dates.Rows = rows;
                compact = UseCompactRows();
                dates.Children.Clear();
                buttons.Clear();
                for (var d = start; d <= stop; d = d.AddDays(1))
                {
                    var date = d;
                    var button = Ui.Btn(null, () => Choose(date));
                    button.Height = Double.NaN;
                    button.Padding = new Thickness(2, 0, 2, 0);
                    button.Margin = new Thickness(2, 1, 2, 1);
                    button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                    button.IsEnabled = date >= First && date <= Last;
                    button.KeyDown += delegate(object sender, KeyEventArgs e)
                    {
                        int offsetDays = e.Key == Key.Left ? -1 : e.Key == Key.Right ? 1 :
                                         e.Key == Key.Up ? -7 : e.Key == Key.Down ? 7 : 0;
                        if (offsetDays == 0) return;
                        e.Handled = true;
                        Choose(date.AddDays(offsetDays));
                        buttons[owner.monthPick].Focus();
                    };
                    dates.Children.Add(button);
                    buttons[date] = button;
                    UpdateButton(date);
                }
            }

            void UpdateButton(DateTime date)
            {
                var button = buttons[date];
                bool selected = date == owner.monthPick;
                bool current = date == DateTime.Today;
                bool outside = date.Month != first.Month;
                button.IsTabStop = selected;
                button.Background = System.Windows.Media.Brushes.Transparent;
                var panel = Ui.GridOf("*", compact ? "*" : "46,17");
                panel.VerticalAlignment = VerticalAlignment.Center;
                var both = Ui.GridOf("*", compact ? "17,15" : "21,19");
                both.VerticalAlignment = VerticalAlignment.Center;
                double size = compact ? 36 : 46;
                if (selected || current)
                {
                    var circle = Ui.Block(selected ? "Brand" : "Panel", size / 2);
                    circle.Width = circle.Height = size;
                    circle.BorderBrush = Ui.B("Brand");
                    circle.BorderThickness = new Thickness(1);
                    Ui.Put(panel, circle);
                }
                if (outside) both.Opacity = .45;
                var digit = Ui.T(date.Day.ToString(), compact ? 14 : 16,
                    selected ? "BrandOn" : current ? "Brand" : "Ink");
                digit.TextAlignment = TextAlignment.Center;
                Ui.Put(both, digit);
                Ui.Put(panel, both);
                List<DayItem> items;
                var tip = Ui.Stamp(date) + (current ? "  今天" : "");
                if (button.IsEnabled)
                {
                    var lunar = Dates.CalendarLabel(date);
                    var label = Ui.T(lunar, compact ? (lunar.Length>2 && (current || selected) ? 10 : 11) : 13,
                        selected ? "BrandOn" : "Subtext");
                    label.TextAlignment = TextAlignment.Center;
                    Ui.Put(both, label, 0, 1);
                    tip += "  ·  农历" + Dates.Lunar(date);
                    if (lunar != Dates.LunarShort(date)) tip += "  ·  " + lunar;
                }
                if (entries.TryGetValue(date, out items))
                {
                    var firstItem = items[0];
                    var brief = Ui.GridOf("a,*,a", "*");
                    brief.MaxWidth = 134;
                    brief.HorizontalAlignment = compact ? HorizontalAlignment.Right : HorizontalAlignment.Center;
                    brief.Margin = new Thickness(2, 0, 2, 0);
                    var dot = Ui.Block(Ui.Tone(firstItem.Category), 3);
                    dot.Width = dot.Height = 6;
                    dot.Margin = Ui.M(0, 0, compact ? 0 : 4);
                    if (!compact || items.Count==1) Ui.Put(brief, dot);
                    if (!compact) Ui.Put(brief, Ui.T(firstItem.Title, 11, outside ? "Hint" : "Ink"), 1);
                    if (items.Count > 1)
                    {
                        string badge = compact && items.Count > 10 ? "…" : "+" + (items.Count - 1);
                        var more = Ui.T(badge, 11, "Brand", true);
                        more.Margin = Ui.M(compact ? 0 : 2);
                        Ui.Put(brief, more, 2);
                    }
                    Ui.Put(panel, brief, 0, compact ? 0 : 1);
                    tip += Environment.NewLine + String.Join(Environment.NewLine, items.Take(4).Select(x =>
                        x.Title.Length > 26 ? x.Title.Substring(0, 26) + "…" : x.Title));
                    if (items.Count > 4) tip += Environment.NewLine + "共 " + items.Count + " 项";
                }
                button.Content = panel;
                button.ToolTip = tip;
                AutomationProperties.SetName(button, tip);
            }

            void ShowItems(DateTime date)
            {
                dayLabel.Text = date.Month + " 月 " + date.Day + " 日  周" + "日一二三四五六"[(int)date.DayOfWeek];
                contents.Children.Clear();
                records.ScrollToTop();
                List<DayItem> items;
                entries.TryGetValue(date, out items);
                description.Text = "农历" + Dates.Lunar(date) + (date == DateTime.Today ? "  ·  今天" : "") +
                    (items == null ? "" : "  ·  " + items.Count + " 项");
                if (items == null)
                {
                    var empty = Ui.T("这一天没有记录", 13, "Hint");
                    empty.Margin = Ui.M(8, 5);
                    contents.Children.Add(empty);
                    return;
                }
                AddRows(items, 0);
            }

            void AddRows(List<DayItem> items, int start)
            {
                int end = Math.Min(start + 40, items.Count);
                for (int i = start; i < end; i++)
                {
                    DayItem item = items[i];
                    var line = Ui.GridOf("25,*,a,a,24", "*");
                    var tone = Ui.Tone(item.Category);
                    Ui.Put(line, Ui.Icon(item.Category, 17, tone));
                    var name = Ui.T(item.Title, 14, "Ink", true);
                    name.Margin = Ui.M(6, 0, 10);
                    Ui.Put(line, name, 1);
                    if (item.Frequency > 0 || item.IsLunar)
                    {
                        var cycle = Ui.T(item.IsLunar ? (item.Frequency==0 ? "农历" : Dates.RepeatName(item.Frequency)+" · 农历")
                            : Dates.RepeatName(item.Frequency), 12, "Hint");
                        cycle.Margin = Ui.M(0, 0, 16);
                        Ui.Put(line, cycle, 2);
                    }
                    Ui.Put(line, Ui.T(item.Category, 12, tone), 3);
                    Ui.Put(line, Ui.Icon("right", 14, "Hint"), 4);
                    var row = Ui.Btn(line, () => owner.Detail(item), "Plain", item.Title);
                    row.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                    row.Padding = new Thickness(4, 0, 3, 0);
                    row.Height = 39;
                    contents.Children.Add(row);
                }
                if (end < items.Count)
                {
                    Button more = null;
                    more = Ui.Btn("显示更多", delegate { contents.Children.Remove(more); AddRows(items, end); });
                    contents.Children.Add(more);
                }
            }
        }
    }
}
