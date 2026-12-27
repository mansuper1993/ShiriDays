using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace Shiri
{
    internal static class StartupUiTest
    {
        private static int checks;

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            checks++;
        }

        private static void ShowHidden(Window window)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = window.Top = -10000;
            window.ShowActivated = window.ShowInTaskbar = window.Topmost = false;
            window.Opacity = 0;
            window.Show();
            Layout(window);
        }

        private static void Layout(Window window)
        {
            window.UpdateLayout();
            window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
            window.UpdateLayout();
        }

        private static IEnumerable<FrameworkElement> Elements(DependencyObject parent)
        {
            if (parent is FrameworkElement) yield return (FrameworkElement)parent;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); ++i)
                foreach (var node in Elements(VisualTreeHelper.GetChild(parent, i))) yield return node;
        }

        private sealed class Settings : IDisposable
        {
            internal readonly Window Window;
            internal readonly CheckBox Auto, Tray;
            internal readonly TextBox Clock;

            internal Settings(MainWindow owner)
            {
                Window = owner.MakeSettings();
                ShowHidden(Window);
                var controls = Elements(Window).ToList();
                Auto = controls.OfType<CheckBox>().Single(c => c.Name == "AutoStart");
                Tray = controls.OfType<CheckBox>().Single(c => c.Name == "StartToTray");
                Clock = controls.OfType<TextBox>().Single(c => c.Name == "AlertClock");
                Check(Window.Owner == owner && Auto.IsVisible && Tray.IsVisible && Clock.IsVisible, "settings controls");
                Check(Auto.IsEnabled && Auto.IsChecked == owner.startup.Enabled, "auto-start value");
                Check(Tray.IsEnabled == owner.startup.Enabled, "tray option availability");
                if (owner.startup.Enabled) Check(Tray.IsChecked == owner.startup.ToTray, "tray option value");
            }

            internal void Set(CheckBox box, bool value)
            {
                Check(box.IsEnabled, "inactive checkbox: " + box.Name);
                if (box.IsChecked != value)
                {
                    // Match ToggleButton's event order without injecting any system input.
                    box.SetCurrentValue(ToggleButton.IsCheckedProperty, value);
                    box.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, box));
                }
                Layout(Window);
                Check(box.IsChecked == value, "checkbox did not toggle: " + box.Name);
                Check(Tray.IsEnabled == (Auto.IsChecked == true), "tray depends on auto-start");
            }

            internal void Press(string caption)
            {
                var button = Elements(Window).OfType<Button>().Single(b =>
                    (b.Content as string) == caption || Elements(b).OfType<TextBlock>().Any(t => t.Text == caption));
                Check(button.IsVisible && button.IsEnabled, "unavailable action: " + caption);
                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
                if (Window.IsVisible) Layout(Window);
            }

            internal void Finish(string caption)
            {
                Press(caption);
                Check(!Window.IsVisible, "settings remained open after " + caption);
            }

            public void Dispose() { if (Window.IsVisible) Window.Close(); }
        }

        // Every instance, including each persistence check, uses the same isolated test folder.
        private static StartupSettings Load(string file, string mockFolder)
        {
            var settings = new StartupSettings(file, Assembly.GetExecutingAssembly().Location, mockFolder);
            settings.Initialize();
            return settings;
        }

        private static void VerifySaved(MainWindow owner, string file, string mockFolder, bool enabled, bool? toTray)
        {
            Check(owner.startup.Enabled == enabled, "owner auto-start mismatch");
            if (toTray.HasValue) Check(owner.startup.ToTray == toTray.Value, "owner tray mismatch");
            var reopened = Load(file, mockFolder);
            Check(reopened.Enabled == enabled, "auto-start did not survive restart");
            if (toTray.HasValue) Check(reopened.ToTray == toTray.Value, "tray mode did not survive restart");
            owner.startup = reopened;
        }

        private static void Run(bool dark, string tempFile, string tempStartupDirectory)
        {
            Ui.Theme(dark);
            var book = Store.Demo(DateTime.Today);
            book.Dark = dark;
            var w = new MainWindow(book, tempFile, true);
            try
            {
                w.startup = Load(tempFile, tempStartupDirectory);
                ShowHidden(w);
                Check(Ui.Dark == dark, "theme");
                Check(w.startup.Enabled && w.startup.ToTray, "first launch must enable both options");
                using (var form = new Settings(w))
                {
                    Check(form.Auto.IsChecked == true && form.Tray.IsChecked == true, "first launch checkboxes");
                    form.Set(form.Tray, false);
                    form.Set(form.Auto, false);
                    form.Set(form.Auto, true);
                    form.Set(form.Auto, false);
                    form.Finish("取消");
                }
                VerifySaved(w, tempFile, tempStartupDirectory, true, true);

                using (var form = new Settings(w))
                {
                    form.Set(form.Auto, false);
                    form.Clock.Text = "25:61";
                    form.Press("保存设置");
                    Check(form.Window.IsVisible && form.Auto.IsChecked == false, "invalid time must keep edited form open");
                    Check(w.startup.Enabled && w.startup.ToTray, "validation must precede startup changes");
                    var stillSaved = Load(tempFile, tempStartupDirectory);
                    Check(stillSaved.Enabled && stillSaved.ToTray, "invalid time must leave persisted options untouched");
                    form.Clock.Text = "07:45";
                    form.Finish("保存设置");
                }
                VerifySaved(w, tempFile, tempStartupDirectory, false, null);
                Check(LocalChoices.Read(tempFile).TimeText == "07:45", "corrected clock was not persisted");

                using (var form = new Settings(w))
                {
                    Check(form.Auto.IsChecked == false && !form.Tray.IsEnabled, "disabled on reopen");
                    form.Set(form.Auto, true);
                    form.Set(form.Tray, false);
                    form.Finish("取消");
                }
                VerifySaved(w, tempFile, tempStartupDirectory, false, null);
                using (var form = new Settings(w))
                {
                    form.Set(form.Auto, true);
                    form.Set(form.Tray, false);
                    form.Finish("保存设置");
                }
                VerifySaved(w, tempFile, tempStartupDirectory, true, false);
                using (var form = new Settings(w))
                {
                    Check(form.Tray.IsChecked == false && form.Tray.IsEnabled, "normal launch on reopen");
                    form.Set(form.Tray, true);
                    form.Finish("保存设置");
                }
                VerifySaved(w, tempFile, tempStartupDirectory, true, true);
                using (var form = new Settings(w))
                {
                    Check(form.Tray.IsChecked == true && form.Tray.IsEnabled, "tray launch on reopen");
                    form.Finish("取消");
                }
                Check(Store.Read(tempFile).Dark == dark, "other preferences unchanged");
            }
            finally { w.Close(); }
        }

        private static void TestTheme(bool dark)
        {
            string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "StartupUi-" + Guid.NewGuid().ToString("N"));
            string mock = Path.Combine(directory, "MockLaunch");
            if (Directory.Exists(directory)) throw new IOException("Scratch directory already exists.");
            Directory.CreateDirectory(mock);
            try { Run(dark, Path.Combine(directory, "demo.json"), mock); }
            finally
            {
                // Only files in these two newly created folders are removed. Do not follow links.
                foreach (string path in new[] { mock, directory })
                {
                    if (!Directory.Exists(path)) continue;
                    if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("Unexpected link in test directory.");
                    foreach (string file in Directory.GetFiles(path)) File.Delete(file);
                    Directory.Delete(path);
                }
            }
        }

        [STAThread]
        public static int Main()
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            try
            {
                TestTheme(false);
                TestTheme(true);
                Console.WriteLine("PASS {0} startup settings UI checks", checks);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
            finally { app.Shutdown(); }
        }
    }
}
