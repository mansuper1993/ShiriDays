package cn.shiridays.app;

import java.time.LocalDate;
import java.util.UUID;

/** Same recurrence, alert and cover codes as DayItem on the desktop. */
public final class Day implements Cloneable {
    public static final String[] CATEGORIES = {"生活", "生日", "纪念日", "节日", "工作", "学习", "旅行"};
    public static final int[] ALERTS = {-1, 0, 1, 3, 7};

    public String id = UUID.randomUUID().toString().replace("-", "");
    public String title = "", category = "生活", note = "", lastAlert = "";
    public LocalDate date = LocalDate.now();
    public int repeat, alert = -1;
    public boolean pinned;

    public String cover = "coast", styleId = "", photo = "";
    public int photoX = 50, photoY = 50, photoZoom = 100;

    // Strings and LocalDate are immutable. The editor can change the copy independently.
    public Day copy() {
        try {
            return (Day) super.clone();
        } catch (CloneNotSupportedException impossible) {
            throw new AssertionError(impossible);
        }
    }
}
