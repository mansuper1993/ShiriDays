using System;
using System.Globalization;
using System.Windows;
using System.Linq;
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
            return Dates.CalendarLabel(date);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    // The date is always a single editable civil date with its lunar equivalent.
    // Only the schedule determines how subsequent occurrences are calculated.
    internal sealed class DayDateField
    {
        static readonly int[] Alerts = { -1, 0, 1, 3, 7 };
        internal readonly FrameworkElement View;
        internal readonly TextBox Input;
        readonly ComboBox calendar, frequency, alert;
        readonly TextBlock weekday, preview, status, hint;
        readonly StackPanel lunarDate;
        readonly DayItem schedule;
        bool resetting;
        internal event Action Changed;

        internal DayDateField(DayItem original)
        {
            schedule = original.Copy();
            View = (FrameworkElement)((DataTemplate)Application.Current.FindResource("DayDateField")).LoadContent();
            Input = (TextBox)View.FindName("DateBox");
            weekday = (TextBlock)View.FindName("Weekday");
            lunarDate = (StackPanel)View.FindName("LunarDate");
            var columns = (UniformGrid)View.FindName("DateColumns");
            var divider = (Border)View.FindName("DateDivider");
            columns.SizeChanged += delegate {
                bool stacked = columns.ActualWidth < 340;
                columns.Columns = stacked ? 1 : 2;
                divider.Visibility = stacked ? Visibility.Collapsed : Visibility.Visible;
            };
            preview = (TextBlock)View.FindName("DatePreview");
            status = (TextBlock)View.FindName("DateStatus");
            hint = (TextBlock)View.FindName("RepeatHint");
            calendar = (ComboBox)View.FindName("CalendarBox");
            frequency = (ComboBox)View.FindName("RepeatBox");
            alert = (ComboBox)View.FindName("AlertBox");
            calendar.ItemsSource = new[] { "阳历", "农历" };
            frequency.ItemsSource = Enumerable.Range(0, 4).Select(Dates.RepeatName).ToArray();
            alert.ItemsSource = Alerts.Select(Ui.Reminder).ToArray();
            new LunarPicker(Input, (Button)View.FindName("OpenCalendar"),
                (Popup)View.FindName("Picker"), (Calendar)View.FindName("Days"));
            Input.LostKeyboardFocus += delegate {
                DateTime date;
                if (Read(out date)) Input.Text = LunarPicker.Format(date);
            };
            Input.TextChanged += delegate { Update(); };
            calendar.SelectionChanged += delegate { Update(); };
            frequency.SelectionChanged += delegate { Update(); };
            alert.SelectionChanged += delegate { Update(); };
            Reset(original);
        }

        internal void Reset(DayItem original)
        {
            resetting = true;
            Input.Text = LunarPicker.Format(original.Date);
            calendar.SelectedIndex = original.IsLunar ? 1 : 0;
            frequency.SelectedIndex = original.Frequency;
            alert.SelectedIndex = Math.Max(0, Array.IndexOf(Alerts, original.Alert));
            resetting = false;
            Update();
        }

        bool Read(out DateTime date)
        {
            return LunarPicker.TryParse(Input.Text, out date) && date >= LunarPicker.First && date <= LunarPicker.Last;
        }

        internal bool ApplyTo(DayItem draft)
        {
            DateTime date;
            if (!Read(out date)) return false;
            int notice = Alerts[alert.SelectedIndex];
            bool lunar = calendar.SelectedIndex == 1;
            int repeat = frequency.SelectedIndex;
            if (notice != draft.Alert || draft.Date.Date != date || draft.Frequency != repeat ||
                (draft.IsLunar != lunar && (repeat == 1 || repeat == 2))) draft.LastAlert = "";
            draft.Date = date;
            draft.SetSchedule(lunar, repeat);
            draft.Alert = notice;
            return true;
        }

        void Update()
        {
            if (resetting) return;
            DateTime date;
            bool valid = Read(out date);
            weekday.Text = valid ? "周" + "日一二三四五六"[(int)date.DayOfWeek] : "";
            lunarDate.Visibility = valid ? Visibility.Visible : Visibility.Collapsed;
            status.Text = valid ? "" :
                date == DateTime.MinValue ? "请填写有效日期，如 2026-10-01" : "日期范围 1901-02-19 至 2099-12-31";
            preview.Text = valid ? Dates.LunarFull(date) : "";
            UpdateHint();
            if (Changed != null) Changed();
        }

        void UpdateHint()
        {
            hint.ToolTip = null;
            hint.Text = "";
            if (!ApplyTo(schedule) || schedule.Frequency == 0) return;
            DateTime next = Dates.Occurs(schedule, DateTime.Today);
            if (next == schedule.Date) return;
            hint.Text = "下次 " + (schedule.IsLunar ? "农历" + Dates.Lunar(next) : LunarPicker.Format(next));
            hint.ToolTip = Ui.Stamp(next) + "  ·  农历" + Dates.LunarFull(next);
        }
    }

    internal sealed class LunarPicker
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

        private readonly TextBox input;
        private readonly Popup popup;
        private readonly Calendar days;
        private readonly DateTime end;
        private readonly Button today, tomorrow;

        internal static Grid Field(TextBox input, DateTime? latest = null)
        {
            var area = Ui.GridOf("*,34", "*");
            var open = Ui.IconBtn("calendar", delegate { }, "选择日期（F4）", 32, "Brand");
            open.Name = input.Name + "Calendar";
            var days = new Calendar { Style = (Style)Application.Current.FindResource("LunarCalendar") };
            var popup = new Popup {
                Name = input.Name + "Picker", PlacementTarget = area, StaysOpen = false,
                AllowsTransparency = true, Placement = PlacementMode.Bottom, VerticalOffset = 4
            };
            Ui.Put(area, input);
            Ui.Put(area, open, 1);
            Ui.Put(area, popup);
            new LunarPicker(input, open, popup, days, latest);
            return area;
        }

        internal LunarPicker(TextBox input, Button open, Popup popup, Calendar days, DateTime? latest = null)
        {
            this.input = input;
            this.popup = popup;
            this.days = days;
            end = latest.HasValue && latest.Value < Last ? latest.Value : Last;
            days.DisplayDateStart = First;
            days.DisplayDateEnd = end;

            var panel = Ui.GridOf("*", "a,15,34");
            popup.Child = null;
            Ui.Put(panel, days);
            Ui.Put(panel, new Border { Height = 1, Background = Ui.B("Hair") }, 0, 1);
            var footer = Ui.GridOf("*,8,*", "*");
            today = Shortcut("Today", "今天", () => Close(DateTime.Today));
            tomorrow = Shortcut("Tomorrow", "明天", () => Close(DateTime.Today.AddDays(1)));
            Ui.Put(footer, today);
            Ui.Put(footer, tomorrow, 2);
            if (latest.HasValue)
            {
                tomorrow.Visibility = Visibility.Collapsed;
                Grid.SetColumnSpan(today, 3);
            }
            Ui.Put(panel, footer, 0, 2);
            var frame = Ui.Block("Panel", 14, panel);
            frame.Padding = new Thickness(10);
            frame.BorderThickness = new Thickness(1);
            frame.BorderBrush = Ui.B("Hair");
            popup.Child = frame;

            open.Click += delegate { Show(); };
            input.Unloaded += delegate { popup.IsOpen = false; };
            input.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Key == Key.F4 ||
                    (e.Key == Key.System && e.SystemKey == Key.Down))
                {
                    e.Handled = true;
                    Show();
                }
            };
            panel.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Key == Key.Escape) { e.Handled = true; Close(null); }
            };
            days.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Key == Key.Enter && days.DisplayMode == CalendarMode.Month)
                {
                    e.Handled = true;
                    Close(days.SelectedDate);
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
                input.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { if (popup.IsOpen) Close(picked); }));
            };
        }

        private static Button Shortcut(string name, string label, Action click)
        {
            var key = Ui.Btn(label, click, "Secondary");
            key.Name = name;
            key.Height = 34;
            key.Padding = new Thickness(0);
            key.Foreground = Ui.B("Brand");
            return key;
        }

        internal void Show()
        {
            DateTime date;
            if (!TryParse(input.Text, out date)) date = DateTime.Today;
            date = date < First ? First : date > end ? end : date;
            today.IsEnabled = DateTime.Today >= First && DateTime.Today <= end;
            tomorrow.IsEnabled = DateTime.Today.AddDays(1) <= end;
            days.DisplayMode = CalendarMode.Month;
            days.DisplayDate = date;
            days.SelectedDate = date;
            popup.IsOpen = true;
            input.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { if (popup.IsOpen) days.Focus(); }));
        }

        private void Close(DateTime? date)
        {
            if (date.HasValue && date.Value >= First && date.Value <= end) input.Text = Format(date.Value);
            popup.IsOpen = false;
            input.Focus();
            input.SelectAll();
        }
    }
}
