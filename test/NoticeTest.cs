using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Shiri
{
    internal static class NoticeTest
    {
        private enum Gesture { Accept, Cancel, Close, Escape, Enter, WindowClose }
        private static int checks, dialogs;

        private static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
            checks++;
        }

        private static void Offscreen(Window window)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = window.Top = -10000;
            window.ShowInTaskbar = window.ShowActivated = window.Topmost = false;
            window.Opacity = 0;
        }

        private static IEnumerable<FrameworkElement> Visuals(DependencyObject root)
        {
            if (root is FrameworkElement) yield return (FrameworkElement)root;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); ++i)
                foreach (var child in Visuals(VisualTreeHelper.GetChild(root, i))) yield return child;
        }

        private static void Click(Button b)
        {
            Check(b != null && b.IsVisible && b.IsEnabled, "Action is not available");
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, b));
        }

        private static void KeyPress(Window notice, Key key)
        {
            // Route entirely inside the dialog. Never send operating-system input.
            var source = PresentationSource.FromVisual(notice);
            var target = FocusManager.GetFocusedElement(notice) as UIElement ?? notice;
            var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key);
            args.RoutedEvent = Keyboard.PreviewKeyDownEvent;
            target.RaiseEvent(args);
            if (args.Handled || !notice.IsVisible) return;
            args.RoutedEvent = Keyboard.KeyDownEvent;
            target.RaiseEvent(args);
            // A synthetic routed event does not go through WPF's input post-processing.
            // Invoke its registered IsDefault/IsCancel access key in this HWND's scope only.
            if (!args.Handled && notice.IsVisible)
            {
                string accelerator = key == Key.Escape ? "\u001b" : "\r";
                if (AccessKeyManager.IsKeyRegistered(source, accelerator))
                    AccessKeyManager.ProcessKey(source, accelerator, false);
            }
        }

        private static void Exercise(Window parent, NoticeKind kind, Gesture gesture, bool paired,
            HashSet<Color> palette, bool longText = false)
        {
            string id = (Ui.Dark ? "dark " : "light ") + kind + " " + gesture;
            string message = longText
                ? "长文开始\n" + String.Concat(Enumerable.Repeat("日期和备注应当可读。检查多行内容、空格和换行。\r\n", 72)) + "长文结束"
                : "请核对选中的日期。";
            string detail = longText ? "详情\n" + new string('A', 500) + "\n最后一行" : null;
            var w = Notice.Create(parent, kind, "提示测试", message, "确定", paired ? "取消" : null, detail);
            Offscreen(w);
            Exception failure = null;
            bool visited = false;
            var timeout = new DispatcherTimer(DispatcherPriority.Send, w.Dispatcher) { Interval = TimeSpan.FromSeconds(5) };
            timeout.Tick += delegate {
                timeout.Stop();
                if (failure == null) failure = new TimeoutException(id + " did not close");
                if (w.IsVisible) w.Close();
            };
            var callback = w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(delegate {
                try
                {
                    visited = true;
                    w.UpdateLayout();
                    Check(w.IsVisible && w.IsLoaded, id + " not loaded");
                    Check(w.Owner != null && (w.Owner == parent || w.Owner.Owner == parent) && w.Owner.OwnedWindows.Cast<Window>().Contains(w), id + " owner chain");
                    Check(w.ActualWidth > 0 && w.ActualHeight > 0, id + " empty layout");
                    var elements = Visuals(w).ToList();
                    var buttons = elements.OfType<Button>().Where(b => b.IsVisible).ToList();
                    var accept = buttons.SingleOrDefault(b => b.Name == "AcceptAction");
                    var cancel = buttons.SingleOrDefault(b => b.Name == "CancelAction");
                    var close = buttons.SingleOrDefault(b => b.Name == "CloseAction");
                    Check(accept != null && close != null, id + " missing accept/close action");
                    Check((cancel != null) == paired, id + " cancel button mismatch");
                    bool danger = kind == NoticeKind.Delete || kind == NoticeKind.Restore || kind == NoticeKind.Replace;
                    if (paired && danger)
                    {
                        Check(!accept.IsDefault, id + " unsafe default action");
                        Check(cancel.IsDefault || cancel.IsKeyboardFocusWithin || FocusManager.GetFocusedElement(w) == cancel,
                            id + " cancel must be the safe default");
                    }
                    foreach (var label in elements.OfType<TextBlock>().Where(t => t.IsVisible))
                    {
                        var brush = label.Foreground as SolidColorBrush;
                        if (brush != null) palette.Add(brush.Color);
                    }
                    if (longText)
                    {
                        Check(w.ActualHeight <= SystemParameters.WorkArea.Height + 2, id + " exceeds desktop height");
                        Check(w.ActualWidth <= SystemParameters.WorkArea.Width + 2, id + " exceeds desktop width");
                        foreach (var action in new[] { accept, cancel, close })
                        {
                            var position = action.TranslatePoint(new Point(), w);
                            Check(position.X >= -1 && position.Y >= -1 &&
                                position.X + action.ActualWidth <= w.ActualWidth + 1 &&
                                position.Y + action.ActualHeight <= w.ActualHeight + 1,
                                id + " action is outside window: " + action.Name);
                        }
                        Check(elements.OfType<TextBlock>().Any(b => b.Text.Contains("长文开始")) ||
                              elements.OfType<TextBox>().Any(b => b.Text.Contains("长文开始")), id + " missing long body");
                    }
                    switch (gesture)
                    {
                        case Gesture.Accept: Click(accept); break;
                        case Gesture.Cancel: Click(cancel); break;
                        case Gesture.Close: Click(close); break;
                        case Gesture.Escape: KeyPress(w, Key.Escape); break;
                        case Gesture.Enter: KeyPress(w, Key.Enter); break;
                        case Gesture.WindowClose: w.Close(); break;
                    }
                }
                catch (Exception ex)
                {
                    failure = ex;
                    if (w.IsVisible) w.Close();
                }
            }));
            bool? result;
            try
            {
                timeout.Start();
                result = w.Present();
            }
            finally
            {
                timeout.Stop();
                if (callback.Status == DispatcherOperationStatus.Pending) callback.Abort();
                if (w.IsVisible) w.Close();
            }
            if (failure != null) throw new InvalidOperationException(id, failure);
            Check(visited, id + " closed before the test ran");
            Check((result == true) == (gesture == Gesture.Accept), id + " unexpected result " + result);
            Check(!w.IsVisible && parent.IsVisible && parent.IsEnabled, id + " modal cleanup");
            dialogs++;
        }

        private static HashSet<Color> Run(Window root, Window nested, bool dark)
        {
            Ui.Theme(dark);
            var palette = new HashSet<Color>();
            foreach (NoticeKind kind in Enum.GetValues(typeof(NoticeKind)))
            {
                bool paired = kind == NoticeKind.Delete || kind == NoticeKind.Restore ||
                    kind == NoticeKind.Warning || kind == NoticeKind.Import || kind == NoticeKind.Replace;
                Exercise(root, kind, Gesture.Accept, paired, palette);
            }
            Exercise(nested, NoticeKind.Import, Gesture.Cancel, true, palette, true);
            Exercise(nested, NoticeKind.Restore, Gesture.Close, true, palette);
            Exercise(nested, NoticeKind.Delete, Gesture.Escape, true, palette);
            Exercise(nested, NoticeKind.Info, Gesture.Escape, false, palette);
            Exercise(nested, NoticeKind.Error, Gesture.Close, false, palette);
            Exercise(nested, NoticeKind.Warning, Gesture.WindowClose, true, palette);
            Exercise(nested, NoticeKind.Delete, Gesture.Enter, true, palette);
            Exercise(nested, NoticeKind.Restore, Gesture.Enter, true, palette);
            Exercise(nested, NoticeKind.Replace, Gesture.Enter, true, palette);
            Check(nested.Owner == root && nested.IsEnabled && root.IsEnabled, "parent ownership or focus was lost");
            return palette;
        }

        [STAThread]
        public static int Main()
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            try
            {
                var root = new Window { Width = 320, Height = 220 };
                Offscreen(root);
                root.Show();
                var nested = new Window { Width = 310, Height = 210, Owner = root };
                Offscreen(nested);
                nested.Show();
                var light = Run(root, nested, false);
                var dark = Run(root, nested, true);
                Check(light.Count > 0 && dark.Count > 0 && !light.SetEquals(dark), "theme did not affect rendered text");
                nested.Close();
                root.Close();
                Console.WriteLine("PASS {0} notice checks across {1} modal dialogs", checks, dialogs);
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
            finally { app.Shutdown(); }
        }
    }
}
