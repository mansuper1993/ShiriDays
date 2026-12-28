package cn.shiridays.app;

import java.time.LocalDate;
import java.time.temporal.ChronoUnit;
import java.util.Locale;

/** Local dates and whole-day estimates, matching the Windows VisitPlan. */
final class VisitPlan {
    static final String[] NAMES = {"妈妈", "爸爸", "奶奶", "爷爷", "外婆", "外公"};
    static final String[] UNITS = {"每年", "每月", "每周", "每天"};
    private static final int[] LIMITS = {365, 30, 7, 1};

    final String id, name;
    final LocalDate start, end;
    final int age, until, period, times;
    private final LocalDate origin;

    VisitPlan(String id, String name, LocalDate start, int age, int until, int period, int times) {
        if (id.isEmpty() || name.trim().isEmpty() || name.matches("[\\p{Z}\\s]+"))
            throw new IllegalArgumentException("请填写姓名或称呼。");
        if (name.length() > 20 || !name.equals(name.trim()) || name.matches("(?s).*[\\p{Cc}\\p{Zl}\\p{Zp}].*"))
            throw new IllegalArgumentException("请用一行填写称呼，最多 20 个字。");
        if (age < 0 || age > 149) throw new IllegalArgumentException("当前年龄请填 0 至 149 岁。");
        if (until <= age || until > 150) throw new IllegalArgumentException("规划年龄须大于当前年龄，最多 150 岁。");
        if (period < 0 || period >= UNITS.length) throw new IllegalArgumentException("请选择见面频率。");
        if (times < 1 || times > LIMITS[period])
            throw new IllegalArgumentException(period == 3 ? "每天按见面 1 次计算。" :
                    UNITS[period] + "的见面次数请填 1 至 " + LIMITS[period] + " 之间的整数。");
        if (start.getYear() <= age || start.getYear() + until - age > 9999)
            throw new IllegalArgumentException("请检查起算日期和规划年龄。");
        this.id = id;
        this.name = name;
        this.start = start;
        this.age = age;
        this.until = until;
        this.period = period;
        this.times = times;
        origin = start.minusYears(age);
        end = start.plusYears(until - age);
    }

    // Editing the frequency or the name must not move the original deadline.
    VisitPlan edit(LocalDate today, String who, int current, int target, int unit, int count) {
        if (current > 149 || target <= current)
            throw new IllegalArgumentException("规划年龄须大于当前年龄，最多 150 岁。");
        boolean keep = current == currentAge(today);
        return new VisitPlan(id, who, keep ? start : today, keep ? age : current, target, unit, count);
    }

    String cadence() {
        return UNITS[period] + " " + times + " 次";
    }

    int currentAge(LocalDate today) {
        if (!today.isAfter(start)) return age;
        int years = today.getYear() - start.getYear();
        return age + years - (start.plusYears(years).isAfter(today) ? 1 : 0);
    }

    double progress(LocalDate today) {
        if (!today.isAfter(origin)) return 0;
        if (!today.isBefore(end)) return 1;
        return (double) days(origin, today) / days(origin, end);
    }

    String percent(LocalDate today) {
        double ratio = progress(today);
        return String.format(Locale.ROOT, "%.1f%%", ratio >= 1 ? 100 : Math.min(99.9, ratio * 100));
    }

    int lifetime() {
        if (period < 2) return until * (period == 0 ? 1 : 12) * times;
        return byDays(origin);
    }

    private static int days(LocalDate a, LocalDate b) {
        return (int) ChronoUnit.DAYS.between(a, b);
    }

    private int byDays(LocalDate from) {
        int days = days(from, end);
        return period == 2 ? (days * times + 6) / 7 : days;
    }

    int remaining(LocalDate today) {
        LocalDate from = today.isBefore(start) ? start : today;
        if (!from.isBefore(end)) return 0;
        if (period >= 2) return byDays(from);

        // Recompute both boundaries from start to recover the 31st and leap days.
        int step = period == 0 ? 12 : 1;
        int months = (from.getYear() - start.getYear()) * 12 + from.getMonthValue() - start.getMonthValue();
        int elapsed = months / step;
        if (start.plusMonths(elapsed * step).isAfter(from)) --elapsed;
        LocalDate first = start.plusMonths(elapsed * step);
        LocalDate next = start.plusMonths((elapsed + 1) * step);
        int periods = (until - age) * (12 / step) - elapsed;
        return periods * times - days(first, from) * times / days(first, next);
    }

    int nextYear(LocalDate today) {
        return remaining(today) - remaining(today.plusYears(1));
    }
}
