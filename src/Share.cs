using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Shiri {
public partial class MainWindow {
    internal void ExportCard(Window owner, DayItem item) {
        try {
            var asOf = DateTime.Today;
            var dialog = new SaveFileDialog {
                Title = "导出纪念卡", Filter = "PNG 图片 (*.png)|*.png",
                OverwritePrompt = false, DefaultExt = ".png", AddExtension = true,
                FileName = "纪念卡-" + Dates.Occurs(item, asOf).ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".png"
            };
            if (dialog.ShowDialog(owner) != true) return;
            if (!String.Equals(Path.GetExtension(dialog.FileName), ".png", StringComparison.OrdinalIgnoreCase)) {
                Notice.Info(owner, "检查文件名", "纪念卡需要保存为 PNG 图片，请使用 .png 扩展名。");
                return;
            }
            if (!Notice.AllowReplace(owner, dialog.FileName)) return;
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(CardArt(item, asOf)));
            using (var stream = new MemoryStream()) {
                png.Save(stream);
                File.WriteAllBytes(dialog.FileName, stream.ToArray());
            }
            Notice.Saved(owner, "纪念卡已保存", "已生成 PNG 图片，备注和提醒不会出现在图片中。", dialog.FileName);
        } catch (Exception) {
            Notice.Warn(owner, "未能保存纪念卡", "请检查文件夹的写入权限和可用空间，或换一个位置再试。");
        }
    }

    private static FormattedText CardText(string value, double size, Brush color, bool bold = false, string family = "Microsoft YaHei UI") {
        return new FormattedText(value, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight,
            new Typeface(new FontFamily(family), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal,
                FontStretches.Normal), size, color, 1.0);
    }

    // Split at text-element boundaries so even a long unbroken name stays on the paper.
    private static FormattedText CardTitle(string title, Brush ink) {
        title = String.IsNullOrWhiteSpace(title) ? "纪念日" : title.Trim();
        var indices = StringInfo.ParseCombiningCharacters(title);
        const int width = 712;
        for (int size = 92; size >= 16; size -= 2) {
            var text = CardText(title, size, ink, true);
            if (text.Width <= width) return text;
            if (size > 54 && text.Width * 54 <= width * size) continue;
            int maxLines = (int)(242 / (1.43 * size));
            if (maxLines < 2 || text.Width > maxLines * (width + 5)) continue;
            int lineCount = (int)Math.Ceiling(text.Width / width);
            double lineWidth = Math.Min(width, text.Width / lineCount + size * 0.5);
            int start = 0;
            var lines = new System.Collections.Generic.List<string>();
            while (start < indices.Length && lines.Count < maxLines) {
                int a = start + 1, b = indices.Length;
                while (a < b) {
                    int mid = (a + b + 1) / 2;
                    int stop = mid == indices.Length ? title.Length : indices[mid];
                    var line = title.Substring(indices[start], stop - indices[start]);
                    if (CardText(line, size, ink, true).Width <= lineWidth) a = mid;
                    else b = mid - 1;
                }
                int end = a == indices.Length ? title.Length : indices[a];
                lines.Add(title.Substring(indices[start], end - indices[start]).Trim());
                start = a;
            }
            if (start < indices.Length) continue;
            text = CardText(String.Join("\n", lines), size, ink, true);
            text.LineHeight = size * 1.42;
            if (text.Width <= width + 2 && text.Height <= 244) return text;
        }
        throw new InvalidOperationException("标题超出纪念卡可用空间。");
    }

    internal static BitmapSource CardArt(DayItem item, DateTime asOf) {
        if (item == null) throw new ArgumentNullException("item");
        asOf = asOf.Date;
        var date = Dates.Occurs(item, asOf);
        int days = (date - asOf).Days;
        string cover = Looks.Name(item);
        var accent = Ui.Hex(Looks.Accent(item));
        var ink = Ui.Hex(Looks.Ink(item));
        var soft = Ui.Hex("#566C68");
        var paper = Ui.Hex("#FFFDF5");
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen()) {
            dc.DrawRectangle(paper, null, new Rect(0, 0, 1800, 1000));
            var field = new Rect(40, 40, 1720, 734);
            dc.PushClip(new RectangleGeometry(field));
            if(cover=="photo"){
                var photo=Looks.Decoded(item.Photo);
                double k=Math.Max(field.Width/photo.PixelWidth,field.Height/photo.PixelHeight)*item.PhotoZoom/100.0;
                double w=photo.PixelWidth*k,h=photo.PixelHeight*k;
                dc.DrawImage(photo,new Rect(field.X+(field.Width-w)*item.PhotoX/100.0,field.Y+(field.Height-h)*item.PhotoY/100.0,w,h));
            }else dc.DrawImage(Looks.Picture(item), new Rect(-897, 40, 2936, 734));
            var veil = new LinearGradientBrush {
                StartPoint = new Point(0,0), EndPoint = new Point(1,0)
            };
            veil.GradientStops.Add(new GradientStop(Color.FromArgb(250, 250, 249, 237), 0));
            veil.GradientStops.Add(new GradientStop(Color.FromArgb(218, 250, 249, 237), .398));
            veil.GradientStops.Add(new GradientStop(Color.FromArgb(0, 250, 249, 237), .594));
            dc.DrawRectangle(veil, null, field);
            dc.Pop();

            // A simple sunrise and the event category set the tone of the illustration.
            dc.DrawEllipse(Ui.Hex("#EE9452"), null, new Point(144, 146), 24, 24);
            dc.DrawRectangle(Ui.Hex("#F9F8ED"), null, new Rect(116, 153, 56, 21));
            dc.DrawLine(new Pen(accent, 4), new Point(109,153), new Point(179,153));
            dc.DrawLine(new Pen(accent, 3), new Point(126,164), new Point(162,164));
            var category = CardText(item.Category ?? "生活", 36, accent, true);
            dc.DrawText(category, new Point(200, 144 - category.Height / 2));
            var title = CardTitle(item.Title, ink);
            dc.DrawText(title, new Point(110, 321 - title.Height / 2));
            if (days == 0) {
                dc.DrawText(CardText("就是今天", 130, accent, true), new Point(105, 484));
            } else {
                var when = CardText(Ui.When(days), 50, accent, true);
                var unit = CardText("天", 50, accent, true);
                var number = CardText(Math.Abs(days).ToString(CultureInfo.InvariantCulture), 241, accent, true, "Segoe UI");
                if (number.Width > 516)
                    number = CardText(number.Text, 241 * 516 / number.Width, accent, true, "Segoe UI");
                const double baseline = 643;
                dc.DrawText(when, new Point(110, baseline - when.Baseline));
                dc.DrawText(number, new Point(230, baseline - number.Baseline));
                dc.DrawText(unit, new Point(254 + number.Width, baseline - unit.Baseline));
            }
            var dateText = CardText(item.IsLunar ? "农历"+Dates.LunarFull(date) :
                date.ToString("yyyy 年 M 月 d 日", CultureInfo.InvariantCulture), 52, ink, true);
            dc.DrawText(dateText, new Point(111, 887 - dateText.Height / 2));
            var weekday = CardText("星期" + "日一二三四五六"[(int)date.DayOfWeek], 38, soft);
            dc.DrawEllipse(accent, null, new Point(151 + dateText.Width, 888), 5, 5);
            dc.DrawText(weekday, new Point(190 + dateText.Width, 887 - weekday.Height / 2));
            var stamp = CardText("截至  " + asOf.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture), 34, soft);
            dc.DrawText(stamp, new Point(1688 - stamp.Width, 887 - stamp.Height / 2));
        }
        var bitmap = new RenderTargetBitmap(1800, 1000, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }
}
}
