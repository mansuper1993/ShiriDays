using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace Shiri {
    internal static class FlowTest {
        static int total;
        static Exception error;
        static Queue<Tuple<string,string,Window>> prompts=new Queue<Tuple<string,string,Window>>();
        static void Check(bool ok,string name){
            if(!ok)throw new Exception(name);
            total++;
        }
        static IEnumerable<Button> Buttons(DependencyObject view){
            var button=view as Button;
            if(button!=null)yield return button;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(view);i++)
                foreach(var b in Buttons(VisualTreeHelper.GetChild(view,i)))yield return b;
        }
        static void Press(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));}
        static T Field<T>(Window details,string name) where T:FrameworkElement{
            return (T)Buttons(details).Single(b=>b.Name=="OpenCalendar").FindName(name);
        }
        static void Expect(string title,string action,Window owner=null){prompts.Enqueue(Tuple.Create(title,action,owner));}
        static void Verify(){
            if(error!=null)throw error;
            Check(prompts.Count==0,"Missing confirmation");
        }
        static void Loaded(object sender,RoutedEventArgs args){
            var w=(Notice)sender;
            w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate{
                try{
                    var info=prompts.Dequeue();
                    Check(w.Opacity==0 && !w.ShowActivated,"invisible fixture");
                    Check(w.Owner==info.Item3,"modal ownership");
                    Check(w.Title.StartsWith(info.Item1),"unexpected dialog "+w.Title);
                    if(w.Owner!=null){
                        var body=(UIElement)w.Owner.Content;
                        var layer=AdornerLayer.GetAdornerLayer(body);
                        Check(layer!=null && layer.GetAdorners(body)!=null,"dimming applied");
                    }
                    Press(Buttons(w).Single(b=>b.Name==info.Item2));
                }catch(Exception problem){
                    if(error==null)error=problem;
                    if(w.IsVisible)w.Close();
                }
            }));
        }
        static void Hidden(Window w){
            w.ShowInTaskbar=w.ShowActivated=false;w.Opacity=0;
            w.WindowStartupLocation=WindowStartupLocation.Manual;w.Top=w.Left=-10000;w.Show();
            w.UpdateLayout();
        }
        static void Run(Application app,string folder){
            // Only in this separate test process. Coercion happens before the first HWND can paint.
            UIElement.OpacityProperty.OverrideMetadata(typeof(Notice),new FrameworkPropertyMetadata(0.0,null,(o,v)=>0.0));
            Window.ShowActivatedProperty.OverrideMetadata(typeof(Notice),new FrameworkPropertyMetadata(false,null,(o,v)=>false));
            Window.ShowInTaskbarProperty.OverrideMetadata(typeof(Notice),new FrameworkPropertyMetadata(false,null,(o,v)=>false));
            EventManager.RegisterClassHandler(typeof(Notice),FrameworkElement.LoadedEvent,new RoutedEventHandler(Loaded));
            Ui.Theme(false);
            var dataPath=Program.DataPath(folder);
            Check(dataPath==Path.Combine(folder,"ShiriDays",Program.Version,"days.json"),"version-specific database");
            Check(StartupSettings.LinkName==Program.AppName+".lnk","version-specific Windows shortcut");
            var bad=Path.Combine(folder,"damaged.json");
            File.WriteAllText(bad,"damaged");
            Expect("无法打开日子库","AcceptAction");
            Check(Program.OpenBook(bad)==null,"unreadable file without a backup");Verify();
            File.WriteAllText(bad+".bak","damaged backup");
            Expect("从备份","AcceptAction");Expect("未能恢复日子","AcceptAction");
            Check(Program.OpenBook(bad)==null && File.ReadAllText(bad)=="damaged" &&
                File.ReadAllText(bad+".bak")=="damaged backup","two unreadable files kept intact");Verify();
            var file=Path.Combine(folder,"fixture.json");
            var sample=Store.Demo(DateTime.Today);sample.Dark=true;
            Store.Save(file,sample);
            Check(Program.EarlyTheme(file),"theme from current database");
            File.Copy(file,file+".bak");
            File.WriteAllText(file,"broken data");
            Check(Program.EarlyTheme(file),"theme from fallback");
            Expect("从备份","CancelAction");
            Check(Program.OpenBook(file)==null && File.ReadAllText(file)=="broken data","cancel recovery");Verify();
            Check(Ui.Dark,"before main window");
            Expect("从备份","AcceptAction");
            var restored=Program.OpenBook(file);Verify();
            Check(restored.Items.Count==5 && Store.Read(file).Dark && Store.Read(file+".bak").Dark,"recovery");
            Check(File.ReadAllText(Directory.GetFiles(folder,"*.unreadable-*").Single())=="broken data","preserve corrupt copy");
            Check(Notice.AllowReplace(null,Path.Combine(folder,"nonexistent.png")),"skip new file confirm");
            Expect("替换已有","CloseAction");Check(!Notice.AllowReplace(null,file),"close replace");Verify();
            Check(!app.Dispatcher.HasShutdownStarted,"startup did not shut down UI");
            var host=new MainWindow(restored,file,true);app.MainWindow=host;
            Hidden(host);
            try{
                var spring=restored.Items.Single(d=>d.Repeat==4);
                var calendar=host.MakeDetails(spring);Hidden(calendar);
                var basis=Field<ComboBox>(calendar,"CalendarBox");
                var frequency=Field<ComboBox>(calendar,"RepeatBox");
                var alert=Field<ComboBox>(calendar,"AlertBox");
                Check(basis.SelectedIndex==1 && frequency.SelectedIndex==1,"load annual lunar schedule");
                Check(!Buttons(calendar).Any(b=>b.Name=="SolarMode"||b.Name=="LunarMode"),"no mode switch");
                basis.SelectedIndex=0;
                frequency.SelectedIndex=2;
                alert.SelectedIndex=2;
                Check(Field<TextBox>(calendar,"DateBox").Text==LunarPicker.Format(spring.Date) &&
                    Field<TextBlock>(calendar,"DatePreview").Text.Contains(Dates.LunarFull(spring.Date)),"two calendars keep the same date");
                Check(spring.Repeat==4 && Store.Read(file).Items.Single(d=>d.Id==spring.Id).Repeat==4,"schedule changes are a preview");
                Press(Buttons(calendar).Single(b=>(b.Content as string)=="取消"));
                Check(!Buttons(calendar).Single(b=>b.Name=="SaveCalendar").IsVisible &&
                    basis.SelectedIndex==1 && frequency.SelectedIndex==1 && alert.SelectedIndex==0,"cancel calendar preview");
                basis.SelectedIndex=0;
                frequency.SelectedIndex=2;
                alert.SelectedIndex=3;
                Press(Buttons(calendar).Single(b=>b.Name=="SaveCalendar"));
                var solar=Store.Read(file).Items.Single(d=>d.Id==spring.Id);
                Check(!calendar.IsVisible && !solar.IsLunar && solar.Frequency==2 && solar.Date==spring.Date && solar.Alert==3,"save schedule in details");
                var again=host.MakeDetails(restored.Items.Single(d=>d.Id==spring.Id));Hidden(again);
                Check(Field<ComboBox>(again,"CalendarBox").SelectedIndex==0 &&
                    Field<ComboBox>(again,"RepeatBox").SelectedIndex==2,"load saved monthly schedule");
                Field<ComboBox>(again,"CalendarBox").SelectedIndex=1;
                Field<ComboBox>(again,"RepeatBox").SelectedIndex=1;
                Field<ComboBox>(again,"AlertBox").SelectedIndex=0;
                Press(Buttons(again).Single(b=>b.Name=="SaveCalendar"));
                Check(Store.Read(file).Items.Single(d=>d.Id==spring.Id).Repeat==4,"restore annual lunar schedule");
                var item=restored.Items.First();
                var focus=host.MakeDetails(item);Hidden(focus);
                var action=Buttons(focus).Single(b=>b.Name=="FocusDay");
                Check(action.IsVisible && !Buttons(focus).Any(b=>(b.Content as string)=="独立悬浮"),"single desktop widget action");
                Press(action);
                Check(!focus.IsVisible&&host.mini!=null&&host.mini.Title.Contains(item.Title),"show day from details");
                host.mini.Close();
                var detail=host.MakeDetails(item);Hidden(detail);
                try{
                    var del=Buttons(detail).Single(b=>(b.Content as string)=="删除");
                    Expect("删除这个日子","CancelAction",detail);Press(del);Verify();
                    Check(detail.IsVisible&&restored.Items.Contains(item)&&Store.Read(file).Items.Count==5,"delete canceled");
                    var body=(UIElement)detail.Content;
                    var shades=AdornerLayer.GetAdornerLayer(body).GetAdorners(body);
                    Check(shades==null||!shades.Any(),"shade removed");
                    Expect("删除这个日子","AcceptAction",detail);Press(del);Verify();
                    Check(!detail.IsVisible&&!restored.Items.Contains(item)&&Store.Read(file).Items.Count==4,"delete confirmed");
                }finally{if(detail.IsVisible)detail.Close();}
                var p=host.MakeSettings();Hidden(p);
                Expect("测试报错","CloseAction",p);Notice.Warn(host,"测试报错","嵌套窗口");Verify();
                Check(p.IsVisible&&p.IsEnabled,"return to settings");
                Press(Buttons(p).Single(b=>b.Name=="SheetClose"));Check(!p.IsVisible,"close sheet");
            }finally{host.Close();}
        }
        [STAThread]
        public static int Main(){
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"flow-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try{Run(app,folder);Console.WriteLine("PASS "+total+" dialog flow checks");return 0;}
            catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
            finally{app.Shutdown();foreach(string path in Directory.GetFiles(folder))File.Delete(path);Directory.Delete(folder);}
        }
    }
}
