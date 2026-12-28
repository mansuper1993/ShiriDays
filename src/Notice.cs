using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace Shiri
{
    internal enum NoticeKind { Info, Success, Warning, Error, Delete, Import, Restore, Reminder, Replace }

    // A real modal Window keeps keyboard navigation and ownership working even before the main window opens.
    internal sealed class Notice : Window
    {
        private readonly StackPanel message = new StackPanel();
        private readonly Button acceptButton, cancelButton, closeButton, initial;
        private readonly ScrollViewer scroll;
        private readonly bool canCancel;
        private string copyText;

        // A timer or a save handler may report an error while Settings or the editor owns the keyboard.
        internal static Window ActiveOwner(Window owner)
        {
            if (owner == null || !owner.IsVisible || owner.WindowState == WindowState.Minimized) return null;
            while (true)
            {
                var child = owner.OwnedWindows.OfType<Window>()
                    .Where(w => w.IsVisible && w.WindowState != WindowState.Minimized)
                    .OrderByDescending(w => w.IsActive).FirstOrDefault();
                if (child == null) return owner;
                owner = child;
            }
        }

        internal static Notice Create(Window owner, NoticeKind kind, string title, string body,
                                      string accept, string cancel = null, string detail = null)
        {
            return new Notice(ActiveOwner(owner), kind, title, body, accept, cancel, detail);
        }

        private Notice(Window owner, NoticeKind kind, string title, string body, string accept, string cancel, string detail)
        {
            Ui.WindowStyleFor(this);
            Title = title + " · 拾日";
            if (owner != null) Owner = owner;
            WindowStartupLocation = owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
            WindowStyle = WindowStyle.None;
            ShowInTaskbar = owner == null;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            var area = SystemParameters.WorkArea;
            Width = Math.Min(456, area.Width - 8);
            MaxHeight = Math.Max(190, area.Height - 8);
            canCancel = !String.IsNullOrEmpty(cancel);
            bool danger = kind == NoticeKind.Delete || kind == NoticeKind.Replace;
            bool safeDefault = canCancel && (danger || kind == NoticeKind.Restore);
            string symbol, tint = "Tint", color = "Brand";
            switch (kind)
            {
                case NoticeKind.Success: symbol = "ok"; break;
                case NoticeKind.Delete: symbol = "bin"; color = "Danger"; tint = "DangerTint"; break;
                case NoticeKind.Replace:
                case NoticeKind.Warning: symbol = "warn"; color = "Amber"; tint = "AmberTint"; break;
                case NoticeKind.Error: symbol = "failed"; color = "Danger"; tint = "DangerTint"; break;
                case NoticeKind.Import: symbol = "import"; break;
                case NoticeKind.Restore: symbol = "past"; color = "Amber"; tint = "AmberTint"; break;
                case NoticeKind.Reminder: symbol = "bell"; break;
                default: symbol = "info"; break;
            }
            string full = String.IsNullOrWhiteSpace(detail) ? body : body + "\n" + detail;
            copyText = title + "\n" + full;
            AutomationProperties.SetName(this, title);
            AutomationProperties.SetHelpText(this, full);
            var grid = Ui.GridOf("*", "a,*,a");
            var paper = Ui.Block("Panel", 18, grid);
            paper.Name = "NoticeCard";
            paper.Padding = new Thickness(24, 21, 24, 22);
            paper.BorderThickness = new Thickness(1);
            paper.BorderBrush = Ui.B(Ui.Dark ? "#405055" : "Hair");
            paper.Effect = new DropShadowEffect { Color = Color.FromRgb(4, 22, 25), BlurRadius = 18,
                                                 Direction = 270, ShadowDepth = 3, Opacity = Ui.Dark ? .55 : .22 };
            var outer = new Border { Padding = new Thickness(14, 12, 14, 16), Child = paper };
            Content = outer;

            var header = Ui.GridOf("a,*,a", "a");
            header.Background = Brushes.Transparent;
            header.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) {
                if (!e.Handled && e.LeftButton == MouseButtonState.Pressed) { e.Handled = true; DragMove(); }
            };
            var icon = Ui.Block(tint, 12, Ui.Icon(symbol, 23, color));
            icon.Width = icon.Height = 40;
            Ui.Put(header, icon);
            var heading = Paragraph(title, 19, "Ink", 26, true);
            heading.Margin = new Thickness(12, 0, 6, 0);
            Ui.Put(header, heading, 1);
            closeButton = Ui.IconBtn("x", Close, "关闭", 30);
            closeButton.Name = "CloseAction";
            closeButton.Margin = new Thickness(0, 0, -6, 0);
            closeButton.TabIndex = 2;
            Ui.Put(header, closeButton, 2);
            Ui.Put(grid, header);

            if (!String.IsNullOrWhiteSpace(body)) message.Children.Add(Paragraph(body, 14, "Subtext", 23));
            if (!String.IsNullOrWhiteSpace(detail))
            {
                var note = Ui.Block("Page", 10, Paragraph(detail, 13, "Subtext", 21));
                note.Margin = new Thickness(0, 11, 0, 0);
                note.Padding = new Thickness(13, 10, 13, 10);
                note.ToolTip = "按 Ctrl+C 复制提示内容";
                message.Children.Add(note);
            }
            scroll = Ui.Scroller(message);
            scroll.MaxHeight = Math.Max(46, Math.Min(420, MaxHeight - 202));
            scroll.Margin = new Thickness(0, 15, 0, 0);
            scroll.ScrollChanged += delegate {
                message.Margin = new Thickness(0, 0, scroll.ComputedVerticalScrollBarVisibility == Visibility.Visible ? 9 : 0, 0);
            };
            Ui.Put(grid, scroll, 0, 1);
            var actions = Ui.Row();
            actions.Margin = new Thickness(0, 23, 0, 0);
            actions.HorizontalAlignment = HorizontalAlignment.Right;
            if (canCancel)
            {
                cancelButton = Ui.Btn(cancel, Close, "Secondary");
                cancelButton.Name = "CancelAction";
                cancelButton.MinWidth = 84;
                cancelButton.Padding = new Thickness(17, 0, 17, 0);
                cancelButton.Margin = new Thickness(0, 0, 10, 0);
                cancelButton.IsCancel = true;
                cancelButton.TabIndex = 0;
                actions.Children.Add(cancelButton);
            }
            acceptButton = Ui.Btn(accept, Accept, "Primary");
            acceptButton.Name = "AcceptAction";
            acceptButton.MinWidth = 94;
            acceptButton.Padding = new Thickness(19, 0, 19, 0);
            acceptButton.TabIndex = 1;
            if (danger)
            {
                acceptButton.Background = Ui.B("Danger");
                acceptButton.Foreground = Ui.B("DangerOn");
            }
            actions.Children.Add(acceptButton);
            Ui.Put(grid, actions, 0, 2);
            initial = safeDefault ? cancelButton : acceptButton;
            initial.IsDefault = true;
            KeyboardNavigation.SetTabNavigation(outer, KeyboardNavigationMode.Cycle);
            FocusManager.SetFocusedElement(this, initial);
            Loaded += delegate { initial.Focus(); };
            PreviewKeyDown += OnKey;
        }

        private void Accept() { DialogResult = true; }

        private void OnKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { e.Handled = true; Close(); return; }
            if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                try { Clipboard.SetText(copyText); } catch (System.Runtime.InteropServices.ExternalException) { }
                return;
            }
            if (Keyboard.Modifiers != ModifierKeys.None) return;
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                if (e.IsRepeat) return;
                var target = Keyboard.FocusedElement as Button;
                if (target == null || Window.GetWindow(target) != this) target = initial;
                if (target == acceptButton) Accept(); else Close();
            }
            else if (e.Key == Key.PageDown) { scroll.PageDown(); e.Handled = true; }
            else if (e.Key == Key.PageUp) { scroll.PageUp(); e.Handled = true; }
            else if (e.Key == Key.End) { scroll.ScrollToEnd(); e.Handled = true; }
            else if (e.Key == Key.Home) { scroll.ScrollToTop(); e.Handled = true; }
        }

        static TextBlock Paragraph(string text, double size, string tone, double height, bool bold = false)
        {
            var block = Ui.T(text, size, tone, bold);
            block.TextWrapping = TextWrapping.Wrap;
            block.TextTrimming = TextTrimming.None;
            block.LineHeight = height;
            return block;
        }

        // Dim only the owning surface.
        sealed class Shade : Adorner
        {
            internal Shade(UIElement adorned) : base(adorned) { IsHitTestVisible = false; }
            protected override void OnRender(DrawingContext dc)
            {
                var size = AdornedElement.RenderSize;
                dc.DrawRoundedRectangle(Ui.B(Ui.Dark ? "#6305080A" : "#30202F33"), null, new Rect(size), 10, 10);
            }
        }

        internal bool Present()
        {
            var content = Owner == null ? null : Owner.Content as UIElement;
            var layer = content == null ? null : AdornerLayer.GetAdornerLayer(content);
            var shade = layer == null ? null : new Shade(content);
            if (layer != null) layer.Add(shade);
            try { return ShowDialog() == true; }
            finally { if (layer != null) layer.Remove(shade); }
        }

        internal static Notice Deletion(Window owner, DayItem item)
        {
            string body = item.Frequency > 0 ? "将删除整条重复记录。此操作无法撤销。" :
                          item.Alert >= 0 ? "相关提醒也会被删除。此操作无法撤销。" : "删除后无法撤销。";
            var view = Create(owner, NoticeKind.Delete, "删除这个日子？", body, "删除日子", "取消");
            view.copyText = view.Title + "\n" + item.Title + "   " + Ui.Stamp(item,item.Date) + "\n" + body;
            var row = Ui.GridOf("a,*", "a");
            var image = Ui.Block("Soft", 9);
            image.Width = 66; image.Height = 46;
            bool photo = Looks.Name(item) == "photo";
            var art = new ImageBrush(Looks.Frame(item, 66.0 / 46, true)) { Stretch = Stretch.UniformToFill };
            if (!photo) art.Viewbox = new Rect(.552, 0, .359, 1);
            image.Background = art;
            Ui.Put(row, image);
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(13, 0, 0, 0) };
            stack.Children.Add(Paragraph(item.Title, 15, "Ink", 22, true));
            var meta = Paragraph((item.IsLunar ? "农历"+Dates.LunarFull(item.Date) : item.Date.ToString("yyyy.MM.dd")) + "    ·    " + item.Category +
                                 (item.Frequency == 0 ? "" : "    ·    " + Dates.RepeatName(item.Frequency)), 12, "Hint", 18);
            meta.Margin = new Thickness(0, 3, 0, 0);
            stack.Children.Add(meta);
            Ui.Put(row, stack, 1);
            var box = Ui.Block("Page", 11, row);
            box.Padding = new Thickness(11, 10, 11, 10);
            box.Margin = new Thickness(0, 0, 0, 13);
            view.message.Children.Insert(0, box);
            AutomationProperties.SetHelpText(view, item.Title + "，" + AutomationProperties.GetHelpText(view));
            return view;
        }

        internal static bool AllowReplace(Window owner, string path)
        {
            return !File.Exists(path) || Create(owner, NoticeKind.Replace, "替换已有文件？",
                "此位置已有同名文件。替换后，原文件的内容将被覆盖。", "替换文件", "取消", path).Present();
        }

        internal static void Warn(Window owner, string title, string text, string detail = null)
        {
            Create(owner, NoticeKind.Warning, title, text, "知道了", null, detail).Present();
        }
        internal static void Fail(Window owner, string title, string text, string detail = null)
        {
            Create(owner, NoticeKind.Error, title, text, "知道了", null, detail).Present();
        }
        internal static void Info(Window owner, string title, string text)
        {
            Create(owner, NoticeKind.Info, title, text, "知道了").Present();
        }
        internal static void Saved(Window owner, string title, string text, string detail = null)
        {
            Create(owner, NoticeKind.Success, title, text, "完成", null, detail).Present();
        }
    }
}
