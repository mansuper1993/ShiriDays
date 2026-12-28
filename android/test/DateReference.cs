using System;
using System.Globalization;
using System.IO;
using System.Text;
using Shiri;

// Compiled alongside the actual Windows date engine. No app settings or files are read.
static class DateReference
{
    static string Iso(DateTime date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    static void Main(string[] args)
    {
        var calendar = new ChineseLunisolarCalendar();
        var first = calendar.MinSupportedDateTime;
        var random = new Random(1234);
        var item = new DayItem();
        using (var output = new StreamWriter(args[0], false, new UTF8Encoding(false)))
        {
            for (var d = first; d <= calendar.MaxSupportedDateTime; d = d.AddDays(1))
            {
                output.Write(Iso(d) + "\t" + Dates.LunarFull(d) + "\t" + Dates.CalendarLabel(d));
                if (d.Year <= 2099)
                {
                    // One reproducible anchor per day, shared by all eight schedules.
                    item.Date = first.AddDays(random.Next((d - first).Days + 1));
                    output.Write("\t" + Iso(item.Date));
                    for (item.Repeat = 0; item.Repeat < 8; ++item.Repeat)
                        output.Write("\t" + Iso(Dates.Occurs(item, d)));
                }
                output.WriteLine();
            }
        }
    }
}
