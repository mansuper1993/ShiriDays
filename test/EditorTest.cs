using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Shiri;
public class EditorTest {
 static Editor box;
 static T Field<T>(string name) where T: FrameworkElement { return (T)((FrameworkElement)box.Content).FindName(name); }
 static void Save(string target,FrameworkElement e){
  e.UpdateLayout();
  int w=(int)Math.Ceiling(e.ActualWidth),h=(int)Math.Ceiling(e.ActualHeight);
  Console.WriteLine("{0} {1}x{2}",target,w,h);
  var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
  bmp.Render(e);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
  using(var file=File.Create("test/Editor-"+target+".png"))enc.Save(file);
 }
 static void Click(string name) {
  Field<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 }
 static void Check(bool v) {if(!v)throw new Exception("failure");}
 static T Desc<T>(DependencyObject d,Func<T,bool> check) where T:FrameworkElement {
   if(d is T&&check((T)d))return (T)d;
   for(int k=0;k<VisualTreeHelper.GetChildrenCount(d);k++){var r=Desc<T>(VisualTreeHelper.GetChild(d,k),check);if(r!=null)return r;}
   return null;
 }
 static void Idle(){box.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
 static TextBlock CheckDay(Calendar cal,DateTime date,string shortText,string full){
  var cell=Desc<CalendarDayButton>(cal,d=>d.DataContext is DateTime&&(DateTime)d.DataContext==date);
  Check(cell!=null&&cell.IsEnabled);
  var label=(TextBlock)cell.Template.FindName("Lunar",cell);
  Check(label.Text==shortText&&label.ActualWidth>=shortText.Length*11&&label.ActualHeight>0);
  Check((cell.ToolTip as string??"").Contains("农历"+full));
  Check(System.Windows.Automation.AutomationProperties.GetName(cell).Contains("农历"+full));
  if(cell.IsSelected)Check(label.Foreground==Ui.B("BrandOn"));
  else if(shortText.EndsWith("月"))Check(label.Foreground==Ui.B("Brand"));
  return label;
 }
 [STAThread] public static void Main(){
  var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
  try{
    var photo=Looks.LoadPhoto("src/peaks.png");
    var other=Looks.LoadPhoto("src/dusk.png");
    for(int i=0;i<14;i++){
     Ui.Theme(i==1||i==8||i==10);
     var obj=new DayItem();
     if(i!=0){obj.Title="在春天去海边走走";obj.Note="记得带上胶片相机，记录第一朵浪花。";obj.Pinned=true;obj.Cover="spring";obj.Category="旅行";obj.Alert=3;obj.Repeat=4;obj.Date=DateTime.Today.AddDays(-365);}
     obj.LastAlert="hello";
     if(i==4){obj.Note=new string('字',3999)+"。";obj.Title=new string('测',120);}
     if(i>=8){obj.StyleId="photo";obj.Photo=photo;obj.PhotoX=24;obj.PhotoY=78;obj.PhotoZoom=192;}
     if(i==12){obj.Photo=new byte[]{2,3,7};}
     box=new Editor(obj){WindowStartupLocation=WindowStartupLocation.Manual,Left=-5000,Top=-5000,ShowActivated=false,Opacity=0};
     if(i==2)box.MaxHeight=435;
     if(i==10){box.Width=540;box.MaxHeight=622;}
     Exception error=null;
     box.ContentRendered+=delegate{
      if(box==null)return;
      box.Dispatcher.InvokeAsync(delegate{
       try {
        var root=(FrameworkElement)box.Content;
        Save(i.ToString(),root);
        if(i==0){ Click("Save");Check(Field<TextBlock>("TitleError").Text!="");Field<TextBox>("NameBox").Text="第一项";Field<TextBox>("DateBox").Text="2027-2-29";Click("Save");Check(obj.Title=="");Field<TextBox>("DateBox").Text="2028-2-29";Field<ComboBox>("AlertBox").SelectedIndex=3;Field<RadioButton>("Art2").IsChecked=true;}
        if(i==1 || i==0) {
         Click("OpenCalendar");
         box.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
         var popup=Field<Popup>("Picker");
         Save("cal"+i,(FrameworkElement)popup.Child);
         var cal=Field<Calendar>("Days");
         string original=Field<TextBox>("DateBox").Text;
         DateTime onOpen=cal.DisplayDate;
         cal.DisplayDate=new DateTime(2025,7,25);Idle();
         CheckDay(cal,new DateTime(2025,7,25),"闰六月","闰六月初一");
         CheckDay(cal,new DateTime(2025,7,26),"初二","闰六月初二");
         Save("leap"+i,(FrameworkElement)popup.Child);
         cal.DisplayDate=new DateTime(2026,2,17);Idle();
         CheckDay(cal,new DateTime(2026,2,17),"正月","正月初一");
         CheckDay(cal,new DateTime(2026,2,16),"廿九","腊月廿九");
         Check(popup.IsOpen&&Field<TextBox>("DateBox").Text==original);
         cal.DisplayDate=onOpen;
         cal.DisplayMode=CalendarMode.Year;Idle();
         Save("year"+i,(FrameworkElement)popup.Child);
         cal.DisplayMode=CalendarMode.Decade;Idle();
         Save("decade"+i,(FrameworkElement)popup.Child);
         cal.DisplayMode=CalendarMode.Month;Idle();
         if(i==0){
           CheckDay(cal,new DateTime(2028,2,29),"初五","二月初五");
           var lunarLabel=CheckDay(cal,new DateTime(2028,2,14),"二十","正月二十");
           lunarLabel.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=Mouse.PreviewMouseUpEvent});
           Idle();Check(!popup.IsOpen);Check(Field<TextBox>("DateBox").Text=="2028-02-14");
           Check(Field<TextBlock>("DatePreview").Text.Contains("农历正月二十"));
           Field<TextBox>("DateBox").Text="20280229";
         } else {
           cal.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(cal),Environment.TickCount,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent});
           Idle();Check(!popup.IsOpen&&Field<TextBox>("DateBox").Text==original);
         }
         var combo=Field<ComboBox>("CategoryBox");combo.IsDropDownOpen=true;box.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
         var list=(Popup)combo.Template.FindName("PART_Popup",combo);
         Save("cat"+i,(FrameworkElement)list.Child);
         combo.IsDropDownOpen=false;
        }
        if(i==2){Field<TextBox>("NameBox").Text="不要保存";box.Close();return;}
        if(i==3){Field<ComboBox>("RepeatBox").SelectedIndex=1;Field<TextBox>("DateBox").Text="1901-02-19";}
        if(i==5){var dt=Field<TextBox>("DateBox");dt.Text="1901-02-18";Click("Save");Check(obj.LastAlert=="hello");
                 dt.Text="2100-01-01";Click("Save");Check(obj.LastAlert=="hello");dt.Text="2099年12月31日"; }
        if(i==6){
         foreach(var k in new[]{4,5,6}){
          Field<RadioButton>("Art"+k).IsChecked=true;Idle();Save("theme"+k,root);
          Check(Field<ComboBox>("RepeatBox").SelectedIndex==4);Check((string)Field<ComboBox>("CategoryBox").SelectedItem=="旅行");
         }
        }
        if(i==7){
         box.UsePhoto(other);Field<Slider>("PhotoZoom").Value=175;Field<Slider>("PhotoX").Value=20;Field<Slider>("PhotoY").Value=72;
         Field<TextBox>("NameBox").Text="用一张照片记录远方";Field<TextBox>("DateBox").Text="2027-12-10";Idle();Save("photo",root);
         Check(Desc<TextBlock>(Field<Border>("CardPreview"),t=>t.Text=="用一张照片记录远方")!=null);
         Check(Desc<TextBlock>(Field<Border>("CardPreview"),t=>t.Text.Contains("2027.12.10"))!=null);
         Check(obj.Photo==null&&obj.StyleId=="");
        }
        if(i==8){Click("RemovePhoto");Check(Field<RadioButton>("Art3").IsChecked==true);box.Close();return;}
        if(i==9){Field<RadioButton>("Art4").IsChecked=true;}
        if(i==10){
         var scroll=Field<ScrollViewer>("Scroll");scroll.ScrollToBottom();Idle();Save("narrow",root);
         Check(scroll.ScrollableHeight>0);Check(Field<Button>("Save").IsVisible);
         Click("ResetPhoto");Idle();Check(Field<Slider>("PhotoZoom").Value==100&&Field<Slider>("PhotoX").Value==50);
        }
        if(i==11){box.UsePhoto(other);Field<RadioButton>("Art0").IsChecked=true;Field<RadioButton>("Art7").IsChecked=true;Check(obj.Photo==photo);}
        if(i==12){Check(Field<TextBlock>("PhotoError").Text.Length>0);box.UsePhoto(photo);Check(Field<TextBlock>("PhotoError").Text.Length==0);}
        if(i==13){Click("RemovePhoto");}
        Click("Save");
       } catch(Exception ex) {error=ex;box.Close();}
      },DispatcherPriority.ContextIdle);
     };
     bool? result=box.ShowDialog();
     if(error!=null)throw error;
     Check((result==true)==(i!=2&&i!=8));
     if(i==0)Check(obj.Title=="第一项" && obj.Alert==3 && obj.Cover=="dusk" && obj.Date==new DateTime(2028,2,29));
     if(i==2)Check(obj.Title!="不要保存");
     if(i==4)Check(obj.Title.Length==120 && obj.Note.Length==4000);
     if(i==5)Check(obj.Date==new DateTime(2099,12,31));
     if(i==6)Check(obj.StyleId=="exam"&&obj.Category=="旅行"&&obj.Repeat==4&&obj.Photo==null);
     if(i==7)Check(obj.StyleId=="photo"&&obj.Photo==other&&obj.PhotoZoom==175&&obj.PhotoX==20&&obj.PhotoY==72);
     if(i==8)Check(obj.StyleId=="photo"&&obj.Photo==photo&&obj.PhotoX==24&&obj.PhotoY==78&&obj.PhotoZoom==192);
     if(i==9)Check(obj.StyleId=="love"&&obj.Photo==null&&obj.PhotoX==50&&obj.PhotoZoom==100);
     if(i==10)Check(obj.StyleId=="photo"&&obj.Photo==photo&&obj.PhotoX==50&&obj.PhotoY==50&&obj.PhotoZoom==100);
     if(i==11)Check(obj.StyleId=="photo"&&obj.Photo==other&&obj.PhotoZoom==100);
     if(i==12)Check(obj.StyleId=="photo"&&obj.Photo==photo);
     if(i==13)Check(obj.StyleId==""&&obj.Photo==null&&obj.Cover=="spring");
     Check(obj.LastAlert==((i==1||i==2||i==4||i==6||i>=8)?"hello":""));
    }
    Console.WriteLine("ALL PASS");
  } catch(Exception ex) {Console.WriteLine(ex);Environment.ExitCode=1;}
  app.Shutdown();
 }
}
