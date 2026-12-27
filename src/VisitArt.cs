using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shiri
{
    // Draw a bounded number of marks. Each bright segment occupies exactly
    // the part of its time bucket that still lies ahead of the viewer.
    internal sealed class VisitDots : FrameworkElement
    {
        internal readonly int Total, Left, Weight, Count;
        readonly bool dark;
        internal VisitDots(VisitPlan plan, DateTime date)
        {
            Total = plan.Lifetime;
            Left = plan.Remaining(date);
            dark = Ui.Dark;
            Weight = 1;
            foreach (int size in new [] { 1, 2, 5, 10, 20, 50, 100, 200 })
            {
                Weight = size;
                if (Total <= size * 420) break;
            }
            Count = (Total + Weight - 1) / Weight;
            Height = Count > 300 ? 119 : Count > 125 ? 104 : Count > 65 ? 89 : 68;
            Name="VisitGrid";
            AutomationProperties.SetName(this,"按当前频率折算的见面机会，约剩 " + Left + " 面。" + ScaleText);
        }
        internal string ScaleText { get { return Weight == 1 ? "1 格 = 1 面" : "满格 = " + Weight + " 面"; } }
        protected override void OnRender(DrawingContext dc)
        {
            double w=ActualWidth,h=ActualHeight;
            if(w<1||h<1||Count==0)return;
            int rows = Math.Max(1,(int)Math.Round(Math.Sqrt(Count*h/w)));
            int cols = (Count+rows-1)/rows;
            double sx = Math.Min(36, w/cols), sy = h/rows;
            double width=Math.Max(2,Math.Min(sx-3,sx*.79)),height=Math.Min(width,Math.Min(15,sy*.76));
            double radius = Math.Min(4,height*.26);
            var past = Ui.Hex(dark ? "#41434B" : "#E4E3E5");
            var future = Ui.Hex(dark ? "#FF856C" : "#ED6147");
            var next = Ui.Hex(dark ? "#FFDB94" : "#FFAE40");
            for(int i=0;i<Count;i++)
            {
                int first=i*Weight, last=Math.Min(first+Weight,Total);
                int live = Math.Max(0, last-Math.Max(first,Total-Left));
                double x=(i%cols)*sx+(sx-width)*.5;
                double y=(i/cols)*sy+(sy-height)*.5;
                var box=new Rect(x,y,width*(last-first)/Weight,height);
                if(live<last-first)dc.DrawRoundedRectangle(past,null,box,radius,radius);
                if(live==0)continue;
                bool active = first<=Total-Left;
                double lit=Math.Min(box.Width,Math.Max(1.5,width*live/Weight));
                var part=new Rect(box.Right-lit,box.Top,lit,box.Height);
                dc.DrawRoundedRectangle(active?next:future,null,part,radius,radius);
                if(active)
                {
                    var ring=new Pen(Ui.Hex(dark?"#FFB951":"#D66617"),1.2);
                    part.Inflate(1.25,1.25);
                    dc.DrawRoundedRectangle(null,ring,part,radius+1,radius+1);
                }
            }
        }
    }

    internal static class VisitArt
    {
        internal static string Number(int n) { return n.ToString("N0",CultureInfo.InvariantCulture); }
        static string Warm { get { return Ui.Dark ? "#FF947C" : "#C34430"; } }
        internal static FrameworkElement Miniature(VisitPlan plan, DateTime day, FloatStyle style)
        {
            var surface=new Grid { Background=Ui.Hex(style.Plain?"#01000000":"#382239") };
            surface.SizeChanged+=delegate {surface.Clip=new RectangleGeometry(new Rect(surface.RenderSize),15,15);};
            if(!style.Plain)surface.Children.Add(new VisitSunset(Ui.Dark));
            string ink=style.Plain&&style.DarkText?"#172128":"#FFF5EB";
            var lines=new StackPanel {Margin=Ui.M(18,0,8),VerticalAlignment=VerticalAlignment.Center};
            if(style.Plain)lines.Effect=Looks.FloatingShadow(style.DarkText);
            if(plan==null)lines.Children.Add(Ui.T("见面计划暂不可用",14,ink,true));
            else
            {
                int left=plan.Remaining(day);
                lines.Children.Add(Ui.T("和"+VisitPlan.Names[plan.Person]+(left>0?"预计还能见":"的见面计划"),15,ink,true));
                string text=left>0?Number(left):"已到期";
                var digits=Ui.T(text,left==0?30:text.Length>4?36:49,style.Plain?ink:"#FFCE98",true);
                digits.Name="VisitMiniCount";
                if(left!=0)digits.FontFamily=new FontFamily("Segoe UI Bold");
                var unit=Ui.T(left==0?"":"面",18,ink,true);
                unit.Margin=Ui.M(7,14);
                var number=Ui.Row(digits,unit);number.Height=66;lines.Children.Add(number);
                if(left>0)
                {
                    var time=Ui.GridOf("*,*","4");time.Width=142;time.HorizontalAlignment=HorizontalAlignment.Left;
                    time.ColumnDefinitions[0].Width=new GridLength(plan.Lifetime-left,GridUnitType.Star);
                    time.ColumnDefinitions[1].Width=new GridLength(left,GridUnitType.Star);
                    Ui.Put(time,Ui.Block(style.Plain&&style.DarkText?"#60172128":"#58FFFFFF",2));
                    Ui.Put(time,Ui.Block(style.Plain?ink:"#FFA777",2),1);
                    time.Margin=Ui.M(0,1,0,8);lines.Children.Add(time);
                }
                lines.Children.Add(Ui.T(left==0?"双击调整计划":plan.Cadence+"  ·  计划到 "+plan.Until+" 岁",12,ink));
            }
            surface.Children.Add(lines);return surface;
        }
        internal static FrameworkElement Banner(VisitPlan plan, DateTime date, bool demo)
        {
            int left=plan.Remaining(date);
            string who=VisitPlan.Names[plan.Person];
            var surface=new Grid { Height=198, Background=Ui.Hex("#382239"), Name="VisitBanner" };
            surface.SizeChanged+=delegate {surface.Clip=new RectangleGeometry(new Rect(surface.RenderSize),17,17);};
            surface.Children.Add(new VisitSunset(Ui.Dark));
            var body = new StackPanel { Margin=Ui.M(26,0,12), VerticalAlignment=VerticalAlignment.Center, HorizontalAlignment=HorizontalAlignment.Left };
            var head = Ui.Row();
            if(demo)
            {
                var badge=Ui.Block("#44FFD6B5",6,Ui.T("示例",12,"#FFF1D5",true));
                badge.Padding=new Thickness(7,3,7,3);badge.Margin=Ui.M(0,0,9);
                head.Children.Add(badge);
            }
            head.Children.Add(Ui.T(left==0?"和"+who+"的见面计划":"和"+who+"，预计还能见",18,"#FFF3ED",true));
            body.Children.Add(head);
            string text=left==0?"已到期":Number(left);
            double size=left==0?39:text.Length>=6?52:text.Length>=5?60:78;
            var count=Ui.T(text,size,"#FFCC9E",true);
            count.Name="VisitCount";
            if(left>0)count.FontFamily=new FontFamily("Segoe UI Bold");
            var unit=Ui.T(left==0?"":"面",26,"#FFE7D8",true);
            unit.Margin=Ui.M(11,Math.Max(0,(size-26)*.63));
            var number=Ui.Row(count,unit);
            number.Height=100;
            number.Margin=Ui.M(-2,-4,0,2);
            body.Children.Add(number);
            var stamp=Ui.T(left==0?"可以调整规划，继续约下一面。":plan.Cadence+"    ·    "+plan.CurrentAge(date)+" 岁至 "+plan.Until+" 岁",14,"#F0D9D7");
            body.Children.Add(stamp);
            surface.Children.Add(body);
            return surface;
        }

        static FrameworkElement Legend(string color,string title)
        {
            var chip=Ui.Block(color,3);chip.Width=chip.Height=10;
            chip.Margin=Ui.M(0,0,6);
            var row=Ui.Row(chip,Ui.T(title,12,"Subtext"));
            row.Margin=Ui.M(0,0,18);return row;
        }
        internal static Border Chart(VisitPlan plan, DateTime date)
        {
            var map=new VisitDots(plan,date);
            int left=map.Left;
            var content=new StackPanel();
            var title=Ui.GridOf("*,a","24");
            Ui.Put(title,Ui.T("一生的见面机会",17,"Ink",true));
            DateTime origin=plan.Start.AddYears(-plan.Age);
            double fraction=Math.Max(0,Math.Min(1,(date.Date-origin).TotalDays/(plan.End-origin).TotalDays));
            string elapsed=(left==0?100:Math.Min(99.9,100*fraction)).ToString("0.0",CultureInfo.InvariantCulture);
            var ratio=Ui.T("规划时间已过 "+elapsed+"%",14,Warm,true);
            ratio.Name="VisitPercent";
            Ui.Put(title,ratio,1);
            content.Children.Add(title);
            map.Margin=Ui.M(0,12,0,11);
            content.Children.Add(map);
            var key=Ui.GridOf("*,a","19");
            Ui.Put(key,Ui.Row(Legend(Ui.Dark?"#575861":"#DBDADD","已过时间折算"),
                Legend(Ui.Dark?"#FFDB94":"#FFAE40",map.Weight==1?"下一面":"当前格"),
                Legend(Ui.Dark?"#FF856C":"#ED6147","往后")));
            Ui.Put(key,Ui.T(map.ScaleText,12,"Hint"),1);
            key.ToolTip="从出生到规划年龄，按当前频率等比例换算。灰格表示已过的时间，不代表实际见过的次数。";
            content.Children.Add(key);
            content.Children.Add(new Border {Background=Ui.B("Hair"),Height=1,Margin=Ui.M(0,15,0,13)});
            var insight=Ui.GridOf("42,*,a","a");
            var symbol=Ui.Block(Ui.Dark?"#482D31":"#FEEAE4",11,Ui.Icon("hourglass",21,Warm));
            symbol.Width=symbol.Height=38;symbol.HorizontalAlignment=HorizontalAlignment.Left;Ui.Put(insight,symbol);
            int loss=left-plan.Remaining(date.AddYears(1));
            var label=new StackPanel { Margin=Ui.M(8),VerticalAlignment=VerticalAlignment.Center };
            string message=left==0?"规划日期已到，见面依然可以继续。":plan.End<=date.AddYears(1)?
                "规划期内只剩 "+Number(left)+" 面。":"再等一年，就少了约 "+Number(loss)+" 面。";
            var line=Ui.T(message,15,Warm,true);
            line.Name="VisitDelay";
            label.Children.Add(line);
            string action="下一次见面，别只说“有空再约”。";
            if(left>0 && plan.Period==0 && plan.Times<365)
            {
                var more=new VisitPlan {Person=plan.Person,Start=plan.Start,Age=plan.Age,Until=plan.Until,Times=plan.Times+1,Period=0};
                int extra=more.Remaining(date)-left;
                if(extra>0)action="每年多见 1 次，就能多见约 "+extra+" 面。";
            }
            var caption=Ui.T(action,12,"Subtext");
            caption.Margin=Ui.M(0,4);label.Children.Add(caption);
            Ui.Put(insight,label,1);
            var days=Ui.T("距规划日 "+Number(Math.Max(0,(plan.End-date.Date).Days))+" 天",13,"Subtext");
            days.ToolTip="距设定的规划日期";Ui.Put(insight,days,2);
            content.Children.Add(insight);
            var card=Ui.Block("Panel",16,content);
            card.Padding=new Thickness(22,16,22,17);card.BorderBrush=Ui.B("Hair");card.BorderThickness=new Thickness(1);
            return card;
        }

        internal static BitmapSource Poster(VisitPlan plan, DateTime date)
        {
            var content=new StackPanel {Margin=new Thickness(24,19,24,16)};
            var top=Ui.GridOf("*,a","27");
            var brand=Ui.Row(Ui.Icon("hourglass",17,Warm),Ui.T("  还能见几面",16,"Ink",true));
            Ui.Put(top,brand);
            Ui.Put(top,Ui.T("拾日    /    "+date.ToString("yyyy.MM.dd",CultureInfo.InvariantCulture),13,"Subtext"),1);
            top.Margin=Ui.M(2,0,2,14);content.Children.Add(top);
            content.Children.Add(Banner(plan,date,false));
            var chart=Chart(plan,date);chart.Margin=Ui.M(0,14,0,12);content.Children.Add(chart);
            var foot=Ui.T("按个人设定的见面频率和规划年龄估算，仅供参考。",12,"Hint");
            foot.HorizontalAlignment=HorizontalAlignment.Center;content.Children.Add(foot);
            var page=Ui.Block("Page",0,content);
            System.Windows.Documents.TextElement.SetFontFamily(page,new FontFamily("Microsoft YaHei UI"));
            page.Measure(new Size(704,double.PositiveInfinity));
            var size=new Size(704,Math.Ceiling(page.DesiredSize.Height));
            page.Arrange(new Rect(size));page.UpdateLayout();
            var bmp=new RenderTargetBitmap(1760,(int)Math.Ceiling(size.Height*2.5),240,240,PixelFormats.Pbgra32);
            bmp.Render(page);bmp.Freeze();return bmp;
        }

        static void Type(DrawingContext dc,string text,double height,double centerY,string color,string family)
        {
            var type=new Typeface(new FontFamily(family),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
            var line=new FormattedText(text,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,type,height,Ui.Hex(color),1.0);
            if(line.Width>218)line.SetFontSize(height*218/line.Width);
            dc.DrawText(line,new Point((256-line.Width)*.5,centerY-line.Height*.5));
        }
        internal static BitmapSource Icon(VisitPlan plan,DateTime date,int size)
        {
            int left=plan.Remaining(date);
            var data=new DrawingVisual();
            using(var dc=data.RenderOpen())
            {
                var body=new Rect(2,2,252,252);
                var color=new LinearGradientBrush(Ui.Hex("#392438").Color,Ui.Hex("#822E3B").Color,75);
                dc.DrawRoundedRectangle(color,null,body,54,54);
                if(size>=48)Type(dc,VisitPlan.Names[plan.Person]+" · 约剩",30,46,"#FFE4D1","Microsoft YaHei UI");
                var digit=left.ToString(CultureInfo.InvariantCulture);
                Type(dc,left==0?"到期":digit,left==0?75:size<48?166:122,size<48?111:128,"#FFE4C1",left==0?"Microsoft YaHei UI":"Segoe UI");
                double portion=(double)left/plan.Lifetime;
                dc.DrawRoundedRectangle(Ui.Hex("#965361"),null,new Rect(36,207,184,14),7,7);
                if(left>0)dc.DrawRoundedRectangle(Ui.Hex("#FFAC57"),null,new Rect(36,207,Math.Max(8,184*portion),14),7,7);
            }
            var image=new RenderTargetBitmap(size,size,size*96.0/256,size*96.0/256,PixelFormats.Pbgra32);
            image.Render(data);image.Freeze();return image;
        }
        internal static void WritePng(Stream stream,BitmapSource image)
        {
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(image));png.Save(stream);
        }
        internal static void WriteIcon(Stream stream,VisitPlan plan,DateTime date)
        {
            // Vista+ ICO frames can embed lossless PNGs with full alpha.
            var sizes=new[]{16,24,32,48,64,128,256};
            var images=new byte[sizes.Length][];
            var writer=new BinaryWriter(stream);
            writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)sizes.Length);
            int offset=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++)
            {
                using(var ms=new MemoryStream()){WritePng(ms,Icon(plan,date,sizes[i]));images[i]=ms.ToArray();}
                byte size=sizes[i]==256?(byte)0:(byte)sizes[i];
                writer.Write(size);writer.Write(size);writer.Write((ushort)0);
                writer.Write((ushort)1);writer.Write((ushort)32);
                writer.Write(images[i].Length);writer.Write(offset);
                offset+=images[i].Length;
            }
            foreach(var bytes in images)writer.Write(bytes);
            writer.Flush();
        }
    }
}
