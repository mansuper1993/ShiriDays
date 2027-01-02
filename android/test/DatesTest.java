package cn.shiridays.app;

import java.io.BufferedReader;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Paths;
import java.time.LocalDate;

/** Run on a plain JVM. VerifyDates.ps1 also compares against the desktop app. */
public final class DatesTest {
    private static int checks;

    private static void equal(Object expected, Object actual, String name) {
        if (!expected.equals(actual)) {
            throw new AssertionError(name + " expected " + expected + ", got " + actual);
        }
        checks++;
    }

    private static void next(int code, String anchor, String today, String expected) {
        equal(LocalDate.parse(expected), Dates.occurs(LocalDate.parse(anchor), code, LocalDate.parse(today)),
              anchor + " on " + today + " repeat " + code);
    }

    private static void progress(long passed, long total, String expected, String perceived) {
        double actual = TimeProgress.actual(passed, total);
        equal(expected, TimeProgress.format(actual), "actual progress at day " + passed);
        equal(perceived, TimeProgress.format(TimeProgress.perceived(actual)), "perceived progress at day " + passed);
    }

    private static void compareDesktop(String file) throws Exception {
        LocalDate date = Dates.MIN;
        try (BufferedReader input = Files.newBufferedReader(Paths.get(file), StandardCharsets.UTF_8)) {
            String line;
            while ((line = input.readLine()) != null) {
                String[] fields = line.split("\t");
                equal(date.toString(), fields[0], "date sequence");
                equal(fields[1], Dates.lunar(date), fields[0]);
                equal(fields[2], Dates.label(date), fields[0]);
                if (!date.isAfter(Dates.MAX)) {
                    for (int code = 0; code < 8; code++) next(code, fields[3], fields[0], fields[4 + code]);
                }
                date = date.plusDays(1);
            }
        }
        equal(LocalDate.of(2101, 1, 29), date, "full lunar range");
    }

    public static void main(String[] args) throws Exception {
        progress(0, 29220, "0.0%", "0.0%");
        progress(609, 8400, "7.3%", "26.9%");
        progress(7305, 29220, "25.0%", "50.0%");
        progress(14610, 29220, "50.0%", "70.7%");
        progress(21915, 29220, "75.0%", "86.6%");
        progress(29219, 29220, "99.9%", "99.9%");
        progress(29220, 29220, "100.0%", "100.0%");
        progress(29221, 29220, "100.0%", "100.0%");
        equal(100.0, TimeProgress.actual(29221, 29220), "overdue progress bar capped");

        int[] codes = {0, 1, 2, 3, 7, 4, 5, 6};
        for (int i = 0; i < codes.length; i++) {
            equal(codes[i], Dates.repeat(i >= 4, i % 4), "wire code");
            equal(i % 4, Dates.frequency(codes[i]), "frequency");
            next(i, "2030-12-31", "2026-12-31", "2030-12-31");
            next(i, "2026-12-31", "2026-12-31", "2026-12-31");
        }
        equal("农历 · 每年", Dates.repeatName(4), "lunar schedule");
        equal("", Dates.lunar(Dates.MIN.minusDays(1)), "below range");
        equal("1901年正月初一", Dates.lunar(Dates.MIN), "minimum date");
        equal("2099年冬月二十", Dates.lunar(Dates.MAX), "maximum event date");
        equal("2100年腊月廿九", Dates.lunar(LocalDate.of(2101, 1, 28)), "last lunar date");
        equal("", Dates.lunar(LocalDate.of(2101, 1, 29)), "above range");
        equal("2025年闰六月初一", Dates.lunar(LocalDate.of(2025, 7, 25)), "leap month");
        equal("2025年腊月廿九", Dates.lunar(LocalDate.of(2026, 2, 16)), "lunar year");
        equal(LocalDate.of(2026, 2, 17), Dates.springFestival(2026), "Spring Festival");
        equal("除夕", Dates.label(LocalDate.of(2026, 2, 16)), "New Year's Eve");
        equal("中秋节", Dates.label(LocalDate.of(2025, 10, 6)), "festival");
        equal("冬至", Dates.label(LocalDate.of(2026, 12, 22)), "solar term");
        next(0, "2025-01-01", "2026-01-01", "2025-01-01");
        next(1, "2024-02-29", "2025-02-28", "2025-02-28");
        next(1, "2024-02-29", "2027-03-01", "2028-02-29");
        next(2, "2020-01-31", "2028-02-01", "2028-02-29");
        next(2, "2020-01-31", "2027-03-01", "2027-03-31");
        next(3, "2026-12-26", "2027-01-03", "2027-01-09");
        next(4, "2025-01-29", "2026-02-18", "2027-02-06");
        next(4, "2024-02-09", "2025-01-01", "2025-01-28");
        next(4, "2023-03-22", "2024-02-10", "2024-03-10");
        next(5, "2025-06-25", "2025-06-26", "2025-07-25");
        next(5, "2025-07-24", "2025-07-25", "2025-08-22");
        next(5, "2025-07-24", "2025-08-23", "2025-09-21");
        next(5, "2025-06-25", "2099-12-31", "2100-01-10");
        next(6, "2025-07-25", "2025-07-26", "2025-08-01");
        next(7, "2025-07-25", "2025-07-26", "2025-07-25");
        for (int year = 2024; year <= 2099; year++) {
            LocalDate start = LocalDate.of(2023, 3, 22);
            LocalDate date = Dates.occurs(start, 4, LocalDate.of(year, 1, 1));
            equal(year + "年" + (year == 2042 || year == 2099 ? "闰" : "") + "二月初一",
                  Dates.lunar(date), "leap birthday");
            equal(date, Dates.occurs(start, 4, date), "inclusive recurrence");
            equal(true, Dates.occurs(start, 4, date.plusDays(1)).isAfter(date), "next year");
        }
        if (args.length > 0) compareDesktop(args[0]);
        System.out.println("PASS " + checks + " date checks");
    }
}
