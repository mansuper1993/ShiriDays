package cn.shiridays.app;

import android.graphics.*;
import android.view.*;
import android.view.inputmethod.EditorInfo;
import android.widget.*;
import java.text.Collator;
import java.time.LocalDate;
import java.util.*;

import static android.view.ViewGroup.LayoutParams.*;

final class DaysView {
    final MainActivity a;
    LocalDate selection = LocalDate.now();
    private String query = "";
    private int filter;
    private static final String[] FILTERS = {"全部","已置顶","倒数日","已过去"};
    private static final String[] SORT = {"日期远近","最近添加","名称排序"};
    private static final int[] TINT = {0xff267c69,0xffbc5d2b,0xffc33e66,0xffc97511,0xff537db1,0xff7960a4,0xff33818c};

    DaysView(MainActivity activity) { a=activity; }

    void search() {
        LinearLayout p=a.col(); a.pad(p,22,10);
        EditText field=a.field("输入标题、分类或备注",query);
        field.setImeOptions(EditorInfo.IME_ACTION_SEARCH);
        p.addView(field);
        android.app.AlertDialog dialog=a.dialog().setTitle("搜索日子").setView(p)
            .setPositiveButton("搜索",(d,i)->{query=field.getText().toString().trim();filter=0;home();})
            .setNegativeButton("取消",null).create();
        dialog.getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_STATE_ALWAYS_VISIBLE);
        dialog.show(); field.requestFocus(); field.selectAll();
        field.setOnEditorActionListener((v,key,e)->{dialog.getButton(-1).performClick();return true;});
    }

    boolean clear() {
        if (filter==0 && query.isEmpty()) return false;
        filter=0; query=""; home(); return true;
    }

    private boolean matches(Day d,int delta) {
        if (!query.isEmpty() && !(d.title+" "+d.category+" "+d.note).toLowerCase(Locale.ROOT).contains(query.toLowerCase(Locale.ROOT))) return false;
        switch(filter) {
            case 0:return true;
            case 1:return d.pinned;
            case 2:return delta>=0;
            case 3:return delta<0;
            default:return Day.CATEGORIES[filter-4].equals(d.category);
        }
    }

    private void create() {
        Day d=new Day(); d.pinned=filter==1;
        if(filter>=4) {
            d.category=Day.CATEGORIES[filter-4];
            d.repeat=Editor.defaultRepeat(d.category);
        }
        a.edit(d,false);
    }

    void home() {
        LinearLayout body=a.page("拾日","＋ 新建",this::create);
        LocalDate today=LocalDate.now();
        int sort=a.lib.prefs.getInt("sort",0);
        List<Day> days=new ArrayList<>();
        Map<Day,Integer> diff=new HashMap<>();
        for(Day d:a.lib.days) {
            int n=Library.delta(d,today);
            if(matches(d,n)) { days.add(d); diff.put(d,n); }
        }
        if(sort==1) Collections.reverse(days);
        Collator names=Collator.getInstance(Locale.CHINA);
        days.sort((x,y)->{
            int c=Boolean.compare(y.pinned,x.pinned);
            if(c!=0||sort==1) return c;
            if(sort==0) c=Integer.compare(Math.abs(diff.get(x)),Math.abs(diff.get(y)));
            return c==0 ? names.compare(x.title,y.title) : c;
        });
        if(!query.isEmpty()) {
            LinearLayout search=a.row(); search.setBackground(a.shape(a.soft,12,false));
            a.pad(search,12,0); search.addView(a.single("搜索  ·  "+query,15,a.accent,true),a.fill());
            search.addView(a.icon("close","清除搜索",a.accent,19,()->{query="";home();}),a.dp(42),a.dp(42));
            body.addView(search); a.gap(body,10);
        }
        if(!days.isEmpty()) {
            Day focus=a.lib.find(a.lib.prefs.getString("focus",""));
            Day picked=days.contains(focus)?focus:days.get(0);
            Pictures.Banner hero=new Pictures.Banner(a,picked,a.dark);
            a.touch(hero,()->a.detail(picked)); body.addView(hero,MATCH_PARENT,a.dp(164));
            a.gap(body,12);
        }
        LinearLayout filters=a.row();
        for(int i=0;i<5;i++) {
            int index=i;
            boolean on=i==4?filter>=4:filter==i;
            String label=i==4?(filter>=4?Day.CATEGORIES[filter-4]:"分类")+" ▾":FILTERS[i];
            TextView t=a.single(label,14,on?a.accent:a.muted,on);
            t.setGravity(Gravity.CENTER);
            if(on)t.setBackground(a.shape(a.soft,12,false));
            a.touch(t,()->{
                if(index==4) a.choose("按分类查看",Day.CATEGORIES,filter-4,k->{filter=k+4;home();});
                else {filter=index;home();}
            });
            filters.addView(t,new LinearLayout.LayoutParams(0,a.dp(40),i==4?1.1f:1));
        }
        body.addView(filters); a.gap(body,5);
        LinearLayout title=a.row();
        String caption=filter>=4?Day.CATEGORIES[filter-4]:filter==0?"全部日子":FILTERS[filter];
        title.addView(a.text(caption,17,a.ink,true),WRAP_CONTENT,WRAP_CONTENT); a.gap(title,8);
        title.addView(a.text(String.valueOf(days.size()),14,a.muted,false),a.fill());
        LinearLayout sortButton=a.row();
        sortButton.addView(new Glyph(a,"sort",a.muted,17),a.dp(19),a.dp(19));
        a.gap(sortButton,5); sortButton.addView(a.text(SORT[sort],13,a.muted,false),WRAP_CONTENT,WRAP_CONTENT);
        a.touch(sortButton,()->a.choose("排序方式",SORT,sort,k->{a.lib.prefs.edit().putInt("sort",k).apply();home();}));
        title.addView(sortButton,WRAP_CONTENT,a.dp(44)); body.addView(title);
        if(days.isEmpty()) {
            LinearLayout empty=a.panel(); a.pad(empty,20,26);
            empty.addView(a.text(a.lib.days.isEmpty()?"记下第一个重要的日子":"这里暂时没有日子",17,a.ink,true));
            a.gap(empty,16);
            empty.addView(a.button(a.lib.days.isEmpty()?"新建日子":"查看全部日子",true,()->{if(!clear())create();}));
            body.addView(empty);
        } else list(body,days,null);
        a.gap(body,14);
        LinearLayout meter=a.panel(); a.pad(meter,16,13);
        LinearLayout labels=a.row();
        double frac=(today.getDayOfYear()-1.0)/today.lengthOfYear();
        labels.addView(a.text("今年进度",14,a.ink,true),a.fill());
        labels.addView(a.text(String.format(Locale.ROOT,"%.1f%%",100*frac),15,a.accent,true),WRAP_CONTENT,WRAP_CONTENT);
        labels.addView(new Glyph(a,"next",a.muted,16),a.dp(21),a.dp(21)); meter.addView(labels); a.gap(meter,9);
        LinearLayout rail=a.row(); rail.setBackground(a.shape(a.line,4,false)); rail.setWeightSum(1);
        View done=new View(a); done.setBackground(a.shape(a.accent,4,false));
        rail.addView(done,new LinearLayout.LayoutParams(0,a.dp(5),(float)frac)); meter.addView(rail);
        a.touch(meter,a::progress); body.addView(meter);
    }

    void month() {
        LinearLayout body=a.page("月历","回到今天",()->{selection=LocalDate.now();month();});
        new CalendarView(a,body,selection,Dates.MAX,date->{selection=date;month();});
        a.gap(body,16);
        LinearLayout line=a.row();
        LinearLayout left=a.col();
        left.addView(a.text(Library.stamp(selection),16,a.ink,true)); a.gap(left,4);
        left.addView(a.text("农历"+Dates.lunar(selection),13,a.muted,false));
        line.addView(left,a.fill());
        line.addView(a.button("＋ 当天新建",true,()->a.createDate(selection)),WRAP_CONTENT,WRAP_CONTENT);
        body.addView(line); a.gap(body,12);
        List<Day> found=new ArrayList<>();
        for(Day d:a.lib.days) if(Library.hit(d,selection).equals(selection)) found.add(d);
        if(found.isEmpty()) {
            LinearLayout empty=a.panel(); empty.addView(a.text("这一天还没有安排",15,a.muted,false)); body.addView(empty);
        } else list(body,found,selection);
    }

    private void list(LinearLayout parent,List<Day> days,LocalDate occurrence) {
        LinearLayout lines=a.panel(); a.pad(lines,0,2); parent.addView(lines);
        append(lines,days,occurrence,0);
    }

    private void append(LinearLayout lines,List<Day> days,LocalDate occurrence,int start) {
        int end=Math.min(days.size(),start+50);
        LocalDate today=LocalDate.now();
        for (int i=start;i<end;i++) {
            Day d=days.get(i);
            if(i>0) {
                View separator=new View(a); separator.setBackgroundColor(a.line);
                LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(MATCH_PARENT,Math.max(1,a.dp(1)));
                lp.leftMargin=a.dp(61); lp.rightMargin=a.dp(14); lines.addView(separator,lp);
            }
            LinearLayout row=a.row(); row.setPadding(a.dp(13),a.dp(9),0,a.dp(9));
            int color=TINT[Math.max(0,Arrays.asList(Day.CATEGORIES).indexOf(d.category))];
            Glyph icon=new Glyph(a,d.category,a.dark?(color|0xff808080):color,21);
            icon.setBackground(a.shape((color & 0xffffff) | (a.dark?0x47000000:0x1b000000),12,false));
            row.addView(icon,a.dp(38),a.dp(38)); a.gap(row,10);
            LinearLayout info=a.col(); info.addView(a.single(d.title,16,a.ink,true)); a.gap(info,5);
            LocalDate date=occurrence==null ? Library.hit(d,today):occurrence;
            String caption=d.repeat>=4?"农历"+Dates.lunar(date):date.toString().replace('-','.');
            if(Dates.frequency(d.repeat)>0) caption+=" · "+Editor.FREQUENCIES[Dates.frequency(d.repeat)];
            info.addView(a.single(caption,12,a.muted,false)); row.addView(info,a.fill());
            int n=(int)(date.toEpochDay()-today.toEpochDay());
            a.gap(row,5);
            if(n==0) row.addView(a.text("今天",16,a.accent,true),WRAP_CONTENT,WRAP_CONTENT);
            else {
                TextView number=a.text(Math.abs(n)+" 天",n>9999||n< -9999?16:19,n<0?a.danger:a.accent,true);
                LinearLayout value=a.col(); value.setGravity(Gravity.END);
                value.addView(a.text(n<0?"已过":"还有",11,a.muted,false),WRAP_CONTENT,WRAP_CONTENT);
                value.addView(number,WRAP_CONTENT,WRAP_CONTENT); row.addView(value,WRAP_CONTENT,WRAP_CONTENT);
            }
            row.addView(a.icon(d.pinned?"pinned":"pin",(d.pinned?"取消置顶":"置顶")+d.title,d.pinned?a.accent:a.muted,18,
                    ()->{if(a.togglePin(d)) a.selectTab(a.tab);}),a.dp(43),a.dp(50));
            a.touch(row,()->a.detail(d)); lines.addView(row);
        }
        if(end<days.size()) {
            lines.addView(a.button("查看更多",false,()->{
                lines.removeViewAt(lines.getChildCount()-1);
                append(lines,days,occurrence,end);
            }));
        }
    }
}
