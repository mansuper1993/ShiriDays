using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Shiri
{
    public class DayItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public string Note { get; set; }
        public string Cover { get; set; }
        public DateTime Date { get; set; }
        public int Repeat { get; set; }
        // Keep the original wire values (0..3 solar, 4 lunar annual). Calendar
        // and frequency are separate choices everywhere outside this mapping.
        private static readonly int[] LunarCodes = { 7, 4, 5, 6 };
        internal bool IsLunar { get { return Repeat >= 4; } }
        internal int Frequency { get { return IsLunar ? Array.IndexOf(LunarCodes, Repeat) : Repeat; } }
        internal void SetSchedule(bool lunar, int frequency)
        {
            if (frequency < 0 || frequency > 3) throw new ArgumentOutOfRangeException("frequency");
            Repeat = lunar ? LunarCodes[frequency] : frequency;
        }
        public bool Pinned { get; set; }
        public int Alert { get; set; }
        public string LastAlert { get; set; }
        // Kept in the separate cover store. The version 1 JSON schema is unchanged.
        public string StyleId {get; set;}
        public byte[] Photo {get; set;}
        public int PhotoX {get; set;}
        public int PhotoY {get; set;}
        public int PhotoZoom {get; set;}

        public DayItem()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = Note = LastAlert = "";
            StyleId = ""; PhotoX = PhotoY = 50; PhotoZoom = 100;
            Category = "生活";
            Cover = "coast";
            Date = DateTime.Today;
            Alert = -1;
        }

        internal static int DefaultFrequency(string category)
        {
            return category == "生日" || category == "纪念日" || category == "节日" ? 1 : 0;
        }

        // Only apply category defaults to new entries. Old records keep their own schedules.
        internal static DayItem NewDay(DateTime date, string category)
        {
            return new DayItem { Date = date.Date, Category = category, Repeat = DefaultFrequency(category) };
        }

        public DayItem Copy() { return (DayItem)MemberwiseClone(); }
    }

    public class Book
    {
        public List<DayItem> Items { get; set; }
        public bool TopMost { get; set; }
        public bool Dark { get; set; }
        public bool Tray { get; set; }
        public string FocusId { get; set; }
        public bool Widget { get; set; }
        public int WidgetX { get; set; }
        public int WidgetY { get; set; }
        public bool WidgetTop { get; set; }
        public int Sort { get; set; }

        public Book()
        {
            Items = new List<DayItem>();
            FocusId = "";
            Tray = true;
            WidgetX = WidgetY = -32000;
            WidgetTop = true;
        }
    }

    public static class Dates
    {
        private static readonly ChineseLunisolarCalendar Calendar = new ChineseLunisolarCalendar();
        private static readonly string[] Months = { "正", "二", "三", "四", "五", "六", "七", "八", "九", "十", "冬", "腊" };
        private static readonly string[] Days = {
            "初一", "初二", "初三", "初四", "初五", "初六", "初七", "初八", "初九", "初十",
            "十一", "十二", "十三", "十四", "十五", "十六", "十七", "十八", "十九", "二十",
            "廿一", "廿二", "廿三", "廿四", "廿五", "廿六", "廿七", "廿八", "廿九", "三十"
        };
        private static readonly string[] Repeats = { "不重复", "每年", "每月", "每周" };

        public static string RepeatName(int type)
        {
            return type >= 0 && type < Repeats.Length ? Repeats[type] : Repeats[0];
        }

        internal static bool HasLunar(DateTime date)
        {
            return date >= Calendar.MinSupportedDateTime && date <= Calendar.MaxSupportedDateTime;
        }

        // .NET numbers months in chronological order, inserting a leap month as a separate slot.
        private static int LunarMonth(DateTime date, out bool leap)
        {
            int slot = Calendar.GetMonth(date);
            int extra = Calendar.GetLeapMonth(Calendar.GetYear(date));
            leap = slot == extra;
            return extra != 0 && slot >= extra ? slot - 1 : slot;
        }

        public static string Lunar(DateTime date)
        {
            return LunarMonthLabel(date) + LunarDay(date);
        }

        internal static string LunarFull(DateTime date)
        {
            return LunarYearMonth(date) + LunarDay(date);
        }

        internal static string LunarYearMonth(DateTime date)
        {
            return HasLunar(date) ? Calendar.GetYear(date).ToString(CultureInfo.InvariantCulture) + "年" + LunarMonthLabel(date) : "";
        }

        public static string LunarShort(DateTime date)
        {
            if (!HasLunar(date)) return "";
            return Calendar.GetDayOfMonth(date) == 1 ? LunarMonthLabel(date) : LunarDay(date);
        }

        internal static string LunarDay(DateTime date)
        {
            return HasLunar(date) ? Days[Calendar.GetDayOfMonth(date) - 1] : "";
        }

        internal static string LunarMonthLabel(DateTime date)
        {
            if (!HasLunar(date)) return "";
            bool leap;
            int month = LunarMonth(date, out leap);
            return (leap ? "闰" : "") + Months[month - 1] + "月";
        }

        // Festivals take the short line in the calendar. The full lunar date
        // remains available in the tooltip and in the selected date summary.
        internal static string CalendarLabel(DateTime date)
        {
            if (!HasLunar(date)) return "";
            switch (Lunar(date))
            {
                case "正月初一": return "春节";
                case "正月十五": return "元宵节";
                case "五月初五": return "端午节";
                case "七月初七": return "七夕";
                case "八月十五": return "中秋节";
                case "九月初九": return "重阳节";
                case "腊月初八": return "腊八节";
            }
            if (Lunar(date.AddDays(1)) == "正月初一") return "除夕";
            switch (date.Month * 100 + date.Day)
            {
                case 101: return "元旦";
                case 214: return "情人节";
                case 308: return "妇女节";
                case 501: return "劳动节";
                case 601: return "儿童节";
                case 910: return "教师节";
                case 1001: return "国庆节";
                case 1225: return "圣诞节";
            }
            string term = SolarTerms.Label(date);
            return term.Length > 0 ? term : LunarShort(date);
        }

        private static DateTime NextLunarMonth(DateTime start, DateTime today)
        {
            int day = Calendar.GetDayOfMonth(start);
            DateTime first = today.AddDays(1 - Calendar.GetDayOfMonth(today));
            // Leap months count as separate months. Clamp only this occurrence.
            for (int i = 0; i < 2; i++)
            {
                int length = Calendar.GetDaysInMonth(Calendar.GetYear(first), Calendar.GetMonth(first));
                var hit = first.AddDays(Math.Min(length, day) - 1);
                if (hit >= today) return hit;
                first = first.AddDays(length);
            }
            throw new ArgumentOutOfRangeException("today", "下一次日期超过系统支持的农历范围。");
        }

        internal static DateTime InLunarYear(DateTime start, int year)
        {
            bool leap;
            int month = LunarMonth(start, out leap);
            int day = Calendar.GetDayOfMonth(start);
            int extra = Calendar.GetLeapMonth(year);
            int slot = month;
            // Prefer the original leap month when available. Otherwise use its regular counterpart.
            if ((extra > 0 && extra <= month) || (leap && extra == month + 1)) slot++;
            int actual = Math.Min(day, Calendar.GetDaysInMonth(year, slot));
            return Calendar.ToDateTime(year, slot, actual, 0, 0, 0, 0);
        }

        private static DateTime NextLunar(DateTime start, DateTime today)
        {
            for (int year = Calendar.GetYear(today); year <= Calendar.GetYear(Calendar.MaxSupportedDateTime); year++)
            {
                DateTime date = InLunarYear(start, year);
                if (date >= today) return date;
            }
            throw new ArgumentOutOfRangeException("today", "下一次日期超过系统支持的农历范围。");
        }

        private static DateTime Clamped(int year, int month, int day)
        {
            return new DateTime(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
        }

        public static DateTime Occurs(DayItem item, DateTime today)
        {
            if (item == null) throw new ArgumentNullException("item");
            DateTime start = item.Date.Date;
            today = today.Date;
            if (item.Frequency == 0 || today <= start) return start;
            // Always derive from the original date, so short months never change the next cycle.
            switch (item.Frequency)
            {
                case 1:
                    if (item.IsLunar) return NextLunar(start, today);
                    DateTime annual = Clamped(today.Year, start.Month, start.Day);
                    return annual >= today ? annual : Clamped(today.Year + 1, start.Month, start.Day);
                case 2:
                    if (item.IsLunar) return NextLunarMonth(start, today);
                    DateTime monthly = Clamped(today.Year, today.Month, start.Day);
                    if (monthly >= today) return monthly;
                    DateTime next = new DateTime(today.Year, today.Month, 1).AddMonths(1);
                    return Clamped(next.Year, next.Month, start.Day);
                case 3:
                    return today.AddDays(((int)start.DayOfWeek - (int)today.DayOfWeek + 7) % 7);
                default:
                    throw new ArgumentOutOfRangeException("item", "不支持这种重复方式。");
            }
        }

        internal static DateTime SpringFestival(int year)
        {
            return Calendar.ToDateTime(year, 1, 1, 0, 0, 0, 0);
        }
    }

    public static class Store
    {
        private const int MaxBytes = 16 * 1024 * 1024;
        private const int MaxItems = 5000;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly string[] Categories = { "生活", "生日", "纪念日", "节日", "工作", "学习", "旅行" };
        private static readonly string[] Covers = { "coast", "peaks", "dusk", "spring" };
        private static readonly int[] Alerts = { -1, 0, 1, 3, 7 };
        private static readonly string[] BookKeys = {
            "Version", "Items", "TopMost", "Dark", "Tray", "FocusId", "Widget", "WidgetX", "WidgetY", "WidgetTop", "Sort"
        };
        private static readonly string[] ItemKeys = { "Id", "Title", "Category", "Note", "Cover", "Date", "Repeat", "Pinned", "Alert", "LastAlert" };

        public static Book Demo(DateTime today)
        {
            today = today.Date;
            int year = today.Year;
            Book book = new Book();
            book.Items.Add(new DayItem {
                Title = "新年第一天", Date = new DateTime(year + 1, 1, 1), Category = "节日",
                Cover = "coast", Pinned = true, Repeat = 1
            });
            if (year >= 1901 && year <= 2100)
                book.Items.Add(new DayItem {
                    Title = "春节", Date = Dates.SpringFestival(year), Category = "节日", Cover = "spring", Repeat = 4
                });
            book.Items.Add(new DayItem {
                Title = "国际劳动节", Date = new DateTime(year, 5, 1), Category = "节日", Cover = "peaks", Repeat = 1
            });
            book.Items.Add(new DayItem {
                Title = year.ToString(CultureInfo.InvariantCulture) + " 年的第一天",
                Date = new DateTime(year, 1, 1), Category = "纪念日", Cover = "dusk"
            });
            book.Items.Add(new DayItem {
                Title = "周末", Date = today.AddDays(6 - (int)today.DayOfWeek), Cover = "coast", Repeat = 3
            });
            book.FocusId = book.Items[0].Id;
            return book;
        }

        private static JavaScriptSerializer Json()
        {
            return new JavaScriptSerializer { MaxJsonLength = MaxBytes, RecursionLimit = 8 };
        }

        private static Dictionary<string, object> Map(object value, string[] keys)
        {
            var map = value as Dictionary<string, object>;
            if (map == null || map.Keys.Any(k => !keys.Contains(k)))
                throw new InvalidDataException("文件结构不符合拾日备份格式。");
            return map;
        }

        private static T Field<T>(Dictionary<string, object> map, string name, T fallback)
        {
            object value;
            if (!map.TryGetValue(name, out value)) return fallback;
            if (!(value is T)) throw new InvalidDataException("字段 " + name + " 的数据类型不正确。");
            return (T)value;
        }

        private static void Validate(Book book)
        {
            if (book == null || book.Items == null || book.Items.Count > MaxItems)
                throw new InvalidDataException("列表无效或超过 5000 条。");
            if (book.Sort < 0 || book.Sort > 2) throw new InvalidDataException("排序方式无效。");
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DayItem item in book.Items)
            {
                Guid id;
                if (item == null || !Guid.TryParseExact(item.Id, "N", out id) || !seen.Add(item.Id))
                    throw new InvalidDataException("日期标识无效或重复。");
                if (String.IsNullOrWhiteSpace(item.Title) || item.Title.Length > 120 || item.Title.Any(Char.IsControl))
                    throw new InvalidDataException("标题应为 1 至 120 个字符的单行文字。");
                if ((item.Note ?? "").Length > 4000 || (item.Note ?? "").Contains('\0') || (item.LastAlert ?? "").Length > 128)
                    throw new InvalidDataException("备注或提醒记录无效。");
                if (!Categories.Contains(item.Category) || !Covers.Contains(item.Cover))
                    throw new InvalidDataException("分类或封面无效。");
                if (item.Frequency < 0 || item.Frequency > 3 || !Alerts.Contains(item.Alert))
                    throw new InvalidDataException("重复或提醒设置无效。");
                if (item.Date.Date < new DateTime(1901,2,19) || item.Date.Date > new DateTime(2099,12,31))
                    throw new InvalidDataException("日期应在 1901-02-19 至 2099-12-31 之间。");
            }
        }

        private static string Focus(Book book)
        {
            return book.Items.Any(d => d.Id == book.FocusId) ? book.FocusId : "";
        }

        private static Book Parse(string json)
        {
            var map = Map(Json().DeserializeObject(json), BookKeys);
            if (Field(map, "Version", 1) != 1) throw new InvalidDataException("不支持此备份版本。");
            var items = Field<object[]>(map, "Items", null);
            if (items == null || items.Length > MaxItems) throw new InvalidDataException("找不到日期列表或超过 5000 条。");
            Book book = new Book {
                TopMost = Field(map, "TopMost", false), Dark = Field(map, "Dark", false),
                Tray = Field(map, "Tray", true), Widget = Field(map, "Widget", false),
                WidgetX = Field(map, "WidgetX", -32000), WidgetY = Field(map, "WidgetY", -32000),
                WidgetTop = Field(map, "WidgetTop", true), Sort = Field(map, "Sort", 0),
                FocusId = Field(map, "FocusId", "")
            };
            foreach (object entry in items)
            {
                var fields = Map(entry, ItemKeys);
                DayItem item = new DayItem();
                DateTime date;
                if (!DateTime.TryParseExact(Field(fields, "Date", ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                    throw new InvalidDataException("日期无效，应使用 yyyy-MM-dd 格式。");
                item.Date = date;
                item.Id = Field(fields, "Id", item.Id);
                item.Title = Field(fields, "Title", "");
                item.Category = Field(fields, "Category", item.Category);
                item.Note = Field(fields, "Note", "");
                item.Cover = Field(fields, "Cover", item.Cover);
                item.Repeat = Field(fields, "Repeat", 0);
                item.Pinned = Field(fields, "Pinned", false);
                item.Alert = Field(fields, "Alert", -1);
                item.LastAlert = Field(fields, "LastAlert", "");
                book.Items.Add(item);
            }
            Validate(book);
            book.FocusId = Focus(book);
            return book;
        }

        public static Book Load(string path)
        {
            try { return Read(path); }
            catch (FileNotFoundException) { return Demo(DateTime.Today); }
            catch (DirectoryNotFoundException) { return Demo(DateTime.Today); }
        }

        public static Book Read(string path)
        {
            using (FileStream input = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (input.Length > MaxBytes) throw new InvalidDataException("文件不能超过 16 MB。");
                try
                {
                    using (var reader = new StreamReader(input, Utf8, false))
                    {
                        string json = reader.ReadToEnd();
                        if (json.Length > 0 && json[0] == '\uFEFF') json = json.Substring(1);
                        return Parse(json);
                    }
                }
                catch (ArgumentException e) { throw new InvalidDataException("请检查文件编码和 JSON 格式。", e); }
                catch (InvalidOperationException e) { throw new InvalidDataException("无法解析拾日备份。", e); }
            }
        }

        internal static byte[] Encode(Book book)
        {
            Validate(book);
            string json = Json().Serialize(new {
                Version = 1, book.TopMost, book.Dark, book.Tray, book.Widget, FocusId = Focus(book),
                book.WidgetX, book.WidgetY, book.WidgetTop, book.Sort,
                Items = book.Items.Select(d => new {
                    d.Id, d.Title, d.Category, Note = d.Note ?? "", d.Cover,
                    Date = d.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    d.Repeat, d.Pinned, d.Alert, LastAlert = d.LastAlert ?? ""
                }).ToArray()
            });
            byte[] data = Utf8.GetBytes(json);
            if (data.Length > MaxBytes) throw new InvalidDataException("文件不能超过 16 MB。");
            return data;
        }
        internal static Book Decode(byte[] data)
        {
            if(data.Length>MaxBytes)throw new InvalidDataException("日期列表不能超过 16 MB。");
            return Parse(Utf8.GetString(data));
        }
        public static void Save(string path, Book book)
        {
            var data=Encode(book);
            string target = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            bool existing = File.Exists(target);
            // Never replace a corrupt original or rotate it over its known-good backup.
            if (existing) Read(target);
            string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    output.Write(data, 0, data.Length);
                    output.Flush(true);
                }
                if (existing) File.Replace(temp, target, target + ".bak", true);
                else File.Move(temp, target);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
