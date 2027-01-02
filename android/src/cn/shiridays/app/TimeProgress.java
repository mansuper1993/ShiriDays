package cn.shiridays.app;

import java.util.Locale;

/** Unrounded percentages (0..100) based on completed calendar days. */
final class TimeProgress {
    private TimeProgress() {}

    static double actual(long passed, long total) {
        return Math.max(0, Math.min(100, 100.0 * passed / total));
    }

    // Each successive year contributes less to the estimated subjective duration.
    static double perceived(double actual) {
        return 100 * Math.sqrt(actual / 100);
    }

    static String format(double percent) {
        double value = percent >= 100 ? 100 : Math.min(99.9, percent);
        return String.format(Locale.ROOT, "%.1f%%", value);
    }
}
