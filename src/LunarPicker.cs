using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Calendar = System.Windows.Controls.Calendar;

namespace Shiri
{
    // Calendar reuses its day buttons when paging. Bind to each button's DateTime,
    // including the adjacent months, instead of inferring a date from its day number.
    internal sealed class LunarDayText : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is DateTime)) return null;
            DateTime date = (DateTime)value;
            if ((string)parameter == "Full")
                return Ui.Stamp(date) + (Dates.HasLunar(date) ? "  ·  农历" + Dates.Lunar(date) : "");
            string text = Dates.LunarShort(date);
            if ((string)parameter == "First") return text.EndsWith("月", StringComparison.Ordinal);
            return text;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    internal static class LunarPicker
    {
        internal static readonly DateTime First = new DateTime(1901, 2, 19);
        internal static readonly DateTime Last = new DateTime(2099, 12, 31);
        private static readonly string[] Formats = { "yyyy-M-d", "yyyy/M/d", "yyyy.M.d", "yyyyMMdd", "yyyy年M月d日" };

        internal static bool TryParse(string value, out DateTime date)
        {
            return DateTime.TryParseExact(value.Trim(), Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        }

        internal static string Format(DateTime date)
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        internal static Grid Field(TextBox input, DateTime? latest = null)
        {
            var area = Ui.GridOf("*,34", "*");
            var open = Ui.IconBtn("calendar", delegate { }, "选择日期（F4）", 32, "Brand");
            open.Name = input.Name + "Calendar";
            var days = new Calendar { Style = (Style)Application.Current.FindResource("LunarCalendar") };
            var popup = new Popup {
                Name = input.Name + "Picker", PlacementTarget = area, StaysOpen = false,
                AllowsTransparency = true, Placement = PlacementMode.Bottom, VerticalOffset = 4, Child = days
            };
            Ui.Put(area, input);
            Ui.Put(area, open, 1);
            Ui.Put(area, popup);
            Attach(input, open, popup, days, latest);
            return area;
        }

        internal static void Attach(TextBox input, Button open, Popup popup, Calendar days, DateTime? latest = null)
        {
            DateTime end = latest ?? Last;
            days.DisplayDateStart = First;
            days.DisplayDateEnd = end;
            Action show = delegate {
                DateTime date;
                if (!TryParse(input.Text, out date)) date = DateTime.Today;
                date = date < First ? First : date > end ? end : date;
                days.DisplayMode = CalendarMode.Month;
                days.DisplayDate = date;
                days.SelectedDate = date;
                popup.IsOpen = true;
                input.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { if (popup.IsOpen) days.Focus(); }));
            };
            Action<DateTime?> close = delegate(DateTime? date) {
                if (date.HasValue && date.Value >= First && date.Value <= end) input.Text = Format(date.Value);
                popup.IsOpen = false;
                input.Focus();
                input.SelectAll();
            };
            open.Click += delegate { show(); };
            input.Unloaded += delegate { popup.IsOpen = false; };
            input.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Key == Key.F4 || (e.Key == Key.System && e.SystemKey == Key.Down))
                {
                    e.Handled = true;
                    show();
                }
            };
            days.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Key == Key.Escape) { e.Handled = true; close(null); }
                else if (e.Key == Key.Enter && days.DisplayMode == CalendarMode.Month)
                {
                    e.Handled = true;
                    close(days.SelectedDate);
                }
            };
            // Month/year navigation must not commit or dismiss the popup.
            days.PreviewMouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e) {
                DependencyObject source = e.OriginalSource as DependencyObject;
                while (source is Visual && !(source is CalendarDayButton))
                    source = VisualTreeHelper.GetParent(source);
                CalendarDayButton button = source as CalendarDayButton;
                if (button == null || !button.IsEnabled || !(button.DataContext is DateTime)) return;
                DateTime picked = (DateTime)button.DataContext;
                input.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { close(picked); }));
            };
        }
    }
}
