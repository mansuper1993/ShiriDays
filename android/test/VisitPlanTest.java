package cn.shiridays.app;

import java.time.LocalDate;

/** Runs on a stock JVM. Includes the desktop leap-day and end-of-month cases. */
public final class VisitPlanTest {
    private static int checks;
    private static final LocalDate LEAP = LocalDate.of(2024, 2, 29);

    private static VisitPlan sample(int period, int times) {
        return new VisitPlan("1", "外婆", LEAP, 65, 85, period, times);
    }

    private static void check(boolean result, String label) {
        if (!result) throw new AssertionError(label);
        checks++;
    }

    private static void reject(Runnable operation) {
        try {
            operation.run();
        } catch (IllegalArgumentException expected) {
            checks++;
            return;
        }
        throw new AssertionError("Expected an invalid plan");
    }

    public static void main(String[] args) {
        VisitPlan annual = sample(0, 4);
        check(annual.end.equals(LocalDate.of(2044, 2, 29)), "end");
        check(annual.lifetime() == 340 && annual.cadence().equals("每年 4 次"), "annual chart");
        check(annual.remaining(LEAP.minusDays(1)) == 80, "future start");
        check(annual.remaining(LEAP.plusYears(1)) == 76, "annual");
        check(annual.currentAge(LEAP.plusYears(1).minusDays(1)) == 65 &&
              annual.currentAge(LEAP.plusYears(1)) == 66, "non-leap age");
        check(annual.currentAge(LEAP.plusYears(4).minusDays(1)) == 68 &&
              annual.currentAge(LEAP.plusYears(4)) == 69, "leap age");
        check(annual.nextYear(LEAP) == 4 && annual.nextYear(annual.end.minusDays(1)) == 1, "next year");
        check(annual.remaining(annual.end.minusDays(1)) == 1 && annual.remaining(annual.end) == 0, "boundary");
        check(annual.percent(annual.end.minusDays(1)).equals("99.9%") &&
              annual.percent(annual.end).equals("100.0%"), "no premature rounding");
        LocalDate later = LEAP.plusYears(2).plusDays(45);
        VisitPlan revised = annual.edit(later, "姥姥", 67, 85, 1, 1);
        check(revised.start.equals(LEAP) && revised.end.equals(annual.end) && revised.id.equals(annual.id),
                "rename and change frequency keep original deadline and widget");
        check(annual.edit(later, "外婆", 69, 85, 1, 1).start.equals(later), "age resets start");
        VisitPlan monthly = new VisitPlan("1", "外婆", LocalDate.of(2023, 1, 31), 65, 85, 1, 3);
        check(monthly.remaining(LocalDate.of(2023, 2, 28)) == 717 &&
              monthly.remaining(LocalDate.of(2023, 3, 30)) == 715 &&
              monthly.remaining(LocalDate.of(2023, 3, 31)) == 714 &&
              monthly.remaining(LEAP) == 681, "month end");
        VisitPlan weekly = sample(2, 2);
        check(weekly.remaining(weekly.end.minusDays(8)) == 3 &&
              weekly.remaining(weekly.end.minusDays(7)) == 2 &&
              weekly.remaining(weekly.end.minusDays(3)) == 1, "weekly");
        LocalDate first = LocalDate.of(2024, 1, 1);
        VisitPlan daily = new VisitPlan("2", "爸爸", first, 0, 1, 3, 1);
        check(daily.lifetime() == 366 && daily.remaining(first.plusDays(1)) == 365, "daily");
        VisitPlan half = new VisitPlan("3", "妈妈", first, 65, 85, 0, 2);
        check(half.remaining(first.plusDays(182)) == 40 && half.remaining(first.plusDays(183)) == 39, "half leap year");
        int[] limits = {365, 30, 7, 1};
        for (int i = 0; i < limits.length; ++i) {
            VisitPlan plan = new VisitPlan("4", "小满", LEAP, 0, 150, i, limits[i]);
            int previous = plan.lifetime();
            for (LocalDate day = LEAP; day.isBefore(plan.end); day = day.plusDays(1)) {
                int left = plan.remaining(day);
                check(left > 0 && left <= previous, "monotonic countdown");
                previous = left;
            }
            check(plan.remaining(plan.end) == 0, "expiry");
            int unit = i;
            reject(() -> sample(unit, limits[unit] + 1));
        }
        reject(() -> sample(0, 0));
        reject(() -> sample(-1, 1));
        reject(() -> sample(4, 1));
        reject(() -> annual.edit(annual.end, "姥姥", 85, 85, 0, 1));
        reject(() -> annual.edit(LEAP, "外婆", 65, 151, 0, 2));
        reject(() -> annual.edit(LEAP, "外婆", -1, 151, 0, 2));
        for (String name : new String[]{"", "　", "a\nb", "小满 ", "123456789012345678901"})
            reject(() -> annual.edit(LEAP, name, 65, 85, 0, 1));
        System.out.println("PASS " + checks + " visit plan checks");
    }
}
