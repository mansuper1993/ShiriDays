using System;
using System.IO;
using System.Linq;
using Shiri;

// Compiled alongside the real Windows application, with this alternate entry point.
internal static class BackupCompat {
    [STAThread]
    static void Main(string[] args) {
        string root = args[1];
        string original = Path.Combine(root, "windows.shiri");
        if (args[0] == "write") {
            var book = new Book { Dark = true, WidgetX = -134, Sort = 1 };
            for (int i = 0; i < 8; ++i) {
                book.Items.Add(new DayItem {
                    Title = "纪念日 " + i, Repeat = i, Date = new DateTime(2024,2,29),
                    Note = "午后☀️ \r\n\" \\ 🐈", Pinned = i == 0, Cover = "dusk", Category = "纪念日",
                    Alert = 3, LastAlert = "2026-12-27",
                    StyleId = i < 4 ? new[]{"love","birthday","exam","photo"}[i] : ""
                });
            }
            var photo = book.Items[3];
            photo.Photo = Looks.LoadPhoto(args[2]);
            photo.PhotoX = 0; photo.PhotoY = 87; photo.PhotoZoom = 250;
            Store.Save(Path.Combine(root, "windows.json"), book);
            CoverStore.Export(original, book);
        } else {
            var expected = CoverStore.Import(original);
            var actual = CoverStore.Import(Path.Combine(root, "android.shiri"));
            var plain = Store.Read(Path.Combine(root, "android.json"));
            if (actual.Items.Count != 8 || plain.Items.Count != 8) throw new Exception("count");
            for (int i = 0; i < 8; ++i) {
                var a = expected.Items[i];
                var b = actual.Items[i];
                var c = plain.Items[i];
                foreach (var d in new[]{ b, c }) {
                    if (d.Id != a.Id || d.Title != a.Title || d.Note != a.Note + " · 手机" ||
                        d.Category != a.Category || d.Cover != a.Cover || d.Date != a.Date ||
                        d.Repeat != i || d.Pinned != a.Pinned || d.Alert != a.Alert ||
                        d.LastAlert != a.LastAlert) throw new Exception("day " + i);
                }
                if (a.StyleId != b.StyleId || c.StyleId != "" || c.Photo != null ||
                    a.PhotoX != b.PhotoX || a.PhotoY != b.PhotoY || a.PhotoZoom != b.PhotoZoom ||
                    (a.Photo != null && !a.Photo.SequenceEqual(b.Photo))) throw new Exception("cover " + i);
            }
            Console.WriteLine("PASS Windows read Android JSON and SHIRI (all schedules, crop, JPEG bytes)");
        }
    }
}
