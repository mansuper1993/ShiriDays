using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace Shiri {
    // A visit is a card, never a synthetic countdown in the saved date book.
    internal sealed class WidgetCard {
        internal readonly DayItem Day;
        internal readonly VisitPlan Plan;
        internal string Id {get{return Day!=null?Day.Id:"visit:"+Plan.Person;}}
        internal string Title {get{return Day!=null?Day.Title:"与"+Plan.Name+"相聚";}}
        internal WidgetCard(DayItem day){Day=day;}
        internal WidgetCard(VisitPlan plan){Plan=plan;}
    }
    public partial class MainWindow {
        static Button WidgetButton(string name,Action show){
            var button=Ui.Btn(Ui.Row(Ui.Icon("widget",16,"Brand"),Ui.T("  小窗显示",14,"Brand",true)),show,"Secondary","在桌面小窗中显示");
            button.Name=name;
            return button;
        }
        void UpdateWidget(){
            if(mini==null)return;
            var cards=WidgetCards();
            if(cards.Count==0)mini.Close();
            else mini.UpdateCard(cards);
        }
        private VisitPlan[] WidgetPlans(){
            try{return VisitStore.Load(dataFile);}
            catch(InvalidDataException){}
            catch(IOException){}
            catch(UnauthorizedAccessException){}
            // A broken plan file is reported on its page. Keep dates usable.
            return new VisitPlan[0];
        }
        internal bool HasWidgetCards(){
            return book.Items.Count!=0||WidgetPlans().Any(p=>p!=null);
        }
        internal List<WidgetCard> WidgetCards(){
            return Ordered(book.Items).Select(d=>new WidgetCard(d))
                .Concat(WidgetPlans().Where(p=>p!=null).Select(p=>new WidgetCard(p))).ToList();
        }
        internal void ResetMini(){
            if(!HasWidgetCards()){
                if(!testing)Notice.Info(this,"还没有卡片","先添加日子或见面计划，就可以在桌面小窗里查看。");return;
            }
            if(mini==null)ToggleWidget();
            if(mini!=null)mini.ResetPosition();
        }
        internal IEnumerable<WidgetCard> WidgetNeighbors(WidgetCard featured,List<WidgetCard> source){
            var dates=source.Where(x=>x!=featured&&x.Day!=null)
                .OrderByDescending(x=>x.Day.Pinned).ThenBy(x=>Delta(x.Day)<0)
                .ThenBy(x=>Math.Abs(Delta(x.Day))).ThenBy(x=>x.Title);
            var plans=source.Where(x=>x!=featured&&x.Plan!=null);
            // Keep the date-only view familiar. When showing a visit, offer
            // the next day and another person directly below the main card.
            if(featured.Plan!=null)return dates.Take(1).Concat(plans).Concat(dates.Skip(1)).Take(2);
            return dates.Concat(plans).Take(2);
        }
    }
    public partial class Mini {
        LocalChoices style {get{return host.choices;}}
        internal void ToggleTop(){
            host.book.WidgetTop=!host.book.WidgetTop;
            Topmost=host.book.WidgetTop;host.Persist();UpdateCard();
        }
        internal void ToggleInk(){style.DarkText=!style.DarkText;host.SaveChoices();UpdateCard();}
        internal void TogglePlain(){style.Plain=!style.Plain;host.SaveChoices();UpdateCard();}
        internal void ResetPosition(){
            Rect work=SystemParameters.WorkArea;
            Left=work.Right-Width-22;Top=work.Top+25;
            FitWorkArea(false);
            RememberLocation();
            if(!IsVisible)Show();
            if(!Topmost){Topmost=true;Topmost=false;}
        }
        internal void RememberLocation(){
            int x=(int)Math.Round(Left),y=(int)Math.Round(Top);
            if(host.book.WidgetX==x&&host.book.WidgetY==y)return;
            host.book.WidgetX=x;host.book.WidgetY=y;host.Persist(true);
        }
        internal static Point Fitted(Point origin,Size size,Rect work,bool snap){
            const int pad=6;
            double left=work.Left+pad,top=work.Top+pad;
            double right=Math.Max(left,work.Right-size.Width-pad),bottom=Math.Max(top,work.Bottom-size.Height-pad);
            double tolerance=snap?18:0;
            double x=origin.X<=left+tolerance?left:origin.X>=right-tolerance?right:origin.X;
            double y=origin.Y<=top+tolerance?top:origin.Y>=bottom-tolerance?bottom:origin.Y;
            return new Point(x,y);
        }
        internal void FitWorkArea(bool snap){
            var source=PresentationSource.FromVisual(this);
            if(source==null||source.CompositionTarget==null)return;
            var matrix=source.CompositionTarget.TransformFromDevice;
            var screen=Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;
            var work=new Rect(matrix.Transform(new Point(screen.Left,screen.Top)),matrix.Transform(new Point(screen.Right,screen.Bottom)));
            var pos=Fitted(new Point(Left,Top),new Size(Width,Height),work,snap);
            bool moved=Math.Abs(Left-pos.X)>.1||Math.Abs(Top-pos.Y)>.1;
            if(moved){Left=pos.X;Top=pos.Y;}
            if(snap||moved)RememberLocation();
        }
        internal void SwapMode(){
            host.choices.Multi=!host.choices.Multi;
            host.SaveChoices();UpdateCard();
        }
        FrameworkElement MakeBody(FrameworkElement tile,WidgetCard featured,List<WidgetCard> set){
            if(!host.choices.Multi||set.Count<2){Height=158;return tile;}
            var rest=host.WidgetNeighbors(featured,set).ToList();
            var body=new StackPanel();
            tile.Height=142;body.Children.Add(tile);
            foreach(var next in rest){
                var row=Ui.GridOf("16,*,a","*");
                var dot=Ui.Block(Ui.Tone(next.Day!=null?next.Day.Category:"纪念日"),5);dot.Width=dot.Height=8;dot.HorizontalAlignment=HorizontalAlignment.Left;
                Ui.Put(row,dot);
                var name=Ui.T(next.Title,14,"Ink",true);name.Margin=Ui.M(4,0,8);
                Ui.Put(row,name,1);
                string detail,summary;
                bool past;
                if(next.Day!=null){
                    var when=Dates.Occurs(next.Day,host.today);
                    int days=(when-host.today).Days;
                    detail=next.Day.IsLunar?Dates.Lunar(when):when.ToString("MM.dd");
                    summary=days==0?"今天":Ui.Summary(days);
                    past=days<0;
                }else{
                    int left=next.Plan.Remaining(host.today);
                    detail=next.Plan.Cadence;
                    summary=left==0?"已到期":"约 "+VisitArt.Number(left)+" 面";
                    past=left==0;
                }
                var info=Ui.Row(Ui.T(detail,12,"Hint"));
                var text=Ui.T(summary,14,past?"Past":"Brand",true);
                if(style.Plain){
                    var ink=style.DarkText?Ui.B("#122329"):Brushes.White;
                    name.Foreground=text.Foreground=((TextBlock)info.Children[0]).Foreground=ink;
                    row.Effect=Looks.FloatingShadow(style.DarkText);
                }
                text.Margin=Ui.M(11);info.Children.Add(text);
                Ui.Put(row,info,2);
                var b=Ui.Btn(row,()=>host.SelectWidgetCard(next.Id),"Plain","切换到「"+next.Title+"」");
                b.Padding=new Thickness(17,0,17,0);b.Height=43;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                AutomationProperties.SetName(b,next.Title+" "+summary);body.Children.Add(b);
            }
            Height=142+43*rest.Count+12+5;
            var wrapper=Ui.Block(style.Plain?"#01000000":"Panel",15,body);wrapper.Padding=new Thickness(0,0,0,5);
            return wrapper;
        }
    }
}
