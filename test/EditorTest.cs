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
 static void Check(bool v,[System.Runtime.CompilerServices.CallerLineNumber] int line=0) {if(!v)throw new Exception("Editor check failed on line "+line);}
 static T Desc<T>(DependencyObject d,Func<T,bool> check) where T:FrameworkElement {
   if(d is T&&check((T)d))return (T)d;
   for(int k=0;k<VisualTreeHelper.GetChildrenCount(d);k++){var r=Desc<T>(VisualTreeHelper.GetChild(d,k),check);if(r!=null)return r;}
   return null;
 }
 static void Idle(){box.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
 static T Pick<T>(string name) where T:FrameworkElement {
   var child=Desc<T>(Field<Popup>("Picker").Child,e=>e.Name==name);
   if(child==null)throw new Exception("Missing picker element "+name);
   return child;
 }
 static void Press(string name){
   Pick<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Idle();
 }
 static TextBlock CheckDay(Calendar cal,DateTime date,string shortText,string full){
  var cell=Desc<CalendarDayButton>(cal,d=>d.DataContext is DateTime&&(DateTime)d.DataContext==date);
  Check(cell!=null&&cell.IsEnabled);
  var label=(TextBlock)cell.Template.FindName("Lunar",cell);
  Check(label.Text==shortText&&label.ActualWidth>=shortText.Length*11&&label.ActualHeight>0);
  Check((cell.ToolTip as string??"").Contains("农历"+full));
  Check(System.Windows.Automation.AutomationProperties.GetName(cell).Contains("农历"+full));
  if(cell.IsSelected)Check(label.Foreground==Ui.B("BrandOn"));
  return label;
 }
 static void CheckDates(DateTime value){
  var input=Field<TextBox>("DateBox");
  var preview=Field<TextBlock>("DatePreview");
  var weekday=Desc<TextBlock>(Field<Border>("DateField"),t=>t.Name=="Weekday");
  Check(!input.IsReadOnly&&input.Text==LunarPicker.Format(value));
  Check(preview.IsVisible&&preview.Text.Replace(" ","").Contains(Dates.LunarFull(value)));
  Check(weekday.IsVisible&&weekday.Text=="周"+"日一二三四五六"[(int)value.DayOfWeek]);
 }
 static Rect DateBounds(string name){
  var root=Field<Border>("DateField");
  var control=Desc<FrameworkElement>(root,c=>c.Name==name);
  return control.TransformToVisual(root).TransformBounds(new Rect(control.RenderSize));
 }
 static void CheckDateRow(bool stacked){
  var area=DateBounds("DateArea");
  var solar=DateBounds("DateBox");
  var lunar=DateBounds("DatePreview");
  var weekday=DateBounds("Weekday");
  var icon=DateBounds("OpenCalendar");
  Check(area.Contains(solar)&&area.Contains(lunar)&&area.Contains(weekday)&&area.Contains(icon));
  Check(weekday.Left>=solar.Right && Math.Abs(weekday.Top+weekday.Height/2-solar.Top-solar.Height/2)<=1);
  Check(lunar.Right<=icon.Left && Math.Abs(icon.Top+icon.Height/2-area.Top-area.Height/2)<=1);
  if(stacked)Check(lunar.Top>=solar.Bottom && Math.Abs(lunar.Left-solar.Left)<=3);
  else Check(weekday.Right<lunar.Left && Math.Abs(lunar.Top+ lunar.Height/2-solar.Top-solar.Height/2)<=1);
 }
 static void CheckDateLayout(){
  string[] names={"CalendarBox","RepeatBox","DatePreview","DateBox","OpenCalendar"};
  var light=new Rect[names.Length];
  var pair=new RenderTargetBitmap(1308,252,144,144,PixelFormats.Pbgra32);
  foreach(bool dark in new[]{false,true}){
   Ui.Theme(dark);
   var day=new DayItem{Title="冬日相聚",Date=new DateTime(2026,12,28),Category="纪念日",Cover="spring",Repeat=4};
   box=new Editor(day){Width=954,WindowStartupLocation=WindowStartupLocation.Manual,Left=-5000,Top=-5000,ShowActivated=false,Opacity=0};
   try{
    box.Show();Idle();
    var root=(FrameworkElement)box.Content;
    Save(dark?"uniform-dark":"uniform-light",root);
    CheckDates(day.Date);
    Check(Field<Button>("SolarMode")==null&&Field<Button>("LunarMode")==null);
    Check(Desc<Button>(root,b=>b.Content as string=="公历"||b.Content as string=="阳历"||b.Content as string=="农历")==null);
    var bounds=new Rect[names.Length];
    for(int j=0;j<names.Length;j++){
     var control=Field<FrameworkElement>(names[j]);
     Check(control.IsVisible&&control.ActualWidth>0&&control.ActualHeight>0);
     var r=bounds[j]=control.TransformToVisual(root).TransformBounds(new Rect(control.RenderSize));
     if(!dark)light[j]=r;
     else if(Math.Abs(r.X-light[j].X)>1 || Math.Abs(r.Y-light[j].Y)>1 ||
             Math.Abs(r.Width-light[j].Width)>1 || Math.Abs(r.Height-light[j].Height)>1)
      throw new Exception(names[j]+" differs across themes: "+light[j]+" / "+r);
    }
    Check(!bounds[0].IntersectsWith(bounds[1])&&bounds[0].Top>=bounds[3].Bottom&&bounds[1].Top>=bounds[3].Bottom);
    CheckDateRow(false);
    var calendar=Field<ComboBox>("CalendarBox");
    var repeat=Field<ComboBox>("RepeatBox");
    calendar.SelectedIndex=0;Idle();
    var row=(FrameworkElement)Field<Border>("DateField").Child;
    var visual=new DrawingVisual();
    using(var drawing=visual.RenderOpen()){
     double x=dark?436:0;
     drawing.DrawRectangle(Ui.B("Panel"),null,new Rect(x,0,436,168));
     drawing.DrawRectangle(new VisualBrush(row),null,new Rect(x+25,22,row.ActualWidth,row.ActualHeight));
    }
    pair.Render(visual);
    for(int frequency=0;frequency<4;frequency++){
     repeat.SelectedIndex=frequency;
     for(int basis=0;basis<2;basis++){
      calendar.SelectedIndex=basis;Idle();
      Check(calendar.IsEnabled&&repeat.IsEnabled&&calendar.SelectedIndex==basis&&repeat.SelectedIndex==frequency);
      CheckDates(day.Date);
     }
    }
   }finally{box.Close();}
  }
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(pair));
  using(var file=File.Create("test/Editor-date-styles.png"))encoder.Save(file);
 }
 static void CheckCategoryDefaults(){
  Ui.Theme(false);
  foreach(var category in Ui.Categories){
   int expected=category=="生日"||category=="纪念日"||category=="节日"?1:0;
   var draft=DayItem.NewDay(DateTime.Today,category);
   Check(!draft.IsLunar && draft.Frequency==expected);
  }
  var day=DayItem.NewDay(DateTime.Today.AddDays(2),"生活");
  box=new Editor(day){WindowStartupLocation=WindowStartupLocation.Manual,Left=-5000,Top=-5000,ShowActivated=false,Opacity=0};
  try{
   box.Show();Idle();
   var category=Field<ComboBox>("CategoryBox");
   var repeat=Field<ComboBox>("RepeatBox");
   var calendar=Field<ComboBox>("CalendarBox");
   var hint=Field<TextBlock>("RepeatHint");
   Check(Desc<TextBlock>((FrameworkElement)box.Content,t=>t.Text.Contains("运行时提醒"))==null);
   calendar.SelectedIndex=1;
   foreach(var name in new[]{"生日","学习","纪念日","工作","节日","旅行","生活"}){
    category.SelectedItem=name;
    Check(repeat.SelectedIndex==DayItem.DefaultFrequency(name) && calendar.SelectedIndex==1);
    Check(hint.Text=="" && day.Category=="生活" && day.Repeat==0);
   }
   repeat.SelectedIndex=2;
   category.SelectedItem="生日";Check(repeat.SelectedIndex==2);
   category.SelectedItem="工作";Check(repeat.SelectedIndex==2);
   repeat.SelectedIndex=0;
   category.SelectedItem="节日";Check(repeat.SelectedIndex==0);
  }finally{box.Close();}
  day.Title="已有日子";day.SetSchedule(true,3);
  box=new Editor(day){WindowStartupLocation=WindowStartupLocation.Manual,Left=-5000,Top=-5000,ShowActivated=false,Opacity=0};
  try{
   box.Show();Idle();
   Field<ComboBox>("CategoryBox").SelectedItem="生日";
   Check(Field<ComboBox>("RepeatBox").SelectedIndex==3 && Field<ComboBox>("CalendarBox").SelectedIndex==1);
  }finally{box.Close();}
 }
 [STAThread] public static void Main(){
  var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
  try{
    CheckDateLayout();
    CheckCategoryDefaults();
    var photo=Looks.LoadPhoto("src/peaks.png");
    var other=Looks.LoadPhoto("src/dusk.png");
    for(int i=0;i<18;i++){
     Ui.Theme(i==1||i==8||i==10);
     var obj=i==0?DayItem.NewDay(DateTime.Today,"生活"):new DayItem();
     if(i!=0){obj.Title="在春天去海边走走";obj.Note="记得带上胶片相机，记录第一朵浪花。";obj.Pinned=true;obj.Cover="spring";obj.Category="旅行";obj.Alert=3;obj.Repeat=4;obj.Date=DateTime.Today.AddDays(-365);}
     obj.LastAlert="hello";
     if(i==1)obj.Date=new DateTime(2026,12,28);
     if(i==4){obj.Note=new string('字',3999)+"。";obj.Title=new string('测',120);}
     if(i>=8 && i<14){obj.StyleId="photo";obj.Photo=photo;obj.PhotoX=24;obj.PhotoY=78;obj.PhotoZoom=192;}
     if(i>=14){obj.Date=new DateTime(2025,6,25);obj.Repeat=1;}
     if(i==12){obj.Photo=new byte[]{2,3,7};}
     box=new Editor(obj){WindowStartupLocation=WindowStartupLocation.Manual,Left=-5000,Top=-5000,ShowActivated=false,Opacity=0};
     if(i==2)box.MaxHeight=435;
     if(i==5){box.Width=365;box.MaxHeight=640;}
     if(i==10){box.Width=540;box.MaxHeight=622;}
     Exception error=null;
     box.ContentRendered+=delegate{
      if(box==null)return;
      box.Dispatcher.InvokeAsync(delegate{
       try {
        var root=(FrameworkElement)box.Content;
        Save(i.ToString(),root);
        var repeat=Field<ComboBox>("RepeatBox");
        var calendar=Field<ComboBox>("CalendarBox");
        var date=Field<TextBox>("DateBox");
        Check(calendar.Items.Count==2 && (string)calendar.Items[0]=="阳历" && (string)calendar.Items[1]=="农历");
        Check(repeat.Items.Count==4 && (string)repeat.Items[0]=="不重复" && (string)repeat.Items[1]=="每年" &&
              (string)repeat.Items[2]=="每月" && (string)repeat.Items[3]=="每周");
        Check(repeat.SelectedIndex==obj.Frequency && calendar.SelectedIndex==(obj.IsLunar?1:0));
        CheckDates(obj.Date);
        if(i==1||i==3||i==5||i==7)calendar.SelectedIndex=0;
        if(i==0){ Click("Save");Check(Field<TextBlock>("TitleError").Text!="");Field<TextBox>("NameBox").Text="第一项";Field<TextBox>("DateBox").Text="2027-2-29";Click("Save");Check(obj.Title=="");Field<TextBox>("DateBox").Text="2028-2-29";Field<ComboBox>("AlertBox").SelectedIndex=3;Field<RadioButton>("Art2").IsChecked=true;}
        if(i==1 || i==0) {
         Click("OpenCalendar");
         box.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
         var popup=Field<Popup>("Picker");
         Save("cal"+i,(FrameworkElement)popup.Child);
         var cal=Field<Calendar>("Days");
         Check(cal.FirstDayOfWeek==DayOfWeek.Monday);
         Check(Desc<Button>(popup.Child,b=>b.Content as string=="农历"||b.Content as string=="公历"||b.Content as string=="阳历")==null);
         Check(Desc<Button>(root,b=>b.Content as string=="今天"||b.Content as string=="明天")==null);
         string original=Field<TextBox>("DateBox").Text;
         DateTime onOpen=cal.DisplayDate;
         cal.DisplayDate=new DateTime(2025,7,25);Idle();
         CheckDay(cal,new DateTime(2025,7,25),"闰六月","闰六月初一");
         CheckDay(cal,new DateTime(2025,7,26),"初二","闰六月初二");
         Save("leap"+i,(FrameworkElement)popup.Child);
         cal.DisplayDate=new DateTime(2026,2,17);Idle();
         CheckDay(cal,new DateTime(2026,2,17),"春节","正月初一");
         CheckDay(cal,new DateTime(2026,2,16),"除夕","腊月廿九");
         Check(popup.IsOpen&&Field<TextBox>("DateBox").Text==original);
         cal.DisplayDate=onOpen;
         cal.DisplayMode=CalendarMode.Year;Idle();
         Save("year"+i,(FrameworkElement)popup.Child);
         cal.DisplayMode=CalendarMode.Decade;Idle();
         Save("decade"+i,(FrameworkElement)popup.Child);
         cal.DisplayMode=CalendarMode.Month;Idle();
         if(i==0){
           CheckDay(cal,new DateTime(2028,2,29),"初五","二月初五");
           var lunarLabel=CheckDay(cal,new DateTime(2028,2,14),"情人节","正月二十");
           lunarLabel.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=Mouse.PreviewMouseUpEvent});
           Idle();Check(!popup.IsOpen);Check(Field<TextBox>("DateBox").Text=="2028-02-14");
           CheckDates(new DateTime(2028,2,14));
           Field<TextBox>("DateBox").Text="20280229";
         } else {
           cal.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(cal),Environment.TickCount,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent});
           Idle();Check(!popup.IsOpen&&Field<TextBox>("DateBox").Text==original);
           calendar.SelectedIndex=1;Idle();CheckDates(obj.Date);
           Click("OpenCalendar");Idle();Save("lunar-dark",(FrameworkElement)popup.Child);
           Check(cal.DisplayDate==obj.Date && cal.SelectedDate==obj.Date);
           CheckDay(cal,new DateTime(2026,12,7),"大雪","十月廿九");
           CheckDay(cal,new DateTime(2026,12,22),"冬至","冬月十四");
           CheckDay(cal,new DateTime(2026,12,25),"圣诞节","冬月十七");
           CheckDay(cal,new DateTime(2026,12,28),"二十","冬月二十");
           Save("reference",(FrameworkElement)popup.Child);
           cal.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(cal),Environment.TickCount,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent});
           Idle();Check(!popup.IsOpen);CheckDates(obj.Date);
         }
         var combo=Field<ComboBox>("CategoryBox");combo.IsDropDownOpen=true;box.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
         var list=(Popup)combo.Template.FindName("PART_Popup",combo);
         Save("cat"+i,(FrameworkElement)list.Child);
         combo.IsDropDownOpen=false;
        }
        if(i==2){Field<TextBox>("NameBox").Text="不要保存";box.Close();return;}
        if(i==3){Field<ComboBox>("RepeatBox").SelectedIndex=1;Field<TextBox>("DateBox").Text="1901-02-19";}
        if(i==5){CheckDateRow(true);var dt=Field<TextBox>("DateBox");dt.Text="1901-02-18";Click("Save");Check(obj.LastAlert=="hello");
                 Idle();Save("narrow-invalid",root);
                 var status=Desc<TextBlock>(root,t=>t.Name=="DateStatus");
                 Check(status!=null && status.Text.Contains("1901-02-19") && status.ActualHeight>0 &&
                     status.TranslatePoint(new Point(status.ActualWidth,0),root).X<=root.ActualWidth);
                 var cycle=repeat.TransformToVisual(root).TransformBounds(new Rect(repeat.RenderSize));
                 var basis=calendar.TransformToVisual(root).TransformBounds(new Rect(calendar.RenderSize));
                 Check(cycle.Width>0&&basis.Width>0&&cycle.Right<=root.ActualWidth&&basis.Right<=root.ActualWidth&&!cycle.IntersectsWith(basis));
                 dt.Text="2100-01-01";Click("Save");Check(obj.LastAlert=="hello");dt.Text="2099年12月31日"; }
        if(i==6){
         foreach(var k in new[]{4,5,6}){
          Field<RadioButton>("Art"+k).IsChecked=true;Idle();Save("theme"+k,root);
          Check(repeat.SelectedIndex==1&&calendar.SelectedIndex==1);CheckDates(obj.Date);
          Check((string)Field<ComboBox>("CategoryBox").SelectedItem=="旅行");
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
        if(i>=14){
         calendar.SelectedIndex=1;Idle();
         CheckDates(obj.Date);Check(repeat.SelectedIndex==1 && obj.Repeat==1);
         Click("OpenCalendar");Idle();
         Check(Pick<Button>("Today").IsEnabled && Pick<Button>("Tomorrow").IsEnabled);
         if(i==14){
          var cal=Field<Calendar>("Days");
          Check(cal.SelectedDate==obj.Date);
          cal.DisplayDate=cal.SelectedDate.Value.AddMonths(1);
          cal.SelectedDate=cal.DisplayDate;Idle();
          Save("lunar",(FrameworkElement)Field<Popup>("Picker").Child);
          cal.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(cal),Environment.TickCount,Key.Enter){RoutedEvent=Keyboard.PreviewKeyDownEvent});
          Idle();
          Check(!Field<Popup>("Picker").IsOpen && calendar.SelectedIndex==1);
          CheckDates(new DateTime(2025,7,25));
          repeat.SelectedIndex=2;Idle();
          Check(Field<TextBlock>("RepeatHint").Text.Contains("农历"));
          calendar.SelectedIndex=0;Check(date.Text=="2025-07-25" && repeat.SelectedIndex==2);
          calendar.SelectedIndex=1;Idle();CheckDates(new DateTime(2025,7,25));Save("leap-monthly",root);
         }else if(i==15){Press("Today");repeat.SelectedIndex=0;}
         else if(i==16){Press("Tomorrow");repeat.SelectedIndex=3;}
         else {Press("Tomorrow");calendar.SelectedIndex=0;CheckDates(DateTime.Today.AddDays(1));}
        }
        Click("Save");
       } catch(Exception ex) {error=ex;box.Close();}
      },DispatcherPriority.ContextIdle);
     };
     bool? result=box.ShowDialog();
     if(error!=null)throw error;
     Check((result==true)==(i!=2&&i!=8));
     if(i==0)Check(obj.Title=="第一项" && obj.Alert==3 && obj.Cover=="dusk" && obj.Date==new DateTime(2028,2,29) && obj.Repeat==0);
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
     if(i==14)Check(obj.IsLunar&&obj.Frequency==2&&obj.Date==new DateTime(2025,7,25));
     if(i==15)Check(obj.IsLunar&&obj.Frequency==0&&obj.Date==DateTime.Today);
     if(i==16)Check(obj.IsLunar&&obj.Frequency==3&&obj.Date==DateTime.Today.AddDays(1));
     if(i==17)Check(!obj.IsLunar&&obj.Frequency==1&&obj.Date==DateTime.Today.AddDays(1));
     Check(obj.LastAlert==((i==1||i==2||i==4||i==6||(i>=8&&i<14))?"hello":""));
    }
    Console.WriteLine("ALL PASS");
  } catch(Exception ex) {Console.WriteLine(ex);Environment.ExitCode=1;}
  app.Shutdown();
 }
}
