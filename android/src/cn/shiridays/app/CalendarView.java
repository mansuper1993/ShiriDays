package cn.shiridays.app;

import android.app.*;
import android.text.InputType;
import android.view.*;
import android.widget.*;
import java.time.*;
import java.util.*;
import java.util.function.Consumer;

import static android.view.ViewGroup.LayoutParams.*;

final class CalendarView {
    final MainActivity a;
    private LocalDate selected, max;
    private final Consumer<LocalDate> callback;
    private final LinearLayout box;
    private AlertDialog dialog;
    private final boolean picker;

    CalendarView(MainActivity activity,LinearLayout parent,LocalDate date,LocalDate limit,Consumer<LocalDate> onPick) {
        a=activity; max=limit; selected=clamp(date); callback=onPick;
        picker=parent==null;
        box=a.panel(); a.pad(box,picker?8:9,10);
        if (picker) {
            ScrollView scroll=new ScrollView(a);
            scroll.addView(box);
            dialog=a.dialog().setView(scroll).create();
            dialog.show();
            dialog.getWindow().setLayout(Math.min(a.dp(460),a.getResources().getDisplayMetrics().widthPixels-a.dp(12)),WRAP_CONTENT);
        } else parent.addView(box);
        draw();
    }
    private LocalDate clamp(LocalDate d) { return d.isBefore(Dates.MIN)?Dates.MIN:d.isAfter(max)?max:d; }
    private void jump(LocalDate d) {
        selected=clamp(d);
        if (picker) draw(); else callback.accept(selected);
    }

    private void jumpMonth() {
        LinearLayout group=a.row(); a.pad(group,22,10);
        EditText year=a.field("年份",String.valueOf(selected.getYear()));
        EditText month=a.field("月份",String.valueOf(selected.getMonthValue()));
        year.setInputType(InputType.TYPE_CLASS_NUMBER); month.setInputType(InputType.TYPE_CLASS_NUMBER);
        group.addView(year,a.fill()); group.addView(a.text(" 年   ",16,a.ink,false),WRAP_CONTENT,WRAP_CONTENT);
        group.addView(month,a.fill()); group.addView(a.text(" 月",16,a.ink,false),WRAP_CONTENT,WRAP_CONTENT);
        AlertDialog ad=a.dialog().setTitle("跳转年月").setView(group).setPositiveButton("跳转",null).setNegativeButton("取消",null).show();
        year.selectAll();
        ad.getButton(-1).setOnClickListener(v -> {
            try {
                YearMonth ym=YearMonth.of(Integer.parseInt(year.getText().toString()),Integer.parseInt(month.getText().toString()));
                if (ym.atEndOfMonth().isBefore(Dates.MIN) || ym.atDay(1).isAfter(max)) throw new IllegalArgumentException();
                ad.dismiss();
                jump(ym.atDay(Math.min(selected.getDayOfMonth(),ym.lengthOfMonth())));
            } catch (RuntimeException e) { a.toast("请输入有效的年月"); }
        });
    }

    private void manual() {
        EditText date=a.field("yyyy-MM-dd",selected.toString());
        date.setInputType(InputType.TYPE_CLASS_DATETIME | InputType.TYPE_DATETIME_VARIATION_DATE);
        LinearLayout p=a.col(); a.pad(p,22,10); p.addView(date);
        a.gap(p,6); p.addView(a.text(Dates.MIN+" 至 "+max,13,a.muted,false));
        AlertDialog d=a.dialog().setTitle("输入公历日期").setView(p).setPositiveButton("确定",null).setNegativeButton("取消",null).show();
        date.selectAll();
        d.getButton(-1).setOnClickListener(v -> {
            try {
                String s=date.getText().toString().trim().replace('/','-').replace('.','-');
                if (s.matches("[0-9]{8}")) s=s.substring(0,4)+"-"+s.substring(4,6)+"-"+s.substring(6);
                LocalDate value=LocalDate.parse(s);
                if (!value.equals(clamp(value))) throw new IllegalArgumentException();
                d.dismiss(); dialog.dismiss(); callback.accept(value);
            } catch(RuntimeException e) {date.setError("请按 yyyy-MM-dd 输入范围内的有效日期");}
        });
    }
    private TextView centered(String s,int sp,int color,boolean bold) {
        TextView t=a.single(s,sp,color,bold); t.setGravity(Gravity.CENTER); return t;
    }
    private void draw() {
        box.removeAllViews();
        LocalDate now=LocalDate.now(), first=selected.withDayOfMonth(1);
        LinearLayout header=a.row();
        header.addView(a.icon("back","上个月",a.accent,20,()->jump(selected.minusMonths(1))),a.dp(42),a.dp(42));
        TextView stamp=centered(first.getYear()+" 年 "+first.getMonthValue()+" 月  ▾",17,a.ink,true);
        stamp.setMinHeight(a.dp(42)); a.touch(stamp,this::jumpMonth);
        header.addView(stamp,a.fill());
        header.addView(a.icon("next","下个月",a.accent,20,()->jump(selected.plusMonths(1))),a.dp(42),a.dp(42));
        box.addView(header); a.gap(box,4);
        LinearLayout week=a.row();
        for(int i=0;i<7;i++) week.addView(centered("一二三四五六日".substring(i,i+1),13,i>=5?a.accent:a.muted,false),a.fill());
        box.addView(week); a.gap(box,7);
        int skip=first.getDayOfWeek().getValue()-1, weeks=(skip+first.lengthOfMonth()+6)/7;
        LocalDate start=first.minusDays(skip), end=start.plusDays(weeks*7-1);
        Set<LocalDate> marks=new HashSet<>();
        if (!picker) for (Day day:a.lib.days) {
            LocalDate cursor=clamp(start);
            while (!cursor.isAfter(end) && !cursor.isAfter(max)) {
                LocalDate hit=Library.hit(day,cursor);
                if(hit.isBefore(cursor) || hit.isAfter(end)) break;
                marks.add(hit); cursor=hit.plusDays(1);
            }
        }
        for(int r=0;r<weeks;r++) {
            LinearLayout weekRow=a.row();
            for(int k=0;k<7;k++) {
                LocalDate d=start.plusDays(r*7+k);
                boolean valid=d.equals(clamp(d)), on=d.equals(selected), today=d.equals(now);
                LinearLayout cell=a.col(); cell.setGravity(Gravity.CENTER);
                if (valid) {
                    String label=Dates.label(d);
                    boolean special=!Dates.lunar(d).endsWith(label);
                    int num=on?0xffffffff:today?a.accent:a.ink;
                    int sub=on?0xffffffff:special?a.accent:a.muted;
                    cell.addView(centered(String.valueOf(d.getDayOfMonth()),16,num,on||today));
                    TextView lunar=centered(label,11,sub,special);
                    lunar.setAutoSizeTextTypeUniformWithConfiguration(8,11,1,android.util.TypedValue.COMPLEX_UNIT_SP);
                    cell.addView(lunar,MATCH_PARENT,a.dp(17));
                    if(!picker) {
                        View dot=new View(a);
                        if(marks.contains(d)) dot.setBackground(a.shape(on?0xffffffff:0xffe88347,3,false));
                        cell.addView(dot,a.dp(5),a.dp(5));
                    }
                    if (on||today) cell.setBackground(a.shape(on?a.primary:a.soft,11,false));
                    else if(d.getMonthValue()!=first.getMonthValue()) cell.setAlpha(.45f);
                    cell.setContentDescription(d+" 农历"+Dates.lunar(d)+(marks.contains(d)?" 有日子":""));
                    cell.setSelected(on);
                    a.touch(cell,()->jump(d));
                }
                weekRow.addView(cell,new LinearLayout.LayoutParams(0,a.dp(picker?48:54),1));
            }
            box.addView(weekRow);
        }
        if (picker) {
            a.gap(box,10);
            box.addView(centered(selected+"  ·  农历"+Dates.lunar(selected),14,a.accent,true));
            a.gap(box,12);
            LinearLayout controls=a.row();
            controls.addView(a.button("输入",false,this::manual),a.fill()); a.gap(controls,6);
            controls.addView(a.button("今天",false,()->jump(now)),a.fill()); a.gap(controls,6);
            if (!now.plusDays(1).isAfter(max)) {
                controls.addView(a.button("明天",false,()->jump(now.plusDays(1))),a.fill()); a.gap(controls,6);
            }
            controls.addView(a.button("确定",true,()->{ dialog.dismiss(); callback.accept(selected); }),a.fill());
            box.addView(controls);
        }
    }
}
