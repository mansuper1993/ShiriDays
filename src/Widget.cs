using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace Shiri {
    public partial class MainWindow {
        internal void ResetMini(){
            if(!book.Items.Any()){
                if(!testing)Notice.Info(this,"还没有日子","先添加一个日子，就可以在桌面小窗里查看。");return;
            }
            if(mini==null)ToggleWidget();
            if(mini!=null)mini.ResetPosition();
        }
        internal IEnumerable<DayItem> WidgetNeighbors(DayItem featured,IEnumerable<DayItem> source){
            return source.Where(x=>x.Id!=featured.Id)
                         .OrderByDescending(x=>x.Pinned)
                         .ThenBy(x=>Delta(x)<0?1:0)
                         .ThenBy(x=>Math.Abs(Delta(x)))
                         .ThenBy(x=>x.Title)
                         .Take(2);
        }
    }
    public partial class Mini {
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
            if(Independent){
                if(style.X==x&&style.Y==y)return;
                style.X=x;style.Y=y;host.SaveLayout();return;
            }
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
        FrameworkElement MakeBody(FrameworkElement tile,DayItem featured,List<DayItem> set){
            var rest=host.WidgetNeighbors(featured,set).ToList();
            if(!host.choices.Multi||rest.Count==0){Height=158;return tile;}
            var body=new StackPanel();
            tile.Height=142;body.Children.Add(tile);
            foreach(var next in rest){
                var row=Ui.GridOf("16,*,a","*");
                var dot=Ui.Block(Ui.Tone(next.Category),5);dot.Width=dot.Height=8;dot.HorizontalAlignment=HorizontalAlignment.Left;
                Ui.Put(row,dot);
                var name=Ui.T(next.Title,14,"Ink",true);name.Margin=Ui.M(4,0,8);
                Ui.Put(row,name,1);
                int days=host.Delta(next);
                var info=Ui.Row(Ui.T(Dates.Occurs(next,host.today).ToString("MM.dd"),12,"Hint"));
                var text=Ui.T(days==0?"今天":Ui.Summary(days),14,days<0?"Past":"Brand",true);
                if(style.Plain){
                    var ink=style.DarkText?Ui.B("#122329"):Brushes.White;
                    name.Foreground=text.Foreground=((TextBlock)info.Children[0]).Foreground=ink;
                    row.Effect=Looks.FloatingShadow(style.DarkText);
                }
                text.Margin=Ui.M(11);info.Children.Add(text);
                Ui.Put(row,info,2);
                var b=Ui.Btn(row,()=>{host.book.FocusId=next.Id;host.Persist();host.Refresh();},"Plain","切换到「"+next.Title+"」");
                b.Padding=new Thickness(17,0,17,0);b.Height=43;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                AutomationProperties.SetName(b,next.Title+" "+Ui.Summary(days));body.Children.Add(b);
            }
            Height=142+43*rest.Count+12+5;
            var wrapper=Ui.Block(style.Plain?"#01000000":"Panel",15,body);wrapper.Padding=new Thickness(0,0,0,5);
            return wrapper;
        }
    }
}
