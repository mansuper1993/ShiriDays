using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Shiri
{
    internal sealed class VisitPlan
    {
        // The first six IDs are reserved for these on-demand presets.
        internal static readonly string[] Names = { "妈妈", "爸爸", "奶奶", "爷爷", "外婆", "外公" };
        internal const int NameLimit = 20;
        internal static readonly string[] Units = { "每年", "每月", "每周", "每天" };
        static readonly int[] Limits = { 365, 30, 7, 1 };
        public int Person { get; set; }
        private string name;
        internal string Name
        {
            get { return name ?? (Person >= 0 && Person < Names.Length ? Names[Person] : null); }
            set { name = value; }
        }
        public int Age { get; set; }
        public int Until { get; set; }
        public int Period { get; set; }
        public int Times { get; set; }
        DateTime start;
        public DateTime Start
        {
            get { return start; }
            set { start = DateTime.SpecifyKind(value.Date, DateTimeKind.Unspecified); }
        }

        internal DateTime End { get { return Start.AddYears(Until - Age); } }
        internal string Cadence { get { return Units[Period] + " " + Times + " 次"; } }
        // Time progress covers the full age span, independently of visit frequency.
        private DateTime Origin { get { return Start.AddYears(-Age); } }
        internal int TotalDays { get { return (End - Origin).Days; } }
        internal int ElapsedDays(DateTime date)
        {
            return Math.Max(0, Math.Min(TotalDays, (date.Date - Origin).Days));
        }

        internal string Validate()
        {
            if (Person < 0 || String.IsNullOrWhiteSpace(Name)) return "请填写姓名或称呼。";
            if (Name.Length > NameLimit || Name.Trim() != Name) return "称呼请控制在 " + NameLimit + " 个字以内。";
            foreach (char c in Name)
                if (Char.IsControl(c) || c == '\u2028' || c == '\u2029') return "称呼请写在一行内。";
            if (Age < 0 || Age > 149) return "当前年龄请填 0 到 149 之间的整数。";
            if (Until <= Age || Until > 150) return "规划年龄需要大于当前年龄，且不超过 150 岁。";
            if (Period < 0 || Period >= Units.Length) return "请选择见面频率。";
            if (Times < 1 || Times > Limits[Period])
                return Period == 3 ? "每天按见面 1 次计算。" :
                    Units[Period] + "的见面次数请填 1 到 " + Limits[Period] + " 之间的整数。";
            if (Start == DateTime.MinValue || Start.Year <= Age || Start.Year + Until - Age > 9999)
                return "请检查起算日期和规划年龄。";
            return null;
        }

        internal int CurrentAge(DateTime today)
        {
            if (today.Date <= Start) return Age;
            int years = today.Year - Start.Year;
            return Age + years - (Start.AddYears(years) > today.Date ? 1 : 0);
        }

        // The whole chart is an equivalent span at the chosen rate, not a log of past visits.
        internal int Lifetime
        {
            get
            {
                if (Period < 2) return Until * (Period == 0 ? 1 : 12) * Times;
                return ByDays(Origin);
            }
        }

        int ByDays(DateTime from)
        {
            int days = (End - from).Days;
            return Period == 2 ? (days * Times + 6) / 7 : days;
        }

        internal int Remaining(DateTime today)
        {
            DateTime from = today.Date < Start ? Start : today.Date;
            if (from >= End) return 0;
            if (Period >= 2) return ByDays(from);

            // Anchor each boundary to the original day, including Feb 29 and month ends.
            int step = Period == 0 ? 12 : 1;
            int elapsed = ((from.Year - Start.Year) * 12 + from.Month - Start.Month) / step;
            if (Start.AddMonths(elapsed * step) > from) --elapsed;
            DateTime first = Start.AddMonths(elapsed * step);
            DateTime next = Start.AddMonths((elapsed + 1) * step);
            int periods = (Until - Age) * (12 / step) - elapsed;
            // Subtract completed fractions rounded down to round remaining visits up exactly.
            return periods * Times - (from - first).Days * Times / (next - first).Days;
        }
    }

    internal static class VisitStore
    {
        const string Header = "ShiriVisits 2 ";
        const int MaxBytes = 1024 * 1024;
        static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        static InvalidDataException InvalidFile()
        {
            return new InvalidDataException("见面计划文件格式异常或版本不兼容，已保留原文件。");
        }

        static int Number(string text)
        {
            int value;
            if (!Int32.TryParse(text, NumberStyles.None, Invariant, out value)) throw InvalidFile();
            return value;
        }

        // Keep the selected widget card stable when someone is renamed.
        internal static int NewPerson(VisitPlan[] plans, string name)
        {
            int preset = Array.IndexOf(VisitPlan.Names, name);
            if (preset >= 0 && plans[preset] == null) return preset;
            int slot = Array.IndexOf(plans, null, VisitPlan.Names.Length);
            return slot < 0 ? plans.Length : slot;
        }

        internal static VisitPlan[] Load(string dataFile)
        {
            var plans = new VisitPlan[VisitPlan.Names.Length];
            string path = dataFile + ".visits";
            try
            {
                using (var file = File.OpenRead(path))
                using (var reader = new StreamReader(file, Utf8, false))
                {
                    if (file.Length > MaxBytes) throw InvalidFile();
                    string header = reader.ReadLine();
                    if (header == null || !header.StartsWith(Header, StringComparison.Ordinal)) throw InvalidFile();
                    int count = Number(header.Substring(Header.Length));
                    if (count < plans.Length || count > file.Length) throw InvalidFile();
                    plans = new VisitPlan[count];
                    var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < plans.Length; ++i)
                    {
                        string line = reader.ReadLine();
                        if (line == "-") continue;
                        if (line == null) throw InvalidFile();
                        // The last field is the entire name, including any literal separator.
                        string[] fields = line.Split(new[] { '|' }, 7);
                        DateTime date;
                        if (fields.Length != 7 || Number(fields[0]) != i ||
                            !DateTime.TryParseExact(fields[1], "yyyy-MM-dd", Invariant, DateTimeStyles.None, out date))
                            throw InvalidFile();
                        plans[i] = new VisitPlan { Person = i, Name = fields[6],
                            Start = date, Age = Number(fields[2]),
                            Until = Number(fields[3]), Period = Number(fields[4]), Times = Number(fields[5]) };
                        if (plans[i].Validate() != null || !names.Add(plans[i].Name)) throw InvalidFile();
                    }
                    if (reader.ReadLine() != null) throw InvalidFile();
                }
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            catch (DecoderFallbackException) { throw InvalidFile(); }
            return plans;
        }

        internal static void Save(string dataFile, VisitPlan[] plans)
        {
            if (plans == null || plans.Length < VisitPlan.Names.Length)
                throw new ArgumentException("见面计划的人物列表不完整。");
            var lines = new StringBuilder(Header).AppendLine(plans.Length.ToString(Invariant));
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < plans.Length; ++i)
            {
                VisitPlan plan = plans[i];
                if (plan == null) { lines.AppendLine("-"); continue; }
                if (plan.Person != i) throw new ArgumentException("人物与见面计划不匹配。");
                string error = plan.Validate();
                if (error != null) throw new ArgumentException(error);
                if (!names.Add(plan.Name)) throw new ArgumentException("已有相同称呼，请换一个称呼。");
                lines.AppendFormat(Invariant, "{0}|{1:yyyy-MM-dd}|{2}|{3}|{4}|{5}|{6}",
                    i, plan.Start, plan.Age, plan.Until, plan.Period, plan.Times, plan.Name).AppendLine();
            }
            byte[] bytes = Utf8.GetBytes(lines.ToString());
            if (bytes.Length > MaxBytes) throw new ArgumentException("见面计划文件过大。");
            // Never replace a damaged file (or a newer format) with an empty fallback.
            Load(dataFile);
            CoverStore.SafeWrite(dataFile + ".visits", s => s.Write(bytes, 0, bytes.Length));
        }
    }
}
