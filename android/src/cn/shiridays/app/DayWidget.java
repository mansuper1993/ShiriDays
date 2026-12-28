package cn.shiridays.app;

import android.app.PendingIntent;
import android.appwidget.*;
import android.content.*;
import android.os.Bundle;
import android.widget.RemoteViews;
import java.time.LocalDate;

public final class DayWidget extends AppWidgetProvider {
    static PendingIntent link(Context c, String target, int code) {
        Intent open = new Intent(c,MainActivity.class).putExtra("show",target)
                .setFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_SINGLE_TOP);
        return PendingIntent.getActivity(c,code,open,PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
    }

    static void refresh(Context c) {
        AppWidgetManager wm = AppWidgetManager.getInstance(c);
        int[] ids = wm.getAppWidgetIds(new ComponentName(c,DayWidget.class));
        if (ids.length > 0) new DayWidget().onUpdate(c,wm,ids);
    }

    @Override public void onAppWidgetOptionsChanged(Context c,AppWidgetManager wm,int id,Bundle options) {
        onUpdate(c,wm,new int[]{id});
    }

    @Override public void onUpdate(Context c,AppWidgetManager wm,int[] ids) {
        Library lib = Library.get(c);
        String target = lib.prefs.getString("widget","");
        String[] visit = target.startsWith("v:") ? Visits.widget(c,target.substring(2)) : null;
        Day day = lib.find(target);
        if (visit == null && day == null) {
            day = lib.find(lib.prefs.getString("focus",""));
            if (day == null) {
                for (Day d : lib.days) {
                    if (day == null || d.pinned) day = d;
                    if (d.pinned) break;
                }
            }
            target = day == null ? "" : day.id;
        }
        String[] lines = visit;
        if (lines == null && day == null) lines = new String[]{"拾日","添加日子",Library.stamp(LocalDate.now())};
        for (int id : ids) {
            Bundle b = wm.getAppWidgetOptions(id);
            int w = Math.max(180,b.getInt(AppWidgetManager.OPTION_APPWIDGET_MIN_WIDTH,280));
            int h = Math.max(86,b.getInt(AppWidgetManager.OPTION_APPWIDGET_MAX_HEIGHT,128));
            int height = Math.max(176,Math.min(430,720*h/w));
            RemoteViews rv = new RemoteViews(c.getPackageName(),R.layout.widget);
            rv.setImageViewBitmap(R.id.banner,Pictures.render(c,day,lines,720,height,lib.prefs.getBoolean("dark",false),false));
            rv.setContentDescription(R.id.banner,lines == null ? day.title + " " + Library.count(Library.delta(day,LocalDate.now())) : String.join(" ",lines));
            rv.setOnClickPendingIntent(R.id.widget,link(c,target,1));
            wm.updateAppWidget(id,rv);
        }
    }
}
