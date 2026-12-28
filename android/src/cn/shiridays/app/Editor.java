package cn.shiridays.app;

import android.app.AlertDialog;
import android.content.*;
import android.graphics.Color;
import android.net.Uri;
import android.os.Bundle;
import android.text.*;
import android.view.*;
import android.widget.*;
import java.io.File;
import java.time.LocalDate;
import java.util.*;
import java.util.function.IntConsumer;

import static android.view.ViewGroup.LayoutParams.*;

final class Editor {
    static final int PHOTO=70;
    static final String[] MODES={"阳历","农历"}, FREQUENCIES={"不重复","每年","每月","每周"};
    final MainActivity a;
    final Day d;
    final boolean existing;
    boolean manual;
    private TextView category,calendar,frequency,date,lunar,alert,next;
    private LinearLayout cover,controls;
    private Pictures.Banner preview;
    private EditText name;
    private boolean dirty;

    static int defaultRepeat(String category) {
        return category.equals("生日")||category.equals("节日")||category.equals("纪念日")?1:0;
    }

    Editor(MainActivity activity,Day draft,boolean editing) {
        a=activity; d=draft.copy(); existing=editing; manual=editing;
    }

    void show() {
        LinearLayout page=a.subpage(existing?"编辑日子":"新建日子","保存",this::save);
        preview=new Pictures.Banner(a,d,a.dark);
        page.addView(preview,MATCH_PARENT,a.dp(142)); a.gap(page,12);
        LinearLayout basic=a.panel();
        name=a.field("日子名称",d.title);
        name.setFilters(new InputFilter[]{new InputFilter.LengthFilter(120)});
        a.observe(name,s->{d.title=s; dirty=true; preview.invalidate();});
        basic.addView(name); a.gap(basic,6);
        category=option(basic,"分类",()->a.choose("分类",Day.CATEGORIES,Arrays.asList(Day.CATEGORIES).indexOf(d.category),i->{
            d.category=Day.CATEGORIES[i]; if(!manual) d.repeat=Dates.repeat(d.repeat>=4,defaultRepeat(d.category)); change();
        }));
        a.rule(basic);
        LinearLayout dateLine=a.row();
        LinearLayout labels=a.col();
        date=a.text("",16,a.ink,true); lunar=a.text("",13,a.muted,false);
        labels.addView(date); a.gap(labels,4); labels.addView(lunar);
        dateLine.addView(labels,a.fill()); dateLine.addView(new Glyph(a,"月历",a.accent,22),a.dp(38),a.dp(46));
        a.pad(dateLine,0,8);
        a.touch(dateLine,()->a.pickDate(d.date,Dates.MAX,value->{d.date=value;change();})); basic.addView(dateLine);
        a.rule(basic); a.gap(basic,8);
        LinearLayout repeat=a.row();
        repeat.addView(a.text("重复",15,a.ink,true),a.dp(58),WRAP_CONTENT);
        calendar=a.button("",false,()->a.choose("历法",MODES,d.repeat>=4?1:0,k->{d.repeat=Dates.repeat(k==1,Dates.frequency(d.repeat));change();}));
        frequency=a.button("",false,()->a.choose("重复频率",FREQUENCIES,Dates.frequency(d.repeat),k->{manual=true;d.repeat=Dates.repeat(d.repeat>=4,k);change();}));
        repeat.addView(calendar,a.fill()); a.gap(repeat,9); repeat.addView(frequency,a.fill()); basic.addView(repeat);
        next=a.text("",13,a.accent,false); a.pad(next,0,6); basic.addView(next); a.gap(basic,5);
        a.rule(basic);
        String[] reminders=new String[Day.ALERTS.length];
        for(int i=0;i<reminders.length;i++) reminders[i]=Library.reminder(Day.ALERTS[i]);
        alert=option(basic,"提醒",()->a.choose("提醒时间",reminders,Arrays.binarySearch(Day.ALERTS,d.alert),k->{d.alert=Day.ALERTS[k];change();}));
        a.rule(basic);
        Switch pinned=new Switch(a); pinned.setText("置顶"); pinned.setTextSize(15); pinned.setTextColor(a.ink);
        pinned.setMinHeight(a.dp(46)); pinned.setChecked(d.pinned);
        pinned.setOnCheckedChangeListener((v,on)->{d.pinned=on;dirty=true;});
        basic.addView(pinned); page.addView(basic); a.gap(page,12);
        LinearLayout art=a.panel();
        art.addView(a.text("封面",16,a.ink,true)); a.gap(art,8);
        cover=a.col(); art.addView(cover); controls=a.col(); art.addView(controls);
        covers(); page.addView(art); a.gap(page,12);
        LinearLayout p=a.panel(); p.addView(a.text("备注",16,a.ink,true)); a.gap(p,8);
        EditText note=a.field("想记下的话（选填）",d.note);
        note.setSingleLine(false); note.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_FLAG_MULTI_LINE);
        note.setMinLines(3); note.setGravity(Gravity.TOP); note.setFilters(new InputFilter[]{new InputFilter.LengthFilter(4000)});
        a.observe(note,s->{d.note=s;dirty=true;}); p.addView(note); page.addView(p);
        a.gap(page,16); page.addView(a.button("保存日子",true,this::save));
        refresh();
    }

    private TextView option(LinearLayout p,String label,Runnable click) {
        LinearLayout line=a.row();
        line.addView(a.text(label,15,a.ink,true),a.fill());
        TextView val=a.text("",15,a.accent,false);
        line.addView(val,WRAP_CONTENT,a.dp(48)); a.touch(line,click); p.addView(line); return val;
    }

    private void change() { dirty=true; refresh(); }
    private void refresh() {
        category.setText(d.category+"  ▾");
        date.setText(Library.stamp(d.date)); lunar.setText("农历"+Dates.lunar(d.date));
        calendar.setText(MODES[d.repeat>=4?1:0]+"  ▾"); frequency.setText(FREQUENCIES[Dates.frequency(d.repeat)]+"  ▾");
        alert.setText(Library.reminder(d.alert)+(d.alert>=0?"  "+a.timeText():"")+"  ▾");
        LocalDate hit=Library.hit(d,LocalDate.now());
        next.setText("下一次  "+Library.stamp(hit)); next.setVisibility(hit.equals(d.date)?View.GONE:View.VISIBLE);
        preview.invalidate();
    }

    private void covers() {
        cover.removeAllViews(); controls.removeAllViews();
        for(int r=0;r<2;r++) {
            LinearLayout row=a.row();
            for(int k=0;k<4;k++) {
                int index=r*4+k;
                boolean photo=index==7, on=Pictures.index(d)==(photo?-1:index);
                LinearLayout cell=a.col(); cell.setGravity(Gravity.CENTER);
                if(on) cell.setBackground(a.shape(a.soft,11,false));
                a.pad(cell,3,5);
                if(photo) cell.addView(new Glyph(a,"add",a.accent,24),MATCH_PARENT,a.dp(40));
                else {
                    Day sample=new Day(); sample.cover=Pictures.NAMES[index];
                    ImageView thumb=new ImageView(a);
                    thumb.setScaleType(ImageView.ScaleType.CENTER_CROP);
                    thumb.setImageBitmap(Pictures.source(a,sample,4));
                    thumb.setBackground(a.shape(Color.WHITE,8,false)); thumb.setClipToOutline(true);
                    cell.addView(thumb,MATCH_PARENT,a.dp(40));
                }
                a.gap(cell,4);
                cell.addView(a.text(photo?(on?"换照片":"照片"):Pictures.LABELS[index],13,on?a.accent:a.muted,on),WRAP_CONTENT,WRAP_CONTENT);
                a.touch(cell,()->{
                    if(photo) {
                        try {a.startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("image/*"),PHOTO);}
                        catch(ActivityNotFoundException e) {a.toast("系统没有可用的文件选择器");}
                    } else {
                        discardPending();
                        d.photo=""; d.styleId=index>=4?Pictures.NAMES[index]:"";
                        if(index<4)d.cover=Pictures.NAMES[index];
                        covers();change();
                    }
                });
                row.addView(cell,a.fill());
            }
            cover.addView(row);
        }
        if(!d.photo.isEmpty()) {
            a.gap(controls,10);
            Pictures.Banner crop=new Pictures.Banner(a,d,a.dark);
            controls.addView(crop,MATCH_PARENT,a.dp(128));
            slider("缩放",150,d.photoZoom-100,n->{d.photoZoom=100+n;crop.invalidate();});
            slider("水平",100,d.photoX,n->{d.photoX=n;crop.invalidate();});
            slider("垂直",100,d.photoY,n->{d.photoY=n;crop.invalidate();});
            controls.addView(a.button("重置照片位置",false,()->{d.photoX=d.photoY=50;d.photoZoom=100;covers();change();}));
        }
    }

    private void slider(String label,int max,int value,IntConsumer apply) {
        LinearLayout row=a.row(); row.addView(a.text(label,14,a.ink,false),WRAP_CONTENT,WRAP_CONTENT);
        SeekBar bar=new SeekBar(a); bar.setMax(max); bar.setProgress(value); bar.setContentDescription(label);
        bar.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){
            public void onProgressChanged(SeekBar b,int n,boolean user){if(user){apply.accept(n);dirty=true;preview.invalidate();}}
            public void onStartTrackingTouch(SeekBar b){} public void onStopTrackingTouch(SeekBar b){}
        });
        row.addView(bar,new LinearLayout.LayoutParams(0,a.dp(44),1)); controls.addView(row);
    }

    void photo(Uri uri) {
        AlertDialog busy=a.dialog().setMessage("正在处理照片…").setCancelable(false).show();
        new Thread(()->{
            try {
                String file=PhotoImport.read(a,uri);
                a.runOnUiThread(()->{
                    if(a.isDestroyed() || a.editor!=this) {new File(a.getFilesDir(),file).delete(); return;}
                    busy.dismiss(); discardPending(); d.photo=file; d.styleId="photo";
                    d.photoX=d.photoY=50; d.photoZoom=100; covers();change();
                });
            } catch(Exception e) {
                String message=e.getMessage();
                a.runOnUiThread(()->{if(!a.isDestroyed()){
                    busy.dismiss();
                    a.toast(message!=null && message.endsWith("。") ? message : "照片导入失败，请选择有效图片。");
                }});
            }
        },"shiri-photo").start();
    }

    private void discardPending() {
        Day stored=a.lib.find(d.id);
        if(!d.photo.isEmpty() && (stored==null || !stored.photo.equals(d.photo)))
            new File(a.getFilesDir(),d.photo).delete();
    }

    void back() {
        Runnable leave=()->{discardPending();a.finishEdit(null);};
        if(dirty)a.confirm("放弃修改？","尚未保存的内容将丢失。",leave); else leave.run();
    }

    private void save() {
        if(d.title.trim().isEmpty()){name.setError("请填写日子名称");name.requestFocus();return;}
        d.title=d.title.trim();
        List<Day> list=new ArrayList<>(a.lib.days); Day old=a.lib.find(d.id);
        if(existing && old==null){a.toast("找不到原日子");return;}
        if(old!=null)list.set(list.indexOf(old),d);else list.add(d);
        if(old==null||old.alert!=d.alert||old.repeat!=d.repeat||!old.date.equals(d.date)) d.lastAlert="";
        if(a.commit(list)) { a.focus(d,old); a.finishEdit(d); }
    }

    void state(Bundle b) {
        b.putBoolean("existing",existing);b.putBoolean("manual",manual);b.putBoolean("dirty",dirty);
        b.putStringArray("draft",new String[]{d.id,d.title,d.category,d.note,d.date.toString(),d.cover,d.styleId,d.photo,d.lastAlert});
        b.putIntArray("schedule",new int[]{d.repeat,d.alert,d.pinned?1:0,d.photoX,d.photoY,d.photoZoom});
    }
    static Editor restored(MainActivity a,Bundle b) {
        String[] s=b.getStringArray("draft"); int[] n=b.getIntArray("schedule");
        Day d=new Day();d.id=s[0];d.title=s[1];d.category=s[2];d.note=s[3];d.date=LocalDate.parse(s[4]);
        d.cover=s[5];d.styleId=s[6];d.photo=s[7];d.lastAlert=s[8];
        d.repeat=n[0];d.alert=n[1];d.pinned=n[2]!=0;d.photoX=n[3];d.photoY=n[4];d.photoZoom=n[5];
        Editor e=new Editor(a,d,b.getBoolean("existing"));e.manual=b.getBoolean("manual");e.dirty=b.getBoolean("dirty");
        return e;
    }
}
