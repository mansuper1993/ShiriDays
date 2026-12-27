using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Collections.Generic;
namespace Shiri {
public partial class MainWindow:Window {
DayItem clicked; DateTime added;
public void Detail(DayItem d) {clicked=d;}
public void NewOn(DateTime d) {added=d;}
static T Walk<T>(DependencyObject root,Predicate<T> test) where T:DependencyObject {
 if(root is T&&test((T)root))return (T)root;
 for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){var child=Walk<T>(VisualTreeHelper.GetChild(root,i),test);if(child!=null)return child;}return null;
}
static void Press(FrameworkElement root,string tip) {
 var control=Walk<Button>(root,b=>b.ToolTip is string&&((string)b.ToolTip).StartsWith(tip));
 Check(control!=null);control.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));root.UpdateLayout();
}
static void Check(bool b){if(!b) throw new Exception("bad");}
[STAThread]public static void Main(){
var app=new Application();Ui.Theme(false);var w=new MainWindow();
var items=new List<DayItem> {
new DayItem {Title="周末",Date=new DateTime(2024,1,6),Repeat=3,Category="生活"},
new DayItem {Title="报告",Date=new DateTime(2024,1,31),Repeat=2,Category="工作"},
new DayItem {Title="春节",Date=new DateTime(2024,2,10),Repeat=4,Category="节日"},
new DayItem {Title="年会致辞排练",Date=new DateTime(2024,1,20),Repeat=1,Category="学习"},
new DayItem {Title="团圆",Date=new DateTime(2027,1,20),Repeat=0,Category="工作"},
new DayItem {Title="新年第一天",Date=new DateTime(2025,1,1),Repeat=1,Category="节日"}
};
var dt=MonthOccurrences(items,new DateTime(2023,12,20),new DateTime(2027,1,31));
Check(dt[new DateTime(2024,2,29)].Any(x=>x.Title=="报告"));
Check(dt[new DateTime(2024,3,31)].Any(x=>x.Title=="报告"));
Check(dt[new DateTime(2025,1,29)].Any(x=>x.Title=="春节"));
Check(dt[new DateTime(2026,2,17)].Any(x=>x.Title=="春节"));
Check(dt[new DateTime(2027,1,20)].Count==2);
Check(dt[new DateTime(2026,1,20)].Count==1);
Check(!dt.ContainsKey(new DateTime(2023,12,23)));
for(int i=0;i<5;i++){
Ui.Theme(i==1); w.monthPick=i==2?new DateTime(1901,2,19):i==3?new DateTime(2099,12,31):i==4?new DateTime(2028,1,1):new DateTime(2027,1,20);
int width=i==0||i==4?560:760,height=i==0||i==4?422:640;
var view=w.MonthPanel(items);var border=new Border{Child=view,Background=Ui.B("Page")};
border.Measure(new Size(width,height));border.Arrange(new Rect(0,0,width,height));border.UpdateLayout();
var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
bmp.Render(border);
var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
using(var f=System.IO.File.Create("test/Month"+i+".png"))enc.Save(f);
if(i==0){
 Press(view,"2027.01.31");Check(w.monthPick==new DateTime(2027,1,31));
 Press(view,"在当天新建");Check(w.added==new DateTime(2027,1,31));
 Press(view,"报告");Check(w.clicked==items[1]);
 Press(view,"下个月");Check(w.monthPick==new DateTime(2027,2,28));
 Press(view,"2027.02.06");Press(view,"春节");Check(w.clicked==items[2]);
 Press(view,"回到今天");Check(w.monthPick==DateTime.Today);
}
}
Console.WriteLine("ok");app.Shutdown();
}
}}
