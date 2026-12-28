using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Shiri;

internal static class CoreTests
{
    private static int passed;
    private static DateTime D(string date)
    {
        return DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
    private static void Test(bool condition, string name)
    {
        if (!condition) throw new Exception("Failed: " + name);
        passed++;
    }
    private static void Invalid(Action attempt, string name)
    {
        try { attempt(); }
        catch (InvalidDataException) { passed++; return; }
        throw new Exception("Accepted malformed input: " + name);
    }
    private static void Check(int repeat, string start, string today, string expected)
    {
        DayItem i = new DayItem { Date = D(start).AddHours(9), Repeat = repeat };
        DateTime result = Dates.Occurs(i, D(today).AddHours(18));
        Test(result == D(expected), repeat + " " + start + " on " + today + " expected " + expected + " got " + result);
    }
    private static void CheckLunar(string date, string full, string abbreviated)
    {
        DateTime value = D(date);
        Test(Dates.Lunar(value) == full, "lunar date " + date + " expected " + full);
        Test(Dates.LunarShort(value) == abbreviated, "lunar label " + date + " expected " + abbreviated);
    }
    private static void CalendarTests()
    {
        CheckLunar("2025-01-28", "腊月廿九", "廿九");
        CheckLunar("2025-06-25", "六月初一", "六月");
        CheckLunar("2025-07-24", "六月三十", "三十");
        CheckLunar("2025-07-25", "闰六月初一", "闰六月");
        CheckLunar("2025-07-26", "闰六月初二", "初二");
        CheckLunar("2025-08-22", "闰六月廿九", "廿九");
        CheckLunar("2025-08-23", "七月初一", "七月");
        CheckLunar("2025-10-06", "八月十五", "十五");
        CheckLunar("2025-12-20", "冬月初一", "冬月");
        CheckLunar("2025-12-31", "冬月十二", "十二");
        CheckLunar("2026-01-01", "冬月十三", "十三");
        CheckLunar("2026-01-19", "腊月初一", "腊月");
        CheckLunar("2026-02-10", "腊月廿三", "廿三");
        CheckLunar("2026-02-16", "腊月廿九", "廿九");
        CheckLunar("2026-02-17", "正月初一", "正月");
        CheckLunar("2026-02-18", "正月初二", "初二");
        CheckLunar("1901-02-18", "", "");
        CheckLunar("1901-02-19", "正月初一", "正月");
        CheckLunar("2099-12-31", "冬月二十", "二十");
        CheckLunar("2101-01-28", "腊月廿九", "廿九");
        CheckLunar("2101-01-29", "", "");
        Test(Dates.LunarFull(D("2026-02-16"))=="2025年腊月廿九","lunar year changes at first month");
        Test(Dates.LunarFull(D("2025-07-25"))=="2025年闰六月初一","leap month label");
        Test(Dates.CalendarLabel(D("2026-12-07"))=="大雪" && Dates.CalendarLabel(D("2026-12-22"))=="冬至","reference solar terms");
        Test(Dates.CalendarLabel(D("2026-12-25"))=="圣诞节" && Dates.CalendarLabel(D("2026-12-28"))=="二十","reference labels");
        Test(Dates.CalendarLabel(D("2026-02-16"))=="除夕" && Dates.CalendarLabel(D("2026-02-17"))=="春节","new year labels");
        Test(Dates.CalendarLabel(D("2025-10-06"))=="中秋节" && Dates.CalendarLabel(D("2025-07-25"))=="闰六月","festival and leap labels");
        for (int repeat = 0; repeat <= 7; repeat++)
        {
            Check(repeat, "2030-12-31", "2026-12-31", "2030-12-31");
            Check(repeat, "2026-12-31", "2026-12-31", "2026-12-31");
        }
        Check(0, "2025-01-01", "2026-01-01", "2025-01-01");
        Check(1, "2024-02-29", "2025-01-01", "2025-02-28");
        Check(1, "2024-02-29", "2025-02-28", "2025-02-28");
        Check(1, "2024-02-29", "2027-03-01", "2028-02-29");
        Check(1, "2024-09-13", "2026-09-14", "2027-09-13");
        Check(2, "2020-01-31", "2028-02-01", "2028-02-29");
        Check(2, "2020-01-31", "2027-02-28", "2027-02-28");
        Check(2, "2020-01-31", "2027-03-01", "2027-03-31");
        Check(2, "2020-01-30", "2027-12-31", "2028-01-30");
        Check(3, "2026-12-26", "2027-01-01", "2027-01-02");
        Check(3, "2026-12-26", "2027-01-02", "2027-01-02");
        Check(3, "2026-12-26", "2027-01-03", "2027-01-09");
        Check(4, "2025-01-29", "2026-01-01", "2026-02-17");
        Check(4, "2025-01-29", "2026-02-17", "2026-02-17");
        Check(4, "2025-01-29", "2026-02-18", "2027-02-06");
        Check(4, "2024-02-09", "2025-01-01", "2025-01-28");
        Check(4, "2023-03-22", "2024-02-10", "2024-03-10");
        Check(4, "2024-09-17", "2025-08-01", "2025-10-06");
        Check(4, "2025-10-06", "2026-06-01", "2026-09-25");
        Check(5, "2025-06-25", "2025-06-26", "2025-07-25");
        Check(5, "2025-06-25", "2025-07-26", "2025-08-23");
        Check(5, "2025-07-24", "2025-07-25", "2025-08-22");
        Check(5, "2025-07-24", "2025-08-23", "2025-09-21");
        Check(5, "2025-12-20", "2026-01-01", "2026-01-19");
        Check(5, "2025-12-20", "2026-02-01", "2026-02-17");
        Check(6, "2025-07-25", "2025-07-26", "2025-08-01");
        Check(7, "2025-07-25", "2025-07-26", "2025-07-25");
        Check(5, "2025-06-25", "2099-12-31", "2100-01-10");

        // Across a century of leap months, the next occurrence is never in the past or
        // detached from the original named month, including small lunar months.
        DayItem moon = new DayItem { Date = D("2023-03-22"), Repeat = 4 };
        for (int y = 2024; y <= 2099; y++)
        {
            DateTime today = new DateTime(y, 1, 1);
            DateTime next = Dates.Occurs(moon, today);
            Test(next >= today && next.Year == y && Dates.Lunar(next).EndsWith("二月初一"), "leap month " + y);
            Test(Dates.Occurs(moon, next) == next && Dates.Occurs(moon, next.AddDays(1)) > next, "inclusive recurrence " + y);
        }
    }

    private static void StorageTests(string dir)
    {
        var schedules = new Book();
        foreach(bool lunar in new[]{false,true})
            for(int f = 0; f <= 3; f++) {
                var day = new DayItem { Title = "跨年", Date = D("2026-02-16") };
                day.SetSchedule(lunar, f);
                schedules.Items.Add(day);
            }
        var saved = Store.Decode(Store.Encode(schedules));
        for (int k=0; k<8; ++k) {
            var day=saved.Items[k];
            Test(day.IsLunar == (k>=4) && day.Frequency==k%4 && day.Date == D("2026-02-16"),"calendar round trip "+k);
        }
        Test(saved.Items[5].Repeat==4,"legacy lunar annual encoding");
        string path = Path.Combine(dir, "book.json");
        Book demo = Store.Load(path);
        Test(demo.Items.Count == 5 && !File.Exists(path), "initial load does not write");
        Test(demo.Tray && !demo.TopMost && !demo.Dark && !demo.Widget, "default settings");
        Test(demo.WidgetX == -32000 && demo.WidgetY == -32000 && demo.WidgetTop && demo.Sort == 0, "default widget settings");
        Test(demo.Items.All(d => d.Alert == -1 && d.LastAlert == ""), "quiet demo");
        demo = Store.Demo(D("2026-12-26"));
        Test(demo.Items.Single(d => d.Pinned).Date == D("2027-01-01"), "New Year");
        Test(demo.Items[0].Id == demo.FocusId && demo.Items[0].Title == "新年第一天", "focus");
        Test(Dates.Occurs(demo.Items.Single(d => d.Repeat == 4), D("2026-12-26")) == D("2027-02-06"), "next CNY");
        Test(demo.Items.Single(d => d.Repeat == 3).Date == D("2026-12-26"), "today is Saturday");
        Test(Store.Demo(D("2026-12-27")).Items.Single(d => d.Repeat == 3).Date == D("2027-01-02"), "Sunday");
        DayItem item = demo.Items[0];
        var copy = item.Copy();
        copy.Title = "copy";
        Test(item.Id == copy.Id && item.Title != copy.Title, "independent clone");
        item.Note = "午后☀️ \r\n\" \\ 🐈";
        item.LastAlert = "2026-12-25";
        item.Alert = 7;
        demo.Widget = demo.Dark = demo.TopMost = true;
        demo.Tray = false;
        demo.WidgetX = -742;
        demo.WidgetY = 200;
        demo.WidgetTop = false;
        demo.Sort = 2;
        Store.Save(path, demo);
        string serialized = File.ReadAllText(path, Encoding.UTF8);
        Test(serialized.Contains("2027-01-01") && serialized.Contains("新年第一天"), "human-readable UTF-8");
        Book restored = Store.Read(path);
        Test(restored.Widget && restored.Dark && restored.TopMost && !restored.Tray && restored.FocusId == item.Id, "settings");
        Test(restored.WidgetX == -742 && restored.WidgetY == 200 && !restored.WidgetTop && restored.Sort == 2, "widget settings");
        Test(restored.Items[0].Note == item.Note && restored.Items[0].Alert == 7 && restored.Items[0].LastAlert == item.LastAlert, "notes and reminders");
        Test(restored.Items.Select(d => d.Id).SequenceEqual(demo.Items.Select(d => d.Id)), "stable order and ids");
        item.Title = "修订";
        Store.Save(path, demo);
        Test(File.ReadAllText(path + ".bak", Encoding.UTF8) == serialized, "backup after edit");
        Store.Save(path, new Book());
        Test(Store.Read(path + ".bak").Items[0].Title == "修订", "backup rotation");
        Test(Store.Load(path).Items.Count == 0, "empty list remains empty");
        File.WriteAllText(path, "{broken", Encoding.UTF8);
        Invalid(() => Store.Load(path), "damaged original");
        Invalid(() => Store.Save(path, demo), "do not overwrite damaged original");
        Test(File.ReadAllText(path) == "{broken" && Store.Read(path + ".bak").Items[0].Title == "修订", "preserve original and backup");
        Test(!Directory.EnumerateFiles(dir, "*.tmp").Any(), "temporary cleanup");
        File.WriteAllText(path, "{\"Items\":[{\"Title\":\"读书\",\"Date\":\"2026-12-26\"}],\"FocusId\":\"stale\"}", Encoding.UTF8);
        var minimal = Store.Read(path);
        Test(minimal.FocusId == "" && minimal.Tray && minimal.Items[0].Id.Length == 32 && minimal.Items[0].Category == "生活", "missing optionals and BOM");
        Test(minimal.WidgetX == -32000 && minimal.WidgetY == -32000 && minimal.WidgetTop && minimal.Sort == 0, "old widget settings");
        string[] bad = {
            "{}", "null", "[]", "{\"Items\":null}", "{\"Items\":[null]}",
            "{\"Items\":[],\"Sort\":-1}", "{\"Items\":[],\"Sort\":3}", "{\"Items\":[],\"WidgetTop\":1}",
            "{\"Items\":[],\"Version\":2}", "{\"Items\":[],\"Dark\":\"true\"}", "{\"Items\":[],\"Executable\":\"test\"}",
            "{\"Items\":[{\"Date\":\"2026-01-01\"}]}", "{\"Items\":[{\"Title\":\"foo\",\"Date\":\"2026-02-29\"}]}",
            "{\"Items\":[{\"Title\":\"foo\",\"Date\":\"2026-01-01\",\"Repeat\":8}]}",
            "{\"Items\":[{\"Title\":\"foo\",\"Date\":\"2026-01-01\",\"Cover\":\"../img\"}]}",
            "{\"Items\":[{\"Title\":\"foo\",\"Date\":\"2026-01-01\",\"Alert\":2}]}",
            "{\"Items\":[{\"Title\":\"foo\",\"Date\":\"2026-01-01\",\"Category\":\"私人\"}]}",
            "{\"Items\":[{\"Title\":\"foo\",\"Date\":\"1800-01-01\",\"Repeat\":4}]}"
        };
        foreach (string json in bad)
        {
            File.WriteAllText(path, json);
            Invalid(() => Store.Read(path), json);
        }
        File.WriteAllBytes(path, new byte[] { 0xFE, 0xFF, 0x00 });
        Invalid(() => Store.Read(path), "invalid UTF-8");
        demo.Items.Add(item.Copy());
        Invalid(() => Store.Save(Path.Combine(dir, "duplicate.json"), demo), "duplicate ID");
    }
    public static int Main()
    {
        // All file tests are isolated beside the test binary, never in the app's data folder.
        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "core-" + Guid.NewGuid().ToString("N"));
        try
        {
            CalendarTests();
            StorageTests(dir);
            Console.WriteLine("PASS " + passed + " checks");
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 1;
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                foreach (string file in Directory.GetFiles(dir)) File.Delete(file);
                Directory.Delete(dir);
            }
        }
    }
}
