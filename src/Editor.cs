using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Shiri
{
    public class Editor : Window
    {
        private static readonly string[] Covers = { "coast", "peaks", "dusk", "spring" };
        private static readonly string[] Styles = { "love", "birthday", "exam", "photo" };
        private const int PhotoIndex = 7;
        private readonly DayItem item;
        private readonly FrameworkElement form;
        private readonly TextBox nameBox, noteBox;
        private readonly DayDateField dateField;
        private readonly ComboBox category;
        private readonly TextBlock titleError;
        private readonly RadioButton[] art = new RadioButton[8];
        private readonly string initialNote;
        private Slider zoom, xFocus, yFocus;
        private Border preview;
        private byte[] photo;
        private int chosen, lastIllustration, lastTheme;
        private bool previewQueued, narrow;

        private T Field<T>(string name) where T : FrameworkElement
        {
            return (T)form.FindName(name);
        }

        public Editor(DayItem original, bool adding = false)
        {
            if (original == null) throw new ArgumentNullException("original");
            item = original;
            Ui.WindowStyleFor(this);
            adding = adding || String.IsNullOrWhiteSpace(item.Title);
            Title = (adding ? "添加日子" : "编辑日子") + " · 拾日";
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            var area = SystemParameters.WorkArea;
            Width = Math.Min(area.Width >= 920 ? 954 : 556, area.Width - 16);
            MaxHeight = Math.Min(840, area.Height - 18);
            SizeToContent = SizeToContent.Height;
            Content = form = (FrameworkElement)XamlReader.Parse(Ui.Text("Editor.xaml"));
            Sheet.Apply(this);
            Field<ScrollViewer>("Scroll").Resources.Add(typeof(ScrollBar), Application.Current.FindResource("Track"));
            nameBox = Field<TextBox>("NameBox");
            titleError = Field<TextBlock>("TitleError");
            category = Field<ComboBox>("CategoryBox");
            dateField = new DayDateField(item);
            Field<Border>("DateField").Child = dateField.View;
            foreach (var name in new[] {"DateBox", "DatePreview", "DateStatus", "CalendarBox", "RepeatBox", "RepeatHint", "AlertBox", "OpenCalendar", "Picker", "Days"})
                form.RegisterName(name, dateField.View.FindName(name));
            noteBox = Field<TextBox>("NoteBox");
            nameBox.Text = item.Title ?? "";
            noteBox.Text = item.Note ?? "";
            initialNote = noteBox.Text;
            category.ItemsSource = Ui.Categories;
            category.SelectedIndex = Math.Max(0, Array.IndexOf(Ui.Categories, item.Category));
            if (adding) FollowCategory();
            category.SelectionChanged += delegate { QueuePreview(); };
            Field<CheckBox>("Pin").IsChecked = item.Pinned;
            ConfigureThemes();
            LayoutForm(Width < 900);
            form.SizeChanged += delegate { LayoutForm(form.ActualWidth < 885); };

            nameBox.TextChanged += delegate { titleError.Text = ""; QueuePreview(); };
            dateField.Changed += QueuePreview;
            Field<Button>("Save").Click += delegate { Commit(); };
            Loaded += delegate { nameBox.Focus(); nameBox.SelectAll(); };
        }

        private void FollowCategory()
        {
            var frequency = Field<ComboBox>("RepeatBox");
            bool choosingDefault = false;
            SelectionChangedEventHandler selectDefault = delegate {
                choosingDefault = true;
                frequency.SelectedIndex = DayItem.DefaultFrequency((string)category.SelectedItem);
                choosingDefault = false;
            };
            category.SelectionChanged += selectDefault;
            // A manual choice takes precedence for the rest of this draft.
            frequency.SelectionChanged += delegate {
                if (!choosingDefault) category.SelectionChanged -= selectDefault;
            };
        }

        private void LayoutForm(bool stack)
        {
            var body = Field<Grid>("EditorBody");
            var themes = Field<StackPanel>("ThemePanel");
            narrow = stack;
            body.ColumnDefinitions[0].Width = new GridLength(stack ? 0 : 386);
            body.ColumnDefinitions[1].Width = new GridLength(stack ? 0 : 26);
            Grid.SetColumnSpan(Field<Grid>("Details"), stack ? 3 : 1);
            Grid.SetRow(themes, stack ? 1 : 0);
            themes.Margin = new Thickness(0, stack ? 18 : 0, 0, 0);
            SizeNote();
        }

        private void SizeNote()
        {
            // Limit the nested text editor even when a long imported note is present.
            noteBox.MaxHeight = narrow ? 77 : chosen == PhotoIndex && photo != null ? 124 : 82;
        }

        private void ConfigureThemes()
        {
            preview = Field<Border>("CardPreview");
            zoom = Field<Slider>("PhotoZoom");
            xFocus = Field<Slider>("PhotoX");
            yFocus = Field<Slider>("PhotoY");
            lastIllustration = Math.Max(0, Array.IndexOf(Covers, item.Cover));
            lastTheme = lastIllustration;
            for (int i = 0; i < art.Length; i++)
            {
                int index = i;
                art[i] = Field<RadioButton>("Art" + i);
                if (i != PhotoIndex)
                {
                    var image = Ui.Picture(i < Covers.Length ? Covers[i] : Styles[i - Covers.Length]);
                    var brush = new ImageBrush(image) { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Right };
                    art[i].Content = new Border { Background = brush, CornerRadius = new CornerRadius(7) };
                }
                art[i].Checked += delegate { SelectTheme(index); };
            }
            int style = Array.IndexOf(Styles, item.StyleId);
            int selected = style < 0 ? lastIllustration : style + Covers.Length;
            if (selected == PhotoIndex)
            {
                if (item.Photo == null || item.Photo.Length == 0) selected = lastIllustration;
                else
                {
                    try
                    {
                        SetThumbnail(item.Photo);
                        zoom.Value = item.PhotoZoom;
                        xFocus.Value = item.PhotoX;
                        yFocus.Value = item.PhotoY;
                    }
                    catch (Exception)
                    {
                        selected = lastIllustration;
                        Field<TextBlock>("PhotoError").Text = "照片无法读取，请重新选择照片或使用其他封面。";
                    }
                }
            }
            foreach (var slider in new[] { zoom, xFocus, yFocus })
                slider.ValueChanged += delegate { ShowPosition(); QueuePreview(); };
            art[PhotoIndex].Click += delegate
            {
                if (photo == null && !PickPhoto()) art[lastTheme].IsChecked = true;
            };
            Field<Button>("ResetPhoto").Click += delegate { ResetPosition(); };
            Field<Button>("ChangePhoto").Click += delegate { PickPhoto(); };
            Field<Button>("RemovePhoto").Click += delegate
            {
                SetThumbnail(null);
                ResetPosition();
                art[lastTheme].IsChecked = true;
            };
            art[selected].IsChecked = true;
        }

        private void SelectTheme(int index)
        {
            chosen = index;
            if (index < Covers.Length) lastIllustration = index;
            if (index < PhotoIndex) lastTheme = index;
            bool hasPhoto = index == PhotoIndex && photo != null;
            Field<TextBlock>("ThemeName").Text = (string)art[index].Tag;
            Field<StackPanel>("PhotoActions").Visibility = index == PhotoIndex ? Visibility.Visible : Visibility.Collapsed;
            Field<Grid>("PhotoControls").Visibility = hasPhoto ? Visibility.Visible : Visibility.Collapsed;
            Field<Button>("ResetPhoto").Visibility = Field<Button>("RemovePhoto").Visibility =
                hasPhoto ? Visibility.Visible : Visibility.Collapsed;
            Field<Button>("ChangePhoto").Content = hasPhoto ? "更换照片" : "选择照片";
            Field<Button>("Save").IsEnabled = index != PhotoIndex || hasPhoto;
            SizeNote();
            ShowPosition();
            DrawPreview();
        }

        private void SetThumbnail(byte[] jpeg)
        {
            var tile = Field<Border>("PhotoTile");
            if (jpeg == null) tile.Background = Ui.B("Soft");
            else tile.Background = new ImageBrush(Looks.Decoded(jpeg)) { Stretch = Stretch.UniformToFill };
            Field<Grid>("PhotoSymbol").Visibility = jpeg == null ? Visibility.Visible : Visibility.Collapsed;
            photo = jpeg;
        }

        internal void UsePhoto(byte[] jpeg)
        {
            if (jpeg == null || jpeg.Length == 0) throw new ArgumentException("请选择有效的照片。");
            SetThumbnail(jpeg);
            Field<TextBlock>("PhotoError").Text = "";
            ResetPosition();
            if (art[PhotoIndex].IsChecked == true) SelectTheme(PhotoIndex);
            else art[PhotoIndex].IsChecked = true;
            if (narrow) Field<StackPanel>("ThemePanel").BringIntoView();
        }

        private bool PickPhoto()
        {
            var dialog = new OpenFileDialog {
                Title = "选择封面照片", Filter = "照片 (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
                CheckFileExists = true, Multiselect = false, RestoreDirectory = true
            };
            if (dialog.ShowDialog(this) != true) return false;
            try
            {
                UsePhoto(Looks.LoadPhoto(dialog.FileName));
                return true;
            }
            catch (Exception ex)
            {
                Notice.Warn(this, "无法添加照片", ex.Message);
                return false;
            }
        }

        private void ResetPosition()
        {
            zoom.Value = 100;
            xFocus.Value = yFocus.Value = 50;
        }

        private void ShowPosition()
        {
            Field<TextBlock>("ZoomValue").Text = (int)zoom.Value + "%";
            Field<TextBlock>("XValue").Text = (int)xFocus.Value + "%";
            Field<TextBlock>("YValue").Text = (int)yFocus.Value + "%";
        }

        // The original item and its photograph are immutable throughout editing.
        private void ApplyTheme(DayItem target)
        {
            bool usesPhoto = chosen == PhotoIndex;
            target.Cover = Covers[lastIllustration];
            target.StyleId = chosen < Covers.Length ? "" : Styles[chosen - Covers.Length];
            target.Photo = usesPhoto ? photo : null;
            target.PhotoZoom = usesPhoto ? (int)zoom.Value : 100;
            target.PhotoX = usesPhoto ? (int)xFocus.Value : 50;
            target.PhotoY = usesPhoto ? (int)yFocus.Value : 50;
        }

        private void QueuePreview()
        {
            if (previewQueued) return;
            previewQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(delegate
            {
                previewQueued = false;
                if (IsLoaded) DrawPreview();
            }));
        }

        private void DrawPreview()
        {
            if (chosen == PhotoIndex && photo == null)
            {
                var message = Ui.T("请选择一张 JPG、PNG 或 BMP 照片", 13, "Hint");
                message.HorizontalAlignment = HorizontalAlignment.Center;
                preview.Child = message;
                return;
            }
            var draft = item.Copy();
            draft.Title = nameBox.Text.Trim();
            draft.Category = (string)category.SelectedItem;
            dateField.ApplyTo(draft);
            ApplyTheme(draft);
            preview.Child = Looks.Preview(draft);
        }

        private void Commit()
        {
            string name = nameBox.Text.Trim();
            if (String.IsNullOrWhiteSpace(name) || name.Any(Char.IsControl))
            {
                titleError.Text = name.Length == 0 ? "请填写名称" : "请使用单行文字";
                nameBox.Focus();
                nameBox.SelectAll();
                return;
            }
            if (!dateField.ApplyTo(item))
            {
                dateField.Input.Focus();
                dateField.Input.SelectAll();
                return;
            }
            item.Title = name;
            item.Category = (string)category.SelectedItem;
            item.Pinned = Field<CheckBox>("Pin").IsChecked == true;
            if (noteBox.Text != initialNote) item.Note = noteBox.Text;
            ApplyTheme(item);
            DialogResult = true;
        }
    }
}
