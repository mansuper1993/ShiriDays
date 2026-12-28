package cn.shiridays.app;

import android.app.*;
import android.content.*;
import android.content.res.ColorStateList;
import android.graphics.*;
import android.graphics.drawable.*;
import android.os.Build;
import android.text.*;
import android.view.*;
import android.view.inputmethod.InputMethodManager;
import android.widget.*;
import java.time.LocalDate;
import java.util.function.Consumer;

import static android.view.ViewGroup.LayoutParams.*;

abstract class Screen extends Activity {
    int bg,card,ink,muted,accent,soft,line,danger,primary;
    boolean dark;
    int tab;
    ScrollView scroll;
    LinearLayout bar;
    abstract void selectTab(int index);
    abstract void search();
    private static final String[] TABS = {"日子","月历","相逢有期","更多"};

    void palette(boolean night) {
        dark = night;
        bg = night ? 0xff101d20 : 0xfff3f7f6;
        card = night ? 0xff1b2b2f : 0xffffffff;
        ink = night ? 0xfff2faf9 : 0xff1c3033;
        muted = night ? 0xffa5bcbc : 0xff5d7276;
        accent = night ? 0xff72ddc4 : 0xff0f7463;
        primary = night ? 0xff167360 : accent;
        soft = night ? 0xff234841 : 0xffd8efe8;
        line = night ? 0xff304449 : 0xffdfeae7;
        danger = night ? 0xffffa48b : 0xffb3422c;
        Window w = getWindow();
        w.setStatusBarColor(bg); w.setNavigationBarColor(card);
        w.getDecorView().setSystemUiVisibility(night ? 0 : View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR | View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR);
    }

    int dp(int v) { return Math.round(getResources().getDisplayMetrics().density*v); }
    LinearLayout.LayoutParams fill() { return new LinearLayout.LayoutParams(0,WRAP_CONTENT,1); }
    LinearLayout col() {
        LinearLayout box = new LinearLayout(this); box.setOrientation(LinearLayout.VERTICAL); return box;
    }
    LinearLayout row() {
        LinearLayout box = new LinearLayout(this); box.setGravity(Gravity.CENTER_VERTICAL); box.setBaselineAligned(false); return box;
    }
    void pad(View v,int h,int y) { v.setPadding(dp(h),dp(y),dp(h),dp(y)); }
    void gap(LinearLayout parent,int n) {
        boolean vertical = parent.getOrientation()==LinearLayout.VERTICAL;
        parent.addView(new Space(this), vertical ? 1 : dp(n), vertical ? dp(n) : 1);
    }
    void rule(LinearLayout parent) {
        View v = new View(this); v.setBackgroundColor(line); parent.addView(v,MATCH_PARENT,dp(1));
    }
    GradientDrawable shape(int color,int radius,boolean border) {
        GradientDrawable g = new GradientDrawable();
        g.setColor(color); g.setCornerRadius(dp(radius)); if (border) g.setStroke(Math.max(1,dp(1)),line);
        return g;
    }
    void touch(View v,Runnable click) {
        v.setFocusable(true); v.setClickable(true);
        v.setOnClickListener(ignored -> click.run());
        v.setForeground(new RippleDrawable(ColorStateList.valueOf(0x28127a64),null,shape(Color.WHITE,12,false)));
    }
    LinearLayout panel() {
        LinearLayout box = col(); box.setBackground(shape(card,17,true)); pad(box,16,16); return box;
    }
    TextView text(String s,int sp,int color,boolean bold) {
        TextView t = new TextView(this); t.setText(s); t.setTextSize(sp); t.setTextColor(color);
        t.setIncludeFontPadding(false); t.setGravity(Gravity.CENTER_VERTICAL);
        if (bold) t.setTypeface(Typeface.DEFAULT_BOLD);
        return t;
    }
    TextView single(String s,int sp,int color,boolean bold) {
        TextView t = text(s,sp,color,bold); t.setSingleLine(); t.setEllipsize(TextUtils.TruncateAt.END); return t;
    }
    TextView button(String label,boolean solid,Runnable click) {
        TextView b = text(label,15,solid ? Color.WHITE : accent,true);
        b.setGravity(Gravity.CENTER); b.setMinHeight(dp(46));
        b.setBackground(shape(solid ? primary : soft,13,false)); pad(b,12,9);
        touch(b,click); return b;
    }
    Glyph icon(String key,String desc,int color,int size,Runnable onClick) {
        Glyph g = new Glyph(this,key,color,size);
        g.setContentDescription(desc); touch(g,onClick); return g;
    }
    EditText field(String hint,String value) {
        EditText e = new EditText(this);
        e.setBackground(shape(bg,11,true)); e.setHint(hint); e.setText(value);
        e.setHintTextColor(muted); e.setTextSize(16); e.setTextColor(ink);
        e.setSingleLine(true); e.setMinHeight(dp(48)); pad(e,12,10); return e;
    }
    void observe(EditText e,Consumer<String> action) {
        e.addTextChangedListener(new TextWatcher() {
            public void beforeTextChanged(CharSequence s,int start,int count,int after) {}
            public void onTextChanged(CharSequence s,int start,int before,int count) {}
            public void afterTextChanged(Editable s) { action.accept(s.toString()); }
        });
    }
    void toast(String s) { Toast.makeText(this,s,Toast.LENGTH_SHORT).show(); }
    AlertDialog.Builder dialog() {
        return new AlertDialog.Builder(this,dark ? android.R.style.Theme_Material_Dialog_Alert : android.R.style.Theme_Material_Light_Dialog_Alert);
    }
    void confirm(String title,String message,Runnable yes) {
        dialog().setTitle(title).setMessage(message).setNegativeButton("取消",null)
            .setPositiveButton("确定",(d,n) -> yes.run()).show();
    }
    void choose(String title,String[] options,int index,java.util.function.IntConsumer click) {
        dialog().setTitle(title).setSingleChoiceItems(options,index,(d,i) -> { d.dismiss(); click.accept(i); })
            .setNegativeButton("取消",null).show();
    }
    void hideKeyboard() {
        View v = getCurrentFocus();
        if (v!=null) getSystemService(InputMethodManager.class).hideSoftInputFromWindow(v.getWindowToken(),0);
    }

    LinearLayout page(String title,String action,Runnable click) { return layout(title,action,click,false); }
    LinearLayout subpage(String title,String action,Runnable click) { return layout(title,action,click,true); }
    private LinearLayout layout(String title,String action,Runnable click,boolean sub) {
        hideKeyboard();
        FrameLayout base = new FrameLayout(this);
        base.setBackgroundColor(bg);
        if (Build.VERSION.SDK_INT >= 35) {
            base.setOnApplyWindowInsetsListener((v,insets) -> {
                android.graphics.Insets pad = insets.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout() | WindowInsets.Type.ime());
                v.setPadding(pad.left,pad.top,pad.right,pad.bottom);
                return insets;
            });
        }
        LinearLayout root = col();
        root.setFocusableInTouchMode(true);
        base.addView(root,new FrameLayout.LayoutParams(MATCH_PARENT,MATCH_PARENT,Gravity.CENTER_HORIZONTAL));
        base.addOnLayoutChangeListener((v,l,t,r,b,ol,ot,or,ob) -> {
            int width = r-l-v.getPaddingLeft()-v.getPaddingRight();
            int target = width > dp(660) ? dp(660) : MATCH_PARENT;
            if (root.getLayoutParams().width!=target) {
                ViewGroup.LayoutParams p = root.getLayoutParams(); p.width = target; root.setLayoutParams(p);
            }
        });
        bar = row();
        bar.setPadding(dp(sub?4:18),dp(12),dp(18),dp(13));
        if (sub) bar.addView(icon("back","返回",ink,22,this::onBackPressed),dp(44),dp(48));
        boolean home = !sub && tab==0;
        if (home) {
            ImageView mark = new ImageView(this); mark.setImageResource(R.drawable.mark);
            mark.setContentDescription("拾日");
            bar.addView(mark,dp(38),dp(38)); gap(bar,10);
            LocalDate t=LocalDate.now();
            LinearLayout head = col();
            head.addView(single(t.getMonthValue()+"月"+t.getDayOfMonth()+"日",22,ink,true));
            gap(head,3);
            String lunar = Dates.lunar(t);
            head.addView(single("周"+"一二三四五六日".charAt(t.getDayOfWeek().getValue()-1)+"  ·  农历"+lunar.substring(lunar.indexOf('年')+1),12,muted,false));
            bar.addView(head,fill());
            bar.addView(icon("search","搜索日子",ink,21,this::search),dp(44),dp(46)); gap(bar,5);
        } else {
            TextView h = single(title,sub ? 20 : 24,ink,true);
            h.setMinHeight(dp(46)); bar.addView(h,fill());
        }
        if (action!=null) {
            TextView b=button(action,true,click);
            b.setMinHeight(dp(40)); pad(b,14,8); b.setTextSize(14);
            bar.addView(b,WRAP_CONTENT,WRAP_CONTENT);
        }
        root.addView(bar);
        scroll = new ScrollView(this); scroll.setVerticalScrollBarEnabled(false); scroll.setClipToPadding(false);
        LinearLayout body=col(); body.setPadding(dp(18),dp(3),dp(18),dp(28));
        scroll.addView(body,new ScrollView.LayoutParams(MATCH_PARENT,WRAP_CONTENT));
        root.addView(scroll,new LinearLayout.LayoutParams(MATCH_PARENT,0,1));
        if (!sub) {
            rule(root);
            LinearLayout nav=row(); nav.setBackgroundColor(card); pad(nav,4,5);
            for(int i=0;i<TABS.length;i++) {
                final int k=i;
                LinearLayout entry=col(); entry.setGravity(Gravity.CENTER);
                boolean on=tab==i;
                Glyph glyph=new Glyph(this,TABS[i],on?accent:muted,21);
                if(on) glyph.setBackground(shape(soft,16,false));
                entry.addView(glyph,dp(53),dp(30)); gap(entry,3);
                entry.addView(text(TABS[i],12,on?accent:muted,on),WRAP_CONTENT,WRAP_CONTENT);
                entry.setSelected(on); touch(entry,()->selectTab(k));
                nav.addView(entry,new LinearLayout.LayoutParams(0,dp(56),1));
            }
            root.addView(nav);
        }
        setContentView(base); root.requestFocus();
        return body;
    }
}
