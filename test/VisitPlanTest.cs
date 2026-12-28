using System;
using System.IO;
using System.Linq;

namespace Shiri
{
    internal static class VisitPlanTest
    {
        static int checks;
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Visit plan: " + message);
            ++checks;
        }
        static void Reject<T>(Action act, string message) where T : Exception
        {
            try { act(); } catch (T) { ++checks; return; }
            throw new Exception("Expected " + typeof(T).Name + ": " + message);
        }
        static VisitPlan Sample(int period = 0, int times = 4)
        {
            return new VisitPlan { Age = 65, Until = 85, Period = period, Times = times,
                Start = new DateTime(2024, 2, 29, 17, 30, 0, DateTimeKind.Local) };
        }

        static void Calendar()
        {
            var p = Sample();
            Check(p.Validate() == null && p.Start == new DateTime(2024, 2, 29), "normalize time");
            Check(p.Cadence == "每年 4 次" && p.Lifetime == 340, "annual chart");
            Check(p.Remaining(p.Start.AddYears(-2)) == 80 && p.Remaining(p.Start) == 80, "annual start");
            Check(p.Remaining(p.Start.AddYears(1)) == 76 && p.Remaining(p.Start.AddYears(4)) == 64, "annual leap");
            Check(p.CurrentAge(p.Start.AddMonths(-1)) == 65 && p.CurrentAge(new DateTime(2025, 2, 27)) == 65 &&
                  p.CurrentAge(new DateTime(2025, 2, 28)) == 66 && p.CurrentAge(new DateTime(2028, 2, 28)) == 68 &&
                  p.CurrentAge(new DateTime(2028, 2, 29)) == 69, "age anniversaries");
            Check(p.End == new DateTime(2044, 2, 29) && p.CurrentAge(p.End.AddYears(4)) == 89, "age after end");
            var origin = new DateTime(1959, 2, 28);
            Check(p.TotalDays == (p.End - origin).Days && p.ElapsedDays(p.Start) == (p.Start - origin).Days,
                  "time progress starts at estimated birth date");
            Check(p.ElapsedDays(DateTime.MinValue) == 0 && p.ElapsedDays(p.End.AddDays(-1)) == p.TotalDays - 1 &&
                  p.ElapsedDays(DateTime.MaxValue) == p.TotalDays, "progress limited to planning span");
            Check(p.Remaining(p.End.AddSeconds(-1)) == 1 && p.Remaining(p.End) == 0 &&
                  p.Remaining(DateTime.MaxValue) == 0, "exclusive end");
            p.Start = new DateTime(2024, 1, 1);
            p.Times = 2;
            Check(p.Remaining(p.Start.AddDays(182)) == 40 && p.Remaining(p.Start.AddDays(183)) == 39,
                  "exact half of leap year");
            p = Sample(1, 3);
            p.Start = new DateTime(2023, 1, 31);
            Check(p.Cadence == "每月 3 次" && p.Lifetime == 3060 && p.Remaining(p.Start) == 720, "monthly chart");
            Check(p.Remaining(new DateTime(2023, 2, 28)) == 717 && p.Remaining(new DateTime(2023, 3, 30)) == 715 &&
                  p.Remaining(new DateTime(2023, 3, 31)) == 714, "month end recovery");
            Check(p.Remaining(new DateTime(2024, 2, 29)) == 681, "month end in leap year");
            p = Sample(2, 2);
            Check(p.Remaining(p.End.AddDays(-8)) == 3 && p.Remaining(p.End.AddDays(-7)) == 2 &&
                  p.Remaining(p.End.AddDays(-3)) == 1, "weekly rounding");
            Check(p.Lifetime == (int)Math.Ceiling((p.End - p.Start.AddYears(-65)).Days * 2.0 / 7), "weekly span");
            p = Sample(3, 1);
            p.Age = 0; p.Until = 1; p.Start = new DateTime(2024, 1, 1);
            Check(p.Lifetime == 366 && p.Remaining(p.Start) == 366 && p.Remaining(p.Start.AddDays(1)) == 365,
                  "daily including today");

            for (int i = 0; i < 4; ++i)
            {
                p = Sample(i, new[] { 365, 30, 7, 1 }[i]);
                p.Until = 150;
                int before = p.Lifetime;
                for (DateTime d = p.Start; d < p.End; d = d.AddDays(1))
                {
                    int left = p.Remaining(d);
                    if (left < 1 || left > before) throw new Exception("Non-monotone period " + i + " on " + d);
                    before = left;
                }
                Check(before > 0 && p.Remaining(p.End) == 0, "nonincreasing through target for period " + i);
            }
        }

        static void Validation()
        {
            Check(String.Join(",", VisitPlan.Names) == "妈妈,爸爸,奶奶,爷爷,外婆,外公", "stable family slots");
            Check(VisitStore.NewPerson(new VisitPlan[6], "外公") == 5, "use grandfather's original slot");
            Check(String.Join(",", VisitPlan.Units) == "每年,每月,每周,每天", "stable frequency units");
            foreach (var edit in new Action<VisitPlan>[] {
                p => p.Person = -1, p => p.Person = 6, p => p.Age = -1, p => p.Age = 150, p => p.Until = p.Age,
                p => p.Until = 151, p => p.Period = -1, p => p.Period = 4, p => p.Times = 0, p => p.Times = 366,
                p => p.Start = DateTime.MinValue, p => p.Start = DateTime.MaxValue,
                p => p.Name = "  ", p => p.Name = "小\n满", p => p.Name = new string('家', VisitPlan.NameLimit + 1) })
            {
                VisitPlan p = Sample();
                edit(p);
                Check(!String.IsNullOrWhiteSpace(p.Validate()), "invalid value rejected");
            }
            Check(Sample(1, 31).Validate() != null && Sample(2, 8).Validate() != null && Sample(3, 2).Validate() != null,
                  "frequency limits");
        }

        static void People(string data)
        {
            string file = data + ".visits";
            string saved = "ShiriVisits 2 6\r\n0|2024-02-29|65|85|0|4|妈妈\r\n-\r\n-\r\n-\r\n-\r\n5|2024-02-29|80|86|0|3|外公\r\n";
            File.WriteAllText(file, saved);
            var plans = VisitStore.Load(data);
            Check(plans[0].Name == "妈妈" && plans[5].Name == "外公" && plans[5].Times == 3, "preset names");
            Check(File.ReadAllText(file) == saved, "opening plans is read only");
            Check(VisitStore.NewPerson(plans, "外婆") == 4 && VisitStore.NewPerson(plans, "小满") == 6, "allocate preset and custom");
            Array.Resize(ref plans, 12);
            for (int i=6;i<plans.Length;i++)
            {
                var p = plans[i] = Sample();
                p.Person = i;
                p.Name = "朋友_" + i + " | 你好";
            }
            VisitStore.Save(data, plans);
            plans = VisitStore.Load(data);
            Check(plans[5].Name == "外公" && plans[11].Name == "朋友_11 | 你好", "custom names with separators");
            plans[0].Name = "阿妈";
            plans[6] = null;
            VisitStore.Save(data, plans);
            plans = VisitStore.Load(data);
            Check(plans[0].Name == "阿妈" && plans[6] == null && plans[11].Person == 11, "stable slots after rename and delete");
            Check(VisitStore.NewPerson(plans, "妈妈") == 6, "renaming a preset frees its display name");
            plans[11].Name = plans[0].Name;
            Reject<ArgumentException>(() => VisitStore.Save(data, plans), "duplicate names");
            string valid = File.ReadAllText(file);
            foreach (var text in new[]{valid.Replace("朋友_11 | 你好","阿妈"), valid.Replace("朋友_11 | 你好",""),
                valid.Replace("ShiriVisits 2 12","ShiriVisits 2 2147483647"), valid.Replace("ShiriVisits 2 12","ShiriVisits 2 11")})
            {
                File.WriteAllText(file, text);
                Reject<InvalidDataException>(() => VisitStore.Load(data), "damaged people list");
            }
        }

        static void Files(string root)
        {
            string data = Path.Combine(root, "模拟", "days.json"), file = data + ".visits";
            var plans = VisitStore.Load(data);
            Check(plans.Length == 6 && plans.All(p => p == null) && !Directory.Exists(root), "fresh read creates nothing");
            for (int i = 0; i < 6; ++i) { plans[i] = Sample(i % 4, 1 + (i % 4 == 3 ? 0 : i)); plans[i].Person = i; }
            VisitStore.Save(data, plans);
            Check(!File.Exists(data), "sidecar only");
            File.WriteAllText(data, "original");
            var loaded = VisitStore.Load(data);
            for (int i = 0; i < 6; ++i)
            {
                var a = loaded[i]; var b = plans[i];
                Check(a.Person == i && a.Start == b.Start && a.Age == b.Age && a.Until == b.Until &&
                      a.Times == b.Times && a.Period == b.Period, "slot " + i);
            }
            loaded[2] = null;
            VisitStore.Save(data, loaded);
            string valid = File.ReadAllText(file);
            Check(VisitStore.Load(data)[2] == null && VisitStore.Load(data)[5].Person == 5, "clear one");
            Reject<ArgumentException>(() => VisitStore.Save(data, new VisitPlan[5]), "missing slot");
            loaded[1].Person = 4;
            Reject<ArgumentException>(() => VisitStore.Save(data, loaded), "wrong slot");
            loaded[1].Person = 1; loaded[1].Times = 400;
            Reject<ArgumentException>(() => VisitStore.Save(data, loaded), "invalid times");
            using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None))
                Reject<IOException>(() => VisitStore.Save(data, plans), "locked sidecar");
            Check(File.ReadAllText(file) == valid, "previous version retained");
            foreach (string text in new[] { "", "ShiriVisits 2", valid.Substring(0, valid.Length / 2),
                valid + "extra", valid.Replace("2024-02-29", "2025-02-29"), valid.Replace("|65|", "|200|"), new string('x', 1025) })
            {
                File.WriteAllText(file, text);
                Reject<InvalidDataException>(() => VisitStore.Load(data), "bad data");
                Reject<InvalidDataException>(() => VisitStore.Save(data, plans), "no overwrite");
                Check(File.ReadAllText(file) == text, "damaged file retained");
            }
            Check(File.ReadAllText(data) == "original" && Directory.GetFiles(Path.GetDirectoryName(data)).Length == 2,
                "date book intact and no temporary files");
            People(data);
        }
        public static int Main()
        {
            Calendar();
            Validation();
            string root = Path.Combine(Path.GetTempPath(), "ShiriVisits-" + Guid.NewGuid().ToString("N"));
            try { Files(root); }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
            Console.WriteLine("PASS " + checks + " visit plan checks");
            return 0;
        }
    }
}
