package cn.shiridays.app;

import android.content.Context;
import android.graphics.*;
import android.view.View;

/** Small stroke icons in a common 24-unit grid. */
final class Glyph extends View {
    final String name;
    final int tint;
    final float size;
    final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
    Glyph(Context c,String name,int tint,int side) {
        super(c); this.name=name; this.tint=tint;
        size = side*c.getResources().getDisplayMetrics().density;
        setMinimumWidth(Math.round(size)); setMinimumHeight(Math.round(size));
        p.setStrokeWidth(1.8f); p.setStrokeCap(Paint.Cap.ROUND); p.setStrokeJoin(Paint.Join.ROUND);
        p.setStyle(Paint.Style.STROKE); p.setColor(tint);
    }

    void stroke(Canvas c,float... pts) {
        Path path = new Path();
        path.moveTo(pts[0],pts[1]);
        for (int i=2;i<pts.length;i+=2) path.lineTo(pts[i],pts[i+1]);
        c.drawPath(path,p);
    }

    @Override protected void onDraw(Canvas c) {
        c.translate((getWidth()-size)/2,(getHeight()-size)/2);
        c.scale(size/24,size/24);
        switch (name) {
            case "日子":
                for(int x=3;x<=14;x+=11) for(int y=3;y<=14;y+=11)
                    c.drawRoundRect(x,y,x+7,y+7,1.6f,1.6f,p);
                break;
            case "月历":
                c.drawRoundRect(3,5,21,21,3,3,p);
                stroke(c,3,10,21,10); stroke(c,8,3,8,7); stroke(c,16,3,16,7);
                c.drawPoint(8,15,p); c.drawPoint(12,15,p); c.drawPoint(16,15,p); break;
            case "相逢有期":
                stroke(c,5,3,19,3); stroke(c,5,21,19,21);
                stroke(c,7,3,7,7,17,17,17,21); stroke(c,17,3,17,7,7,17,7,21);
                stroke(c,9,18,15,18); break;
            case "更多":
                c.drawCircle(12,12,9,p); p.setStrokeWidth(2.8f);
                for(int x=8;x<=16;x+=4) c.drawPoint(x,12,p);
                p.setStrokeWidth(1.8f); break;
            case "生日": case "节日":
                c.drawRoundRect(3,8,21,12,1,1,p);
                stroke(c,5,12,5,21,19,21,19,12); stroke(c,12,8,12,21);
                Path bow=new Path(); bow.moveTo(12,8); bow.cubicTo(0,9,6,-5,12,8); bow.cubicTo(18,-5,24,9,12,8); c.drawPath(bow,p); break;
            case "纪念日":
                Path heart = new Path(); heart.moveTo(12,21); heart.cubicTo(8,17,2,13,2,8);
                heart.cubicTo(2,2,9,1,12,6); heart.cubicTo(15,1,22,2,22,8); heart.cubicTo(22,13,16,17,12,21);
                c.drawPath(heart,p); break;
            case "工作":
                c.drawRoundRect(2,7,22,21,2,2,p);
                stroke(c,8,7,8,4,16,4,16,7); stroke(c,2,12,12,14,22,12); stroke(c,12,13,12,16); break;
            case "学习":
                stroke(c,12,6,3,4,3,18,12,20,21,18,21,4,12,6,12,20); break;
            case "旅行":
                stroke(c,2,10,22,3,15,22,11,14,2,10); stroke(c,11,14,22,3); break;
            case "生活":
                stroke(c,4,9,17,9,17,16); stroke(c,4,9,4,16);
                c.drawArc(4,11,17,21,0,180,false,p); c.drawArc(14,9,22,16,-90,180,false,p);
                for (int x=6;x<17;x+=4) stroke(c,x,4,x,6); break;
            case "pin": case "pinned":
                c.rotate(42,12,12);
                if(name.equals("pinned")) p.setStyle(Paint.Style.FILL_AND_STROKE);
                stroke(c,7,4,17,4,16,6,16,11,19,15,5,15,8,11,8,6,7,4);
                p.setStyle(Paint.Style.STROKE); stroke(c,12,15,12,22); break;
            case "search": c.drawCircle(10,10,7,p); stroke(c,15,15,21,21); break;
            case "sort": stroke(c,3,6,17,6); stroke(c,3,11,13,11); stroke(c,3,16,9,16); stroke(c,18,10,18,21); stroke(c,14,17,18,21,22,17); break;
            case "back": stroke(c,15,5,8,12,15,19); break;
            case "next": stroke(c,9,5,16,12,9,19); break;
            case "close": stroke(c,6,6,18,18); stroke(c,18,6,6,18); break;
            case "check": stroke(c,4,12,10,18,21,6); break;
            case "add": stroke(c,4,12,20,12); stroke(c,12,4,12,20); break;
            default: c.drawCircle(12,12,9,p); stroke(c,12,6,12,12,16,14);
        }
    }
}
