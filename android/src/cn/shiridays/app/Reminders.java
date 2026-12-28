package cn.shiridays.app;

import android.app.*;
import android.content.*;
import java.time.*;
import java.time.format.DateTimeFormatter;
import java.util.*;

public final class Reminders extends BroadcastReceiver {
    private static final String CHANNEL = "anniversaries";

    @Override public void onReceive(Context c, Intent intent) {
        refresh(c);
        DayWidget.refresh(c);
    }

    static boolean enabled(Context c) {
        NotificationManager nm = c.getSystemService(NotificationManager.class);
        NotificationChannel ch = nm.getNotificationChannel(CHANNEL);
        return nm.areNotificationsEnabled() && (ch == null || ch.getImportance() > 0);
    }

    static void refresh(Context c) {
        Library lib = Library.get(c);
        int mins = lib.prefs.getInt("minutes",540);
        ZonedDateTime now = ZonedDateTime.now();
        LocalDate today = now.toLocalDate();
        LocalTime morning = LocalTime.of(mins/60,mins%60);
        boolean passed = !now.toLocalTime().isBefore(morning);
        boolean active = false;
        SharedPreferences notified = c.getSharedPreferences("notified",0);
        Map<Day,String> due = new LinkedHashMap<>();
        for (Day d : lib.days) {
            if (d.alert < 0) continue;
            active = true;
            if (!passed) continue;
            LocalDate target = today.plusDays(d.alert);
            String stamp = target.format(DateTimeFormatter.BASIC_ISO_DATE) + "-" + d.alert;
            if (stamp.equals(notified.getString(d.id,d.lastAlert))) continue;
            if (Library.hit(d,target).equals(target)) due.put(d,stamp);
        }

        AlarmManager am = c.getSystemService(AlarmManager.class);
        PendingIntent alarm = PendingIntent.getBroadcast(c,0,new Intent(c,Reminders.class),PendingIntent.FLAG_IMMUTABLE);
        if (!active) { am.cancel(alarm); return; }
        ZonedDateTime next = (passed ? today.plusDays(1) : today).atTime(morning).atZone(now.getZone());
        am.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, next.toInstant().toEpochMilli(), alarm);
        if (due.isEmpty() || !enabled(c)) return;

        NotificationManager nm = c.getSystemService(NotificationManager.class);
        nm.createNotificationChannel(new NotificationChannel(CHANNEL,"日子提醒",NotificationManager.IMPORTANCE_DEFAULT));
        StringBuilder message = new StringBuilder();
        int shown = 0;
        for (Day d : due.keySet()) {
            if (shown++ == 4) { message.append("\n共 ").append(due.size()).append(" 个提醒"); break; }
            if (message.length()>0) message.append('\n');
            message.append(d.title).append("  ·  ").append(Library.count(d.alert));
        }
        String id = due.size()==1 ? due.keySet().iterator().next().id : "";
        Notification n = new Notification.Builder(c,CHANNEL).setSmallIcon(R.drawable.notification)
            .setColor(0xff127665).setContentTitle("拾日  ·  今日提醒").setContentText(message)
            .setStyle(new Notification.BigTextStyle().bigText(message))
            .setContentIntent(DayWidget.link(c,id,2)).setAutoCancel(true).build();
        try {
            nm.notify(1,n);
            SharedPreferences.Editor edit = notified.edit();
            for (Map.Entry<Day,String> e : due.entrySet()) edit.putString(e.getKey().id,e.getValue());
            edit.apply();
        } catch (SecurityException ignored) { /* Permission can be revoked while scheduling. */ }
    }
}
