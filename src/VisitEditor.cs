using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Shiri
{
    internal sealed class VisitEditor : Window
    {
        private readonly VisitPlan[] plans;
        private readonly VisitPlan existing;
        private readonly DateTime today;
        private readonly TextBox name = new TextBox { Name = "VisitName" };
        private readonly TextBox age = new TextBox { Name = "VisitAge" };
        private readonly TextBox until = new TextBox { Name = "VisitUntil" };
        private readonly TextBox times = new TextBox { Name = "VisitTimes" };
        private readonly Button[] units = new Button[4];
        private readonly TextBlock estimate = Ui.T("", 36, "Danger", true);
        private readonly TextBlock hint = Ui.T("", 13, "Subtext");
        private readonly Button save;
        private int period;
        private string lastCount;
        private VisitPlan preview;
        internal VisitPlan Result { get; private set; }

        internal VisitEditor(VisitPlan[] plans, VisitPlan existing, DateTime today)
        {
            this.plans = plans;
            this.existing = existing;
            this.today = today.Date;
            Title = (existing == null ? "添加人物" : "调整计划") + " · 相逢有期";
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Width = Math.Min(490, SystemParameters.WorkArea.Width - 12);
            MaxHeight = SystemParameters.WorkArea.Height - 16;
            SizeToContent = SizeToContent.Height;
            Ui.WindowStyleFor(this);

            var root = Ui.GridOf("*", "*,a");
            var form = new StackPanel { Margin = new Thickness(24, 21, 24, 22) };
            Ui.Put(root, Ui.Scroller(form));
            Content = root;
            Sheet.Apply(this);

            name.Text = existing == null ? "" : existing.Name;
            var person = Ui.GridOf("*,10,a", "21,8,42");
            Ui.Put(person, Ui.T("见面的人", 14, "Ink", true));
            Ui.Put(person, Field(name, "姓名或称呼", "", "输入姓名或称呼"), 0, 2);
            var presets = Ui.MenuButton("VisitPresets", "常用称呼");
            foreach (string who in VisitPlan.Names)
            {
                var entry = new MenuItem { Header = who, IsEnabled = !Taken(who) };
                entry.Click += delegate { name.Text = who; age.Focus(); };
                presets.ContextMenu.Items.Add(entry);
            }
            Ui.Put(person, presets, 2, 2);
            person.Margin = Ui.M(0,0,0,18);
            form.Children.Add(person);
            age.Text = existing == null ? "" : existing.CurrentAge(this.today).ToString();
            until.Text = existing == null ? "85" : existing.Until.ToString();
            times.Text = existing == null ? "4" : existing.Times.ToString();
            var ages = Ui.GridOf("*,16,*", "21,8,42");
            const string ageLabel = "现在的年龄";
            Ui.Put(ages, Ui.T(ageLabel, 14, "Ink", true));
            Ui.Put(ages, Ui.T("规划到几岁", 14, "Ink", true), 2);
            Ui.Put(ages, Field(age, ageLabel, "岁"), 0, 2);
            Ui.Put(ages, Field(until, "规划到几岁", "岁"), 2, 2);
            form.Children.Add(ages);
            ages.Margin = Ui.M(0,0,0,18);

            var frequency = Ui.GridOf("*,12,94", "21,8,42");
            Ui.Put(frequency, Ui.T("见面频率", 14, "Ink", true));
            Ui.Put(frequency, Ui.T("次数", 14, "Ink", true), 2);
            var tabs = Ui.GridOf("*,*,*,*", "34");
            for (int i = 0; i < units.Length; i++)
            {
                int index = i;
                var button = units[i] = Ui.Btn(VisitPlan.Units[i], () => SelectPeriod(index));
                button.Name = "VisitPeriod" + i;
                button.Height = 34;
                button.Padding = new Thickness(0);
                button.PreviewKeyDown += delegate(object sender, KeyEventArgs e)
                {
                    if (e.Key != Key.Left && e.Key != Key.Right) return;
                    int next = (index + (e.Key == Key.Left ? 3 : 1)) % units.Length;
                    SelectPeriod(next);
                    units[next].Focus();
                    e.Handled = true;
                };
                Ui.Put(tabs, button, i);
            }
            var track = Ui.Block("Soft", 12, tabs);
            track.Padding = new Thickness(4);
            Ui.Put(frequency, track, 0, 2);
            Ui.Put(frequency, Field(times, "见面次数", "次"), 2, 2);
            form.Children.Add(frequency);

            var summary = Ui.GridOf("*,106,22", "a");
            var lines = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var label = Ui.GridOf("16,7,*", "a");
            Ui.Put(label, Ui.Icon("纪念日", 16, "Danger", true));
            var prompt = Ui.T("往后的相聚，约有", 15, "Ink", true);
            prompt.TextWrapping = TextWrapping.Wrap;
            Ui.Put(label, prompt, 2);
            lines.Children.Add(label);
            hint.Name = "VisitHint";
            hint.Margin = Ui.M(0, 7, 5);
            hint.TextWrapping = TextWrapping.Wrap;
            hint.TextTrimming = TextTrimming.None;
            lines.Children.Add(hint);
            Ui.Put(summary, lines);
            estimate.Name = "VisitEstimate";
            estimate.FontFamily = new FontFamily("Segoe UI Semibold");
            estimate.TextAlignment = TextAlignment.Right;
            Ui.Put(summary, estimate, 1);
            var suffix = Ui.T("次", 16, "Danger", true);
            suffix.Margin = Ui.M(6, 12);
            Ui.Put(summary, suffix, 2);
            var card = Ui.Block("DangerTint", 14, summary);
            card.Margin = Ui.M(0, 23);
            card.Padding = new Thickness(18, 16, 18, 17);
            form.Children.Add(card);

            var actions = Ui.GridOf("*,78,10,106", "38");
            var cancel = Ui.Btn("取消", Close, "Secondary");
            cancel.Name = "VisitCancel";
            Ui.Put(actions, cancel, 1);
            save = Ui.Btn("保存计划", delegate {
                if (preview == null) return;
                Result = preview;
                DialogResult = true;
            }, "Primary");
            save.Name = "VisitSave";
            save.IsDefault = true;
            Ui.Put(actions, save, 3);
            Ui.Put(root, new Border { Child = actions, Padding = new Thickness(24, 15, 24, 16),
                BorderBrush = Ui.B("Hair"), BorderThickness = new Thickness(0, 1, 0, 0) }, 0, 1);
            foreach (var field in new[] { name, age, until, times })
                field.TextChanged += delegate { Refresh(); };
            SelectPeriod(existing == null ? 0 : existing.Period);
            Loaded += delegate { (existing == null ? name : age).Focus(); };
        }

        private bool Taken(string who)
        {
            return plans.Any(p => p != null && p != existing && String.Equals(p.Name, who, StringComparison.OrdinalIgnoreCase));
        }

        private static Border Field(TextBox field, string name, string unit, string prompt="请输入")
        {
            field.FontSize = 16;
            field.Background = Brushes.Transparent;
            field.Foreground = Ui.B("Ink");
            field.CaretBrush = Ui.B("Brand");
            field.BorderThickness = field.Padding = new Thickness(0);
            field.VerticalContentAlignment = VerticalAlignment.Center;
            field.MaxLength = unit == "" ? VisitPlan.NameLimit : 8;
            AutomationProperties.SetName(field, name);
            var line = Ui.GridOf("*,a", "*");
            var placeholder = Ui.T(prompt, 13, "Hint");
            placeholder.IsHitTestVisible = false;
            Ui.Put(line, placeholder);
            Ui.Put(line, field);
            Ui.Put(line, Ui.T(unit, 13, "Hint"), 1);
            var box = Ui.Block("Page", 10, line);
            box.BorderThickness = new Thickness(1);
            box.BorderBrush = Ui.B("Hair");
            box.Padding = Ui.M(10, 0, 12);
            Action update = () => placeholder.Visibility = field.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            field.TextChanged += delegate { update(); };
            field.GotKeyboardFocus += delegate { box.BorderBrush = Ui.B("Brand"); field.SelectAll(); };
            field.LostKeyboardFocus += delegate { box.BorderBrush = Ui.B("Hair"); };
            update();
            return box;
        }

        private void SelectPeriod(int selected)
        {
            int previous = period;
            period = selected;
            for (int i = 0; i < units.Length; i++)
            {
                bool current = i == period;
                units[i].Background = Ui.B(current ? "Panel" : "Soft");
                units[i].Foreground = Ui.B(current ? "Brand" : "Hint");
                units[i].FontWeight = current ? FontWeights.SemiBold : FontWeights.Normal;
                units[i].IsTabStop = current;
                AutomationProperties.SetName(units[i], VisitPlan.Units[i] + (current ? "，已选中" : ""));
            }
            // Daily visits use a single slot, but keep the user's previous entry when switching back.
            if (period == 3 && previous != 3) { lastCount = times.Text; times.Text = "1"; }
            if (period != 3 && previous == 3) times.Text = lastCount;
            times.IsReadOnly = period == 3;
            times.Focusable = period != 3;
            times.Foreground = Ui.B(period == 3 ? "Hint" : "Ink");
            Refresh();
        }

        private static int Number(TextBox field)
        {
            int value;
            return int.TryParse(field.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value) ? value : -1;
        }

        private void Refresh()
        {
            string who = name.Text.Trim();
            int current = Number(age), target = Number(until);
            bool keepStart = existing != null && current == existing.CurrentAge(today);
            var draft = new VisitPlan {
                Name = who, Person = existing == null ? VisitStore.NewPerson(plans, who) : existing.Person,
                Period = period, Times = Number(times), Until = target,
                Age = keepStart ? existing.Age : current, Start = keepStart ? existing.Start : today
            };
            bool blank = String.IsNullOrWhiteSpace(age.Text);
            string error = who.Length == 0 ? "请填写姓名或称呼。" :
                Taken(who) ? "已有这个称呼，请换一个。" :
                blank ? "请填写对方现在的年龄。" :
                current < 0 || current > 149 ? "当前年龄应为 0 至 149 岁的整数。" :
                target <= current || target > 150 ? "规划年龄须大于当前年龄，最多 150 岁。" : draft.Validate();
            preview = error == null ? draft : null;
            save.IsEnabled = preview != null;
            hint.Foreground = Ui.B(error == null || blank ? "Subtext" : "Danger");
            if (error != null)
            {
                estimate.Text = "—";
                hint.Text = error;
                return;
            }
            int count = draft.Remaining(today);
            estimate.Text = count.ToString(CultureInfo.InvariantCulture);
            hint.Text = "按" + draft.Cadence + "，估算到 " + draft.End.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture) + "。";
        }
    }
}
