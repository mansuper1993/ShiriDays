package cn.shiridays.app;

import android.app.*;
import android.appwidget.AppWidgetManager;
import android.content.*;
import android.content.pm.PackageManager;
import android.graphics.*;
import android.os.*;
import android.provider.Settings;
import android.view.*;
import android.widget.*;
import java.io.IOException;
import java.time.*;
import java.time.temporal.TemporalAdjusters;
import java.util.*;
import java.util.function.Consumer;

import static android.view.ViewGroup.LayoutParams.*;

public final class MainActivity extends Screen {
    Library lib;
    Editor editor;
    private Documents docs;
    private Visits visits;
    private DaysView list;
    private TimeTools timeline;
    private String detailId;
    private boolean tool;
    private LocalDate today;
    private final Handler handler=new Handler(Looper.getMainLooper());
    private final Runnable midnight=()->{checkDay();scheduleCheck();};

    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        lib=Library.get(this); palette(lib.prefs.getBoolean("dark",false));
        today=LocalDate.now();
        docs=new Documents(this); docs.restoreState(state);
        visits=new Visits(this); list=new DaysView(this);
        if(lib.error!=null) {
            dialog().setTitle("无法打开拾日").setMessage(lib.error).setCancelable(false)
                .setPositiveButton("关闭",(d,i)->finish()).show();
            return;
        }
        if(state==null) open(getIntent());
        else {
            list.selection=LocalDate.parse(state.getString("selected",today.toString()));
            tab=state.getInt("tab",0); detailId=state.getString("detail");
            if(tab==2) visits.restoreState(state);
            if(state.containsKey("draft")) {
                editor=Editor.restored(this,state); editor.show();
            } else if(lib.find(detailId)!=null) detail(lib.find(detailId));
            else if(tab!=2) selectTab(tab);
        }
        if(lib.recovered) dialog().setTitle("已载入上次备份")
            .setMessage("当前日子库无法读取，现显示上一次保存的内容。再次保存时会另存原文件。")
            .setPositiveButton("知道了",null).show();
        lib.discardUnusedPhotos(editor==null?"":editor.d.photo);
    }

    private void open(Intent intent) {
        String key=intent.getStringExtra("show");
        if(key!=null && key.startsWith("v:")) {tab=2; visits.open(key.substring(2));}
        else if(lib.find(key)!=null) {tab=0;detail(lib.find(key));}
        else selectTab(0);
    }
    @Override protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        if(editor==null && !visits.isEditing() && lib.error==null && intent.hasExtra("show")) {
            tool=false; timeline=null; detailId=null; open(intent);
        }
    }
    @Override protected void onSaveInstanceState(Bundle out) {
        super.onSaveInstanceState(out);
        out.putInt("tab",tab);out.putString("selected",list.selection.toString());out.putString("detail",detailId);
        docs.saveState(out);
        if(tab==2) visits.saveState(out);
        if(editor!=null) editor.state(out);
    }
    @Override protected void onDestroy() { docs.close(); super.onDestroy(); }
    @Override protected void onResume() {
        super.onResume();
        if (lib.error!=null) return;
        checkDay(); scheduleCheck(); Reminders.refresh(this); DayWidget.refresh(this);
    }
    @Override protected void onPause() { handler.removeCallbacks(midnight); super.onPause(); }
    private void scheduleCheck() {
        handler.removeCallbacks(midnight);
        long until=today.plusDays(1).atStartOfDay(ZoneId.systemDefault()).toInstant().toEpochMilli()-System.currentTimeMillis();
        handler.postDelayed(midnight,Math.max(1000,Math.min(until+300,60000)));
    }
    private void checkDay() {
        LocalDate now=LocalDate.now();
        if(today.equals(now)) return;
        if(list.selection.equals(today)) list.selection=now;
        today=now;
        DayWidget.refresh(this);
        if(timeline!=null) timeline.refreshProgress();
        if(editor!=null || tool) return;
        if(detailId!=null && lib.find(detailId)!=null) detail(lib.find(detailId));
        else if(tab==2) visits.resume();
        else selectTab(tab);
    }

    @Override public void onBackPressed() {
        if(editor!=null) {editor.back();return;}
        if(detailId!=null || tool) { selectTab(tab); return; }
        if(tab==2 && visits.back()) return;
        if(tab!=0) {selectTab(0);return;}
        if(!list.clear()) super.onBackPressed();
    }
    @Override void selectTab(int index) {
        tab=index; tool=false; timeline=null; detailId=null;
        switch(index) {
            case 1: list.month();break;
            case 2: visits.show();break;
            case 3: more();break;
            default: list.home();
        }
    }
    @Override void search() {list.search();}
    void pickDate(LocalDate selected, LocalDate max, Consumer<LocalDate> callback) {
        new CalendarView(this,null,selected,max,callback);
    }
    void progress() {tool=true;timeline=new TimeTools(this);timeline.progress();}
    void calculator() {tool=true;new TimeTools(this).calculator();}
    void edit(Day d,boolean existing) {editor=new Editor(this,d,existing);editor.show();}
    void createDate(LocalDate date) {
        Day d=new Day();d.date=date;edit(d,false);
    }
    void appointment(String name) {
        Day d=new Day();d.title="和"+name+"见面";d.date=LocalDate.now().with(TemporalAdjusters.next(DayOfWeek.SATURDAY));
        d.alert=1;d.cover="dusk";edit(d,false);
    }
    void finishEdit(Day saved) {
        editor=null;
        if(saved!=null) {
            if(tab==1) list.selection=saved.date;
            if(tab!=1)tab=0;
            tool=false;detail(saved);
            if(saved.alert>=0) askPermission();
        } else if(detailId!=null && lib.find(detailId)!=null) detail(lib.find(detailId));
        else if(tab==2) visits.resume();
        else if(tool) calculator();
        else selectTab(tab);
    }

    boolean commit(List<Day> days) {
        try { lib.save(days); }
        catch(IOException e) {
            dialog().setTitle("未能保存日子").setMessage(e.getMessage()).setPositiveButton("知道了",null).show();
            return false;
        }
        Reminders.refresh(this); DayWidget.refresh(this);
        return true;
    }
    void focus(Day d,Day old) {
        if(d.pinned && (old==null || !old.pinned)) lib.prefs.edit().putString("focus",d.id).apply();
        if(!d.pinned && d.id.equals(lib.prefs.getString("focus",""))) lib.prefs.edit().remove("focus").apply();
        DayWidget.refresh(this);
    }
    boolean togglePin(Day item) {
        Day changed=item.copy();changed.pinned=!item.pinned;
        List<Day> next=new ArrayList<>(lib.days);next.set(next.indexOf(item),changed);
        if(!commit(next)) return false;
        focus(changed,item);return true;
    }
    void savePng(Bitmap b,String name) {docs.savePng(b,name);}
    void afterImport() {
        list=new DaysView(this); selectTab(0);
        for(Day d:lib.days) if(d.alert>=0) {askPermission();break;}
    }
    @Override protected void onActivityResult(int request,int code,Intent data) {
        super.onActivityResult(request,code,data);
        if(request==Editor.PHOTO) {
            if(code==RESULT_OK && data!=null && data.getData()!=null && "content".equals(data.getData().getScheme()) && editor!=null)
                editor.photo(data.getData());
        } else docs.result(request,code,data);
    }

    private void askPermission() {
        if(Build.VERSION.SDK_INT>=33 && checkSelfPermission(android.Manifest.permission.POST_NOTIFICATIONS)!=PackageManager.PERMISSION_GRANTED)
            requestPermissions(new String[]{android.Manifest.permission.POST_NOTIFICATIONS},12);
        else if(!Reminders.enabled(this)) toast("系统通知已关闭，可在「更多」开启");
    }
    @Override public void onRequestPermissionsResult(int request,String[] p,int[] r) {
        super.onRequestPermissionsResult(request,p,r);
        if(request==12 && r.length>0 && r[0]==PackageManager.PERMISSION_GRANTED) Reminders.refresh(this);
        else if(request==12) toast("未获通知权限，日子已保留");
    }
    String timeText() {
        int n=lib.prefs.getInt("minutes",540);
        return String.format(Locale.ROOT,"%02d:%02d",n/60,n%60);
    }
    void visitsChanged() {DayWidget.refresh(this);}
    void setVisitWidget(String id) {widget("v:"+id);}
    private void widget(String id) {
        lib.prefs.edit().putString("widget",id).apply(); DayWidget.refresh(this);
        AppWidgetManager m=AppWidgetManager.getInstance(this);
        ComponentName component=new ComponentName(this,DayWidget.class);
        if(m.getAppWidgetIds(component).length>0) {toast("桌面小组件已更新");return;}
        if(m.isRequestPinAppWidgetSupported() && m.requestPinAppWidget(component,null,null)) return;
        toast("已选好内容，请长按手机桌面，添加「拾日」小组件");
    }

    private void info(LinearLayout panel,String label,String value) {
        LinearLayout row=row();pad(row,0,9);row.addView(text(label,14,muted,false),dp(75),WRAP_CONTENT);
        row.addView(text(value,15,ink,false),fill());panel.addView(row);
    }
    void detail(Day d) {
        detailId=d.id;
        LinearLayout body=subpage("日子详情","编辑",()->edit(d,true));
        body.addView(new Pictures.Banner(this,d,dark),MATCH_PARENT,dp(174));gap(body,14);
        LinearLayout card=panel();card.addView(text(d.title,21,ink,true));gap(card,9);rule(card);
        info(card,"分类",d.category+(d.pinned?"  ·  已置顶":""));
        info(card,"基准日",Library.stamp(d.date)+"\n农历"+Dates.lunar(d.date));
        info(card,"重复",Dates.repeatName(d.repeat));
        LocalDate hit=Library.hit(d,LocalDate.now());
        if(!hit.equals(d.date))info(card,"下一次",Library.stamp(hit)+"\n农历"+Dates.lunar(hit));
        info(card,"提醒",Library.reminder(d.alert)+(d.alert<0?"":"  "+timeText()));
        if(!d.note.isEmpty()) {rule(card);gap(card,10);TextView note=text(d.note,15,muted,false);note.setTextIsSelectable(true);card.addView(note);}
        body.addView(card);gap(body,14);
        LinearLayout pair=row();
        pair.addView(button(d.pinned?"取消置顶":"置顶此日",false,()->{if(togglePin(d)) detail(lib.find(d.id));}),fill());gap(pair,10);
        pair.addView(button("设为小组件",false,()->widget(d.id)),fill());body.addView(pair);gap(body,10);
        body.addView(button("存图",true,()->savePng(Pictures.render(this,d,null,1800,1000,dark,true),d.title+"-"+LocalDate.now()+".png")));
        gap(body,14);
        TextView del=button("删除日子",false,()->confirm("删除「"+d.title+"」？",d.category+"  ·  "+Library.stamp(d.date)+"\n删除后将从日子列表移除。",()->{
            List<Day> next=new ArrayList<>(lib.days); next.remove(d);
            if(commit(next)) {getSharedPreferences("notified",0).edit().remove(d.id).apply();selectTab(tab);}
        }));
        del.setTextColor(danger);del.setBackground(null);body.addView(del);
    }

    private void item(LinearLayout box,String label,String value,Runnable action) {
        if(box.getChildCount()>0)rule(box);
        LinearLayout r=row();r.setMinimumHeight(dp(55));r.addView(text(label,16,ink,false),fill());
        if(value!=null) r.addView(text(value,14,muted,false),WRAP_CONTENT,WRAP_CONTENT);
        gap(r,5);r.addView(new Glyph(this,"next",muted,16),dp(18),dp(24));touch(r,action);box.addView(r);
    }
    private LinearLayout group(LinearLayout body,String caption) {
        if(body.getChildCount()>0)gap(body,18);
        body.addView(text(caption,14,muted,true));gap(body,7);
        LinearLayout box=panel();pad(box,16,2);body.addView(box);return box;
    }
    private void more() {
        LinearLayout body=page("更多",null,null);
        LinearLayout tools=group(body,"时间工具");
        item(tools,"时光进度","年 · 月 · 人生",this::progress);
        item(tools,"日期计算","推算 · 间隔",this::calculator);
        LinearLayout prefs=group(body,"偏好设置");
        item(prefs,"深色模式",dark?"开启":"关闭",()->{
            lib.prefs.edit().putBoolean("dark",!dark).apply();palette(!dark);DayWidget.refresh(this);more();
        });
        item(prefs,"每日提醒时间",timeText(),()->{
            int minutes=lib.prefs.getInt("minutes",540);
            new TimePickerDialog(this,dark?android.R.style.Theme_Material_Dialog_Alert:android.R.style.Theme_Material_Light_Dialog_Alert,
                (picker,h,m)->{lib.prefs.edit().putInt("minutes",h*60+m).apply();Reminders.refresh(this);more();},
                minutes/60,minutes%60,true).show();
        });
        item(prefs,"系统通知","管理权限",()->{
            try {startActivity(new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(Settings.EXTRA_APP_PACKAGE,getPackageName()));}
            catch(ActivityNotFoundException e){askPermission();}
        });
        item(prefs,"桌面小组件","使用说明",()->dialog().setTitle("将日子放在桌面")
            .setMessage("在日子或见面计划的详情中点「设为小组件」。如果系统没有提示添加，请长按手机桌面的空白处，在小组件列表中找到「拾日」。所有拾日小组件共用当前选择。")
            .setPositiveButton("知道了",null).show());
        LinearLayout data=group(body,"备份与迁移");
        item(data,"导入日子",".shiri / JSON",docs::restore);
        item(data,"导出含照片备份",".shiri",()->docs.export(true));
        item(data,"只导出日子","JSON",()->docs.export(false));
        gap(body,10);
        body.addView(text("导入按记录 ID 合并，已有日子保持不变。备份未加密，含备注，.shiri 还含完整照片副本。见面计划和本机设置单独保存。",13,muted,false));
        gap(body,18); TextView footer=text("拾日   1.5.1   ·   Android",13,muted,false);footer.setGravity(Gravity.CENTER);body.addView(footer);
    }
}
