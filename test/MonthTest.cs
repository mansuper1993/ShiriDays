using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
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
static Button FindButton(FrameworkElement root,string tip) {
 var control=Walk<Button>(root,b=>b.ToolTip is string&&((string)b.ToolTip).StartsWith(tip));
 if(control==null) throw new Exception("Missing button "+tip);
 return control;
}
static void Press(FrameworkElement root,string tip) {
 FindButton(root,tip).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));root.UpdateLayout();
}
static Button CheckCell(FrameworkElement root,string date,string shortDate,string fullDate,bool compact) {
 var button=FindButton(root,date);
 var tip=(string)button.ToolTip;
 Check(AutomationProperties.GetName(button)==tip);
 var grid=(Grid)button.Content;
 if(shortDate==""){
  Check(!button.IsEnabled&&!tip.Contains("农历")&&Walk<TextBlock>(grid,t=>t.Text==int.Parse(date.Substring(8)).ToString())!=null);
  return button;
 }
 var number=Walk<TextBlock>(button,t=>t.Text==int.Parse(date.Substring(8)).ToString());
 var lunar=Walk<TextBlock>(button,t=>t.Text==shortDate);
 Check(button.IsEnabled&&number!=null&&lunar!=null&&tip.Contains("农历"+fullDate));
 Check(lunar.ActualWidth>=lunar.FontSize*shortDate.Length-1);
 Check(Grid.GetRow(lunar)>Grid.GetRow(number)&&Grid.GetColumn(lunar)==Grid.GetColumn(number));
 Check(lunar.TranslatePoint(new Point(),button).Y>number.TranslatePoint(new Point(),button).Y);
 return button;
}
static void ArrangeMonth(Border border,int width,int height){
 border.Measure(new Size(width,height));border.Arrange(new Rect(0,0,width,height));border.UpdateLayout();
}
static void Check(bool b,[System.Runtime.CompilerServices.CallerLineNumber] int line=0){if(!b) throw new Exception("Month check at "+line);}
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
var months=new[]{new DateTime(2027,1,20),new DateTime(2027,1,20),new DateTime(1901,2,19),
                 new DateTime(2099,12,31),new DateTime(2028,1,1),new DateTime(2025,7,25)};
for(int i=0;i<months.Length;i++){
Ui.Theme(i==1||i==5); w.monthPick=months[i];
bool small=i==0||i>=4;
int width=small?560:760,height=small?422:640;
var view=w.MonthPanel(items);var border=new Border{Child=view,Background=Ui.B("Page")};
ArrangeMonth(border,width,height);
var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
bmp.Render(border);
var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
using(var f=System.IO.File.Create("test/Month"+i+".png"))enc.Save(f);
if(i<=1){
 CheckCell(view,"2026.12.31","廿三","冬月廿三",small);
 CheckCell(view,"2027.01.08","腊月","腊月初一",small);
 var selected=CheckCell(view,"2027.01.20","大寒","腊月十三",small);
 var more=Walk<TextBlock>(selected,t=>t.Text=="+1");
 Check(more!=null&&Grid.GetRow((Grid)more.Parent)==(small?0:1));
 Check(((string)selected.ToolTip).Contains("年会致辞排练"));
 if(!small)Check(Walk<TextBlock>(selected,t=>t.Text=="年会致辞排练")!=null);
}
if(i==2){
 CheckCell(view,"1901.02.18","","",false);
 CheckCell(view,"1901.02.19","春节","正月初一",false);
}
if(i==3){
 CheckCell(view,"2099.12.31","二十","冬月二十",false);
 CheckCell(view,"2100.01.01","","",false);
}
if(i==4){
 CheckCell(view,"2028.01.26","春节","正月初一",true);
 // Six rows need the compact layout at this height, the next month's five fit normally.
 ArrangeMonth(border,560,550);
 CheckCell(view,"2028.02.01","初七","正月初七",true);
 Press(view,"2028.02.01");Check(w.monthPick==new DateTime(2028,2,1));
 ArrangeMonth(border,560,550);
 CheckCell(view,"2028.02.01","初七","正月初七",false);
}
if(i==5){
 Check(Walk<Button>(view,b=>new[]{"农历","公历"}.Contains(b.Content as string))==null);
 CheckCell(view,"2025.07.25","闰六月","闰六月初一",true);
 ArrangeMonth(border,760,640);
 CheckCell(view,"2025.07.25","闰六月","闰六月初一",false);
 ArrangeMonth(border,560,422);
 CheckCell(view,"2025.07.26","初二","闰六月初二",true);
}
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
