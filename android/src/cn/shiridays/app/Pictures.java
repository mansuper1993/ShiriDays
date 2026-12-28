package cn.shiridays.app;

import android.content.Context;
import android.graphics.*;
import android.text.TextPaint;
import android.text.TextUtils;
import android.util.LruCache;
import android.view.View;
import java.io.File;
import java.time.LocalDate;

/** Draw from the original illustrations at the actual card aspect ratio. */
final class Pictures {
    static final String[] NAMES = {"coast","peaks","dusk","spring","love","birthday","exam"};
    static final String[] LABELS = {"海岸","山峰","晚霞","春日","恋爱","生日","考试"};
    static final int[] ART = {R.drawable.coast,R.drawable.peaks,R.drawable.dusk,R.drawable.spring,
                             R.drawable.love,R.drawable.birthday,R.drawable.exam};
    private static final int[] COLORS = {0xff106e60,0xff206458,0xffac4d32,0xffa64644,0xffb93660,0xffb64a16,0xff235f99};
    private static final LruCache<String,Bitmap> cache = new LruCache<String,Bitmap>(18 * 1024) {
        @Override protected int sizeOf(String key, Bitmap image) { return Math.max(1,image.getByteCount()/1024); }
    };

    static int index(Day d) {
        if ("photo".equals(d.styleId)) return -1;
        String name = d.styleId.isEmpty() ? d.cover : d.styleId;
        for (int i=0;i<NAMES.length;i++) if (NAMES[i].equals(name)) return i;
        return 0;
    }

    static Bitmap source(Context c, Day d, int sample) {
        int i = index(d);
        String key = (i < 0 ? d.photo : NAMES[i]) + ":" + sample;
        Bitmap bmp = cache.get(key);
        if (bmp != null) return bmp;
        BitmapFactory.Options opts = new BitmapFactory.Options();
        opts.inSampleSize = sample;
        if (i < 0) bmp = BitmapFactory.decodeFile(new File(c.getFilesDir(),d.photo).getPath(),opts);
        else bmp = BitmapFactory.decodeResource(c.getResources(),ART[i],opts);
        if (bmp != null) cache.put(key,bmp);
        return bmp;
    }

    static Bitmap render(Context c,Day d,String[] lines,int w,int h,boolean dark,boolean poster) {
        Bitmap result = Bitmap.createBitmap(w,h,Bitmap.Config.ARGB_8888);
        draw(c,new Canvas(result),d,lines,w,h,dark,poster,poster ? 0 : Math.min(w,h)*.09f);
        return result;
    }

    static final class Banner extends View {
        final Day day;
        final boolean dark;
        Banner(Context c,Day d,boolean night) {
            super(c);
            day=d; dark=night;
            setContentDescription(d.title + "，" + Library.count(Library.delta(d,LocalDate.now())));
        }
        @Override protected void onDraw(Canvas canvas) {
            Pictures.draw(getContext(),canvas,day,null,getWidth(),getHeight(),dark,false,18*getResources().getDisplayMetrics().density);
        }
    }

    private static void draw(Context c,Canvas canvas,Day d,String[] lines,int w,int h,boolean dark,boolean poster,float radius) {
        if (w<=0 || h<=0) return;
        boolean visit = lines!=null;
        if (d==null) { d=new Day(); d.cover="dusk"; }
        int i = index(d);
        // Avoid decoding a multi-megapixel JPEG on every slider movement.
        Bitmap art = source(c,d,i < 0 && !poster ? 2 : 1);
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.FILTER_BITMAP_FLAG);
        RectF box = new RectF(0,0,w,h);
        if (art != null) {
            float scale = Math.max(w/(float)art.getWidth(),h/(float)art.getHeight())*(i<0 ? d.photoZoom/100f : 1);
            Matrix m = new Matrix();
            m.setScale(scale,scale);
            m.postTranslate((w-art.getWidth()*scale)*(i<0 ? d.photoX/100f : .79f),
                    (h-art.getHeight()*scale)*(i<0 ? d.photoY/100f : .5f));
            Shader shader = new BitmapShader(art,Shader.TileMode.CLAMP,Shader.TileMode.CLAMP);
            shader.setLocalMatrix(m);
            p.setShader(shader);
            canvas.drawRoundRect(box,radius,radius,p);
        }
        int paper = dark || visit ? 0xff142635 : 0xfffaf9f0;
        p.setShader(new LinearGradient(0,0,w,0,new int[]{paper,(paper&0xffffff)|0xd8000000,
            (paper & 0xffffff) | (dark ? 0x20000000 : 0)},new float[]{0,.31f,i<0 ? .90f : .68f},Shader.TileMode.CLAMP));
        canvas.drawRoundRect(box,radius,radius,p);

        int ink = dark || visit ? Color.WHITE : 0xff163c39;
        int accent = dark || visit ? 0xffb6f6dc : COLORS[Math.max(0,i)];
        float size = Math.min(h,w*.52f);
        float x = size*.135f, y = h*.5f;
        TextPaint t = new TextPaint(Paint.ANTI_ALIAS_FLAG);
        t.setColor(ink); t.setTypeface(Typeface.DEFAULT_BOLD); t.setTextSize(size*.124f);
        LocalDate today = LocalDate.now(), date = Library.hit(d,today);
        int delta = (int)(date.toEpochDay()-today.toEpochDay());
        String title = visit ? lines[0] : d.title.trim().isEmpty() ? "我的日子" : d.title;
        canvas.drawText(TextUtils.ellipsize(title,t,w*.62f,TextUtils.TruncateAt.END).toString(),x,y-.196f*size,t);
        float base = y+.142f*size;
        if (delta==0 || visit) {
            String count = visit ? lines[1] : "今天";
            t.setTextSize(size*(visit?.152f:.248f)); t.setColor(accent);
            t.setTextSize(t.getTextSize()*Math.min(1,w*.63f/t.measureText(count)));
            canvas.drawText(count,x,base,t);
        } else {
            t.setTextSize(size*.095f);
            String prefix = delta>0 ? "还有" : "已过";
            canvas.drawText(prefix,x,base,t);
            float at = x + t.measureText(prefix) + .045f*size;
            String n = String.valueOf(Math.abs(delta));
            t.setTextSize(size*(n.length()>3?.205f:.296f)); t.setColor(accent);
            canvas.drawText(n,at,base,t);
            at += t.measureText(n)+.045f*size;
            t.setTextSize(size*.095f); t.setColor(ink);
            canvas.drawText("天",at,base,t);
        }
        t.setTypeface(Typeface.DEFAULT); t.setColor(ink); t.setTextSize(size*.083f);
        String caption = visit ? lines[2] : d.repeat>=4 ? "农历" + Dates.lunar(date) : Library.stamp(date);
        canvas.drawText(caption,x,y+.35f*size,t);
        if (poster) {
            t.setTextSize(size*.051f);
            canvas.drawText("拾日   /   " + d.category + "      " + today.toString().replace('-','.') + "  记录",x,h-size*.048f,t);
        }
    }
}
