package cn.shiridays.app;

import java.time.DateTimeException;
import java.time.LocalDate;
import java.time.temporal.TemporalAdjusters;
import java.util.Base64;

/** Civil dates only. The saved recurrence codes and calendar match src/Core.cs. */
final class Dates {
    private Dates() {}

    static final LocalDate MIN = LocalDate.of(1901, 2, 19);
    static final LocalDate MAX = LocalDate.of(2099, 12, 31);
    private static final String[] FREQUENCIES = {"不重复", "每年", "每月", "每周"};
    // The desktop file format assigned 4 to lunar birthdays before adding lunar one-offs.
    private static final int[] LUNAR_CODES = {7, 4, 5, 6};

    static int repeat(boolean lunar, int frequency) {
        if (frequency < 0 || frequency > 3) throw new IllegalArgumentException("重复频率无效");
        return lunar ? LUNAR_CODES[frequency] : frequency;
    }

    static int frequency(int repeat) {
        if (repeat < 0 || repeat > 7) throw new IllegalArgumentException("重复方式无效");
        if (repeat < 4) return repeat;
        return repeat == 7 ? 0 : repeat - 3;
    }

    static String repeatName(int repeat) {
        return (repeat >= 4 ? "农历 · " : "阳历 · ") + FREQUENCIES[frequency(repeat)];
    }

    static LocalDate occurs(LocalDate start, int repeat, LocalDate today) {
        int frequency = frequency(repeat);
        if (frequency == 0 || !today.isAfter(start)) return start;
        if (frequency == 3) return today.with(TemporalAdjusters.nextOrSame(start.getDayOfWeek()));
        if (repeat >= 4) return nextLunar(start, today, frequency == 1);

        // Always clamp from the original day, so Feb 28 doesn't become a new anchor.
        if (frequency == 1) {
            LocalDate date = start.withYear(today.getYear());
            return date.isBefore(today) ? start.withYear(today.getYear() + 1) : date;
        }
        int day = start.getDayOfMonth();
        LocalDate date = today.withDayOfMonth(Math.min(day, today.lengthOfMonth()));
        if (!date.isBefore(today)) return date;
        LocalDate next = today.plusMonths(1);
        return next.withDayOfMonth(Math.min(day, next.lengthOfMonth()));
    }

    // .NET Framework 4.8 ChineseLunisolarCalendar, 1901..2100 inclusive.
    // Bits 0..3 = GetLeapMonth(year), 1-based chronological slot or 0.
    // Bit (slot + 3) = GetDaysInMonth(year, slot) - 29, including leap months.
    private static final int[] YEARS = {
        0x07520, 0x0ea50, 0x164a6, 0x064b0, 0x0a9b0, 0x15565, 0x056a0, 0x0b590, 0x17523, 0x07520, // 1901
        0x1b257, 0x0b250, 0x0a4b0, 0x14ab6, 0x02ad0, 0x056b0, 0x0b693, 0x0da90, 0x1d928, 0x0e920, // 1911
        0x0d250, 0x1a4d6, 0x0a560, 0x02b60, 0x15b55, 0x06d40, 0x0ea90, 0x1e923, 0x0e920, 0x0d267, // 1921
        0x052b0, 0x0a570, 0x12b66, 0x0b5a0, 0x06d40, 0x0ec94, 0x07490, 0x16938, 0x0a930, 0x052b0, // 1931
        0x0a5b7, 0x0aad0, 0x056a0, 0x1b555, 0x0ba40, 0x0b490, 0x1a933, 0x0a950, 0x152d8, 0x05360, // 1941
        0x0aad0, 0x15aa6, 0x05b20, 0x0da50, 0x1d4a4, 0x0d4a0, 0x0a959, 0x0a970, 0x05560, 0x0ab57, // 1951
        0x0ad50, 0x06d20, 0x0ea55, 0x0ea50, 0x064a0, 0x0c974, 0x0a9b0, 0x155a8, 0x056a0, 0x0b690, // 1961
        0x17526, 0x0b520, 0x0b250, 0x164b5, 0x0a4b0, 0x14ab9, 0x02ad0, 0x056d0, 0x0b697, 0x0da90, // 1971
        0x0d920, 0x1d255, 0x0d250, 0x1a4db, 0x0a560, 0x02b60, 0x05b57, 0x06d50, 0x0ea90, 0x1e926, // 1981
        0x0e920, 0x0d260, 0x0a564, 0x0a570, 0x14d69, 0x035a0, 0x06d50, 0x16c96, 0x07490, 0x06930, // 1991
        0x152b5, 0x052b0, 0x0a5b0, 0x155a3, 0x056a0, 0x1b558, 0x0ba40, 0x0b490, 0x1a936, 0x0a950, // 2001
        0x052d0, 0x0aad5, 0x0ab50, 0x15aaa, 0x05d20, 0x0da50, 0x1d4a7, 0x0d4a0, 0x0c950, 0x152e5, // 2011
        0x05560, 0x0ab50, 0x15b23, 0x06d20, 0x0ea57, 0x07250, 0x064b0, 0x0c976, 0x0cab0, 0x055a0, // 2021
        0x0ad64, 0x0b690, 0x1752c, 0x0b520, 0x0b250, 0x1a4b7, 0x0a4b0, 0x04ab0, 0x055b6, 0x05ad0, // 2031
        0x0b6a0, 0x1b523, 0x0d920, 0x1d258, 0x0d250, 0x0a550, 0x14ad6, 0x04b60, 0x05b50, 0x0daa4, // 2041
        0x0ec90, 0x1e929, 0x0e920, 0x0d260, 0x0a567, 0x0a570, 0x04d60, 0x06d55, 0x07550, 0x07490, // 2051
        0x0e934, 0x06930, 0x152b8, 0x052b0, 0x0a5b0, 0x155a6, 0x056a0, 0x0b650, 0x174a5, 0x0b4a0, // 2061
        0x1a959, 0x0a950, 0x052d0, 0x0aad7, 0x0ab50, 0x05aa0, 0x0ba55, 0x0da50, 0x0d4a0, 0x1c954, // 2071
        0x0c960, 0x194e8, 0x05560, 0x0ab50, 0x15b26, 0x06d20, 0x0ea50, 0x0e4a5, 0x064b0, 0x0c979, // 2081
        0x04ab0, 0x055b0, 0x0ad67, 0x0b6a0, 0x07520, 0x17255, 0x0b250, 0x0a8b0, 0x149b3, 0x04ab0, // 2091
    };
    private static final int FIRST_YEAR = 1901;
    private static final int LAST_YEAR = FIRST_YEAR + YEARS.length - 1;
    private static final LocalDate[] NEW_YEAR = new LocalDate[YEARS.length + 1];
    static {
        NEW_YEAR[0] = MIN;
        for (int i = 0; i < YEARS.length; i++) {
            int months = (YEARS[i] & 15) == 0 ? 12 : 13;
            NEW_YEAR[i + 1] = NEW_YEAR[i].plusDays(29 * months + Integer.bitCount(YEARS[i] >>> 4));
        }
    }

    static LocalDate springFestival(int year) {
        if (year < FIRST_YEAR || year > LAST_YEAR) throw new DateTimeException("超出农历范围");
        return NEW_YEAR[year - FIRST_YEAR];
    }

    private static int leapSlot(int year) {
        return YEARS[year - FIRST_YEAR] & 15;
    }

    private static int length(int year, int slot) {
        return 29 + ((YEARS[year - FIRST_YEAR] >>> (slot + 3)) & 1);
    }

    private static boolean hasLunar(LocalDate date) {
        return !date.isBefore(MIN) && date.isBefore(NEW_YEAR[YEARS.length]);
    }

    private static final String[] MONTHS = {
        "正", "二", "三", "四", "五", "六", "七", "八", "九", "十", "冬", "腊"
    };
    private static final String[] DAYS = {
        "初一", "初二", "初三", "初四", "初五", "初六", "初七", "初八", "初九", "初十",
        "十一", "十二", "十三", "十四", "十五", "十六", "十七", "十八", "十九", "二十",
        "廿一", "廿二", "廿三", "廿四", "廿五", "廿六", "廿七", "廿八", "廿九", "三十"
    };

    private static final class Lunar {
        final int year, slot, month, day;
        final boolean leap;

        Lunar(LocalDate date) {
            if (!hasLunar(date)) throw new DateTimeException("超出农历范围");
            int y = Math.min(LAST_YEAR, date.getYear());
            year = date.isBefore(springFestival(y)) ? y - 1 : y;
            int offset = (int) (date.toEpochDay() - springFestival(year).toEpochDay());
            int s = 1;
            while (offset >= length(year, s)) offset -= length(year, s++);
            slot = s;
            int extra = leapSlot(year);
            leap = slot == extra;
            month = extra > 0 && slot >= extra ? slot - 1 : slot;
            day = offset + 1;
        }

        String monthName() {
            return (leap ? "闰" : "") + MONTHS[month - 1] + "月";
        }

        int slotIn(int targetYear) {
            int extra = leapSlot(targetYear);
            // A leap birthday falls in the regular month unless that exact month repeats.
            if ((extra > 0 && extra <= month) || (leap && extra == month + 1)) return month + 1;
            return month;
        }
    }

    private static LocalDate nextLunar(LocalDate start, LocalDate today, boolean annual) {
        Lunar anchor = new Lunar(start);
        Lunar now = new Lunar(today);
        for (int y = now.year; y <= LAST_YEAR; y++) {
            int first = annual ? anchor.slotIn(y) : (y == now.year ? now.slot : 1);
            int last = annual ? first : (leapSlot(y) == 0 ? 12 : 13);
            LocalDate month = springFestival(y);
            for (int s = 1; s < first; s++) month = month.plusDays(length(y, s));
            for (int s = first; s <= last; s++) {
                int size = length(y, s);
                LocalDate date = month.plusDays(Math.min(size, anchor.day) - 1);
                if (!date.isBefore(today)) return date;
                month = month.plusDays(size);
            }
        }
        throw new DateTimeException("下一次日期超出农历范围");
    }

    static String lunar(LocalDate date) {
        if (!hasLunar(date)) return "";
        Lunar l = new Lunar(date);
        return l.year + "年" + l.monthName() + DAYS[l.day - 1];
    }

    static String label(LocalDate date) {
        if (!hasLunar(date)) return "";
        Lunar l = new Lunar(date);
        if (!l.leap) {
            switch (l.month * 100 + l.day) {
                case 101: return "春节";
                case 115: return "元宵节";
                case 505: return "端午节";
                case 707: return "七夕";
                case 815: return "中秋节";
                case 909: return "重阳节";
                case 1208: return "腊八节";
            }
        }
        if (l.year < LAST_YEAR && date.plusDays(1).equals(springFestival(l.year + 1))) return "除夕";
        switch (date.getMonthValue() * 100 + date.getDayOfMonth()) {
            case 101: return "元旦";
            case 214: return "情人节";
            case 308: return "妇女节";
            case 501: return "劳动节";
            case 601: return "儿童节";
            case 910: return "教师节";
            case 1001: return "国庆节";
            case 1225: return "圣诞节";
        }
        if (date.getYear() <= 2099) {
            int term = (date.getMonthValue() - 1) * 2 + (date.getDayOfMonth() > 15 ? 1 : 0);
            int offsets = OFFSETS[(date.getYear() - FIRST_YEAR) * 6 + term / 4];
            if (date.getDayOfMonth() == EARLIEST[term] + ((offsets >>> (term % 4 * 2)) & 3)) {
                return TERMS[term];
            }
        }
        return l.day == 1 ? l.monthName() : DAYS[l.day - 1];
    }

    // Same UTC+08:00 term dates as src/SolarTerms.cs. See that file for the generation recipe.
    private static final String[] TERMS = {
        "小寒", "大寒", "立春", "雨水", "惊蛰", "春分", "清明", "谷雨", "立夏", "小满", "芒种", "夏至",
        "小暑", "大暑", "立秋", "处暑", "白露", "秋分", "寒露", "霜降", "立冬", "小雪", "大雪", "冬至"
    };
    private static final int[] EARLIEST = {
        4, 19, 3, 18, 4, 19, 4, 19, 4, 20, 4, 20,
        6, 22, 6, 22, 6, 22, 7, 22, 6, 21, 6, 21
    };
    private static final byte[] OFFSETS = Base64.getDecoder().decode(
        "Wpqqpqpqaqq6qqqqqq+7uquqq1qmZaZaWpqqpqpqaqqqqqqqqq+7uquqq1qmZaZaWpqqpqpqaqqqqqqq" +
        "qq+7uquqq1qmZaZWVpqqpqZqWpqqqqqqqq66qquqqlqmZZZWVpqmpqZqWpqqqqpqqq66qquqqlqmZZZW" +
        "VlqmpqZaWpqqqqpqaqq6qquqqlqmZZZWVlqmpqZaWpqqpqpqaqq6qquqqlqmZVZVVlqmZaZaWpqqpqpq" +
        "aqq6qqqqqlpmZVZVVlqmZaZaWpqqpqpqaqqqqqqqqlpmZVZVVlqmZaZaWpqqpqpqaqqqqqqqqlpmZVZV" +
        "VlqmZaZaWpqqpqpqaqqqqqqqqlplZVZVVlqmZZZWVpqqpqZqWpqqqqqqqlllVVZVVVqmZZZWVlqmpqZq" +
        "WpqqqqqqqlllVVZVVVqmZZZWVlqmpqZaWpqqpqpqqlVlVVZVVVqmZZZWVlqmZaZaWpqqpqpqalVlVVVV" +
        "VVpmZVZVVlqmZaZaWpqqpqpqalVlVVVVVVpmZVZVVlqmZaZaWpqqpqpqalVVVVVVVVpmZVZVVlqmZaZa" +
        "WpqqpqpqalVVVVVVVVplZVZVVlqmZaZaWpqqpqZqakVVVVVVVVplVVZVVlqmZZZaVpqmpqZqakVVVVVV" +
        "VVplVVZVVlqmZZZWVlqmpqZqWkVVUVVVVVllVVZVVVqmZZZWVlqmpaZaWkVVUVUVVVVlVVVVVVpmZZZW" +
        "VlqmZaZaWkVVUVUVFVVlVVVVVVpmZVZVVlqmZaZaWkVVUVUVFVVVVVVVVVpmZVZVVlqmZaZaWkVVUVUV" +
        "FVVVVVVVVVpmZVZVVlqmZaZaWkVVUVUVFVVVVVVVVVplVVZVVlqmZaZaWkVVUVEVFUVVVVVVVVplVVZV" +
        "VlqmZZZaWkVRUVEVFUVVUVVVVVplVVZVVlqmZZZWVgVRUVEVBUVVUVVVVVllVVZVVVpmZZZWVgVREFEV" +
        "BUVVUVUVVVVlVVVVVVpmZZZWVgVREFEFBUVVUVUVFVVVVVVVVVpmZVZVVgVREFEFBUVVUVUVFVVVVVVV" +
        "VVpmZVZVVgVREFEFBUVVUVUVFVVVVVVVVVplVVZVVgVREFEFBUVVUVUVFVVVVVVVVVplVVZVVgVREFEF" +
        "BUVRUVEVFUVVVVVVVVplVVZVVgVREEEFBQVRUVEVFUVVUVVVVVplVVZVVgUREEEBAQVREFEVBUVVUVVV" +
        "VVVlVVVVVQUREEEBAQVREFEVBUVVUVVVVVVVVVVVVQUREEEBAQVREFEFBUVVUVUVVVVVVVVVVQUREAEA" +
        "AQVREFEFBUVVUVUVFVVVVVVVVQUREAEAAQVREFEFBUVVUVUVFVVVVVVVVQUQAAEAAQVREFEFBUVRUVEV" +
        "FVVVVVVVVQUQAAEAAQVREEEFBUVRUVEVFUVVUVVVVQUQAAEAAQVREEEFBQVRUFEVFUVVUVVVVQUQAAEA" +
        "AQUREEEBBQVREFEVBUVVUVVVVQAQAAAAAAUREEEBAQVREFEVBUVVUVVVVQAAAAAAAAUREEEBAQVREFEF" +
        "BUVVUVUVVQAAAAAAAAUREAEAAQVREFEFBUVVUVUVFQAAAAAAAAURAAEAAQVREFEFBUVVUVUV");
}
