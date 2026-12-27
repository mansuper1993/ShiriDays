using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Shiri
{
    internal static class VisitUiTest
    {
        static string output;
        static int checks;
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
            checks++;
        }
        static T Find<T>(DependencyObject root,string name) where T : FrameworkElement
        {
            var elem = root as T;
            if(elem!=null && elem.Name==name)return elem;
            foreach(var kid in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            {
                var result=Find<T>(kid,name);
                if(result!=null)return result;
            }
            return null;
        }
        static void Click(DependencyObject parent,string name)
        {
            ((Window)parent).UpdateLayout();
            var b=Find<Button>(parent,name);
            Check(b!=null && b.IsEnabled && b.IsVisible,name+" accessible");
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        static void Hide(Window w)
        {
            w.WindowStartupLocation=WindowStartupLocation.Manual;
            w.Left=w.Top=-10000;w.Opacity=0;
            w.ShowInTaskbar=w.Topmost=w.ShowActivated=false;
        }
        static void Shot(Window w,string name)
        {
            w.UpdateLayout();
            w.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
            w.UpdateLayout();
            var frame=w.Template==null?null:w.Template.FindName("SheetFrame",w) as FrameworkElement;
            var v=frame??(FrameworkElement)w.Content;
            var target=new RenderTargetBitmap((int)(v.ActualWidth+v.Margin.Left+v.Margin.Right),(int)(v.ActualHeight+v.Margin.Top+v.Margin.Bottom),96,96,PixelFormats.Pbgra32);
            var bg=new DrawingVisual();
            using(var dc=bg.RenderOpen())dc.DrawRectangle(w.Background,null,new Rect(v.RenderSize));
            target.Render(bg);target.Render(v);
            using(var s=File.Create(Path.Combine(output,name+".png")))VisitArt.WritePng(s,target);
        }
        static VisitPlan Make(int p,int age,int times,int unit=0)
        {
            return new VisitPlan {Person=p,Start=DateTime.Today,Age=age,Until=85,Times=times,Period=unit};
        }
        static void Test()
        {
            string data=Path.Combine(output,Guid.NewGuid().ToString("N")+".json");
            var w=new MainWindow(Store.Demo(DateTime.Today),data,true);
            Hide(w);w.Width=1020;w.Height=782;w.Show();
            try
            {
                Click(w,"OpenVisits");
                Check(w.showVisits&&!w.hero.IsVisible && w.monthArea.IsVisible,"page replaces list");
                Shot(w,"example");
                Check(!File.Exists(data+".visits"),"example does not write data");
                Check(Find<TextBlock>(w,"VisitCount").Text=="50","labeled example");
                Exception dialogFailure=null;
                w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate{
                    var dlg=w.OwnedWindows.OfType<VisitEditor>().FirstOrDefault();
                    if(dlg==null){dialogFailure=new Exception("Editor unavailable");return;}
                    try
                    {
                        Check(!Find<Button>(dlg,"VisitSave").IsEnabled,"no guessed age");
                        Find<TextBox>(dlg,"VisitAge").Text="64";
                        Find<TextBox>(dlg,"VisitTimes").Text="2";
                        Check(Find<TextBlock>(dlg,"VisitEstimate").Text=="42","live annual estimate");
                        Click(dlg,"VisitPeriod1");
                        Check(Find<TextBlock>(dlg,"VisitEstimate").Text=="504","monthly estimate");
                        Click(dlg,"VisitPeriod0");
                        Find<TextBox>(dlg,"VisitUntil").Text="64";
                        Check(!Find<Button>(dlg,"VisitSave").IsEnabled,"reject invalid age");
                        Find<TextBox>(dlg,"VisitUntil").Text="85";
                        Shot(dlg,"editor");
                        Click(dlg,"VisitSave");
                    }
                    catch(Exception e){dialogFailure=e;dlg.Close();}
                }));
                Click(w,"VisitPerson0");
                if(dialogFailure!=null)throw dialogFailure;
                var plans=VisitStore.Load(data);
                Check(plans[0]!=null && plans[0].Age==64 && plans[0].Remaining(DateTime.Today)==42,"save member");
                Check(!File.Exists(data),"original book untouched");
                plans[1]=Make(1,66,2);
                plans[2]=Make(2,79,3);
                plans[3]=Make(3,81,2);
                plans[4]=Make(4,77,2);
                plans[5]=Make(5,80,3);
                VisitStore.Save(data,plans);
                w.Refresh();Shot(w,"family");
                Check(Find<TextBlock>(w,"VisitCount").Text=="42","readback");
                var scroll=Find<ScrollViewer>(w,"VisitScroll");
                Check(scroll.ScrollableHeight<1,"regular size shows whole panel");
                Click(w,"VisitPerson4");
                Check(Find<TextBlock>(w,"VisitCount").Text=="16","switch to grandmother");
                Click(w,"FloatVisit");
                var widget=w.detached["visit:4"];
                Shot(widget,"widget");
                Check(Find<TextBlock>(widget,"VisitMiniCount").Text=="16","widget count");
                w.ReconcileWindows();
                Check(w.detached.ContainsKey("visit:4"),"not an orphaned day");
                widget.TogglePlain();widget.ToggleInk();
                Check(WindowLayout.Read(data,w.book).Entries["visit:4"].Open,"restorable window");
                widget.TogglePlain();
                Click(w,"VisitPerson0");Click(w,"FloatVisit");
                Check(w.detached.Count==2,"separate desktop visits");
                w.exiting=true;w.CloseDetached();w.exiting=false;
                w.layoutState=WindowLayout.Read(data,w.book);
                w.RestoreDetached();Check(w.detached.Count==2,"restore live panels");
                w.CloseDetached();
                Check(w.detached.Count==0 && !WindowLayout.Read(data,w.book).Entries["visit:0"].Open,"dismiss widgets");
                Click(w,"VisitPerson4");
                var poster=VisitArt.Poster(plans[4],DateTime.Today);
                Check(poster.PixelWidth==1760&&poster.PixelHeight>1000,"poster resolution");
                using(var stream=File.Create(Path.Combine(output,"poster.png")))VisitArt.WritePng(stream,poster);
                using(var stream=File.Create(Path.Combine(output,"badge.ico")))VisitArt.WriteIcon(stream,plans[4],DateTime.Today);
                using(var stream=File.OpenRead(Path.Combine(output,"badge.ico")))
                {
                    var icon=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    Check(icon.Frames.Count==7&&icon.Frames.Max(f=>f.PixelWidth)==256,"Windows icon frames");
                }
                var dialog=w.VisitExportWindow(plans[4]);
                Hide(dialog);dialog.Show();
                try{Shot(dialog,"export");Check(Find<Button>(dialog,"SaveVisitIcon").IsVisible,"icon export");}
                finally{dialog.Close();}
                w.book.Dark=true;w.Build("");Shot(w,"family-dark");
                Click(w,"VisitPerson3");
                Check(Find<TextBlock>(w,"VisitCount").Text=="8","single digit");
                w.Width=785;w.Height=540;Shot(w,"compact");
                scroll=Find<ScrollViewer>(w,"VisitScroll");
                Check(scroll.ScrollableHeight>0,"small window scrolls");
                scroll.ScrollToEnd();Shot(w,"compact-end");
                w.Width=1020;w.Height=782;
                plans[3]=Make(3,30,1,3);
                VisitStore.Save(data,plans);w.Refresh();Shot(w,"daily");
                var grid=Find<VisitDots>(w,"VisitGrid");
                Check(grid.Weight>1&&grid.Count<=420,"group thousands");
                plans[3].Start=DateTime.Today.AddYears(-56);
                VisitStore.Save(data,plans);w.Refresh();
                Check(Find<TextBlock>(w,"VisitCount").Text=="已到期","no negative counts");
                var draft=MainWindow.VisitDraft(3,DateTime.Today);
                Check(draft.Title=="和爷爷见面"&&draft.Date>DateTime.Today&&draft.Alert==1,"next visit draft");
                int previous=w.book.Items.Count;
                w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate{
                    var editor=w.OwnedWindows.OfType<Editor>().FirstOrDefault();
                    if(editor==null){dialogFailure=new Exception("day editor missing");return;}
                    try{Click(editor,"Save");}
                    catch(Exception e){dialogFailure=e;}
                    finally{if(editor.IsVisible)editor.Close();}
                }));
                Click(w,"ArrangeVisit");
                if(dialogFailure!=null)throw dialogFailure;
                Check(!w.showVisits&&w.book.Items.Count==previous+1,"save date from family panel");
                Check(Store.Load(data).Items.Any(x=>x.Title==draft.Title&&x.Alert==1&&x.Date==draft.Date),"persist meeting reminder");
                w.ToggleVisits();
                w.ToggleProgress();Check(w.showProgress&&!w.showVisits,"switch progress");
                w.ToggleVisits();w.SetMonth(true);Check(w.inMonth&&!w.showVisits,"switch calendar");
                w.ToggleVisits();w.search.Text="生日";Check(!w.showVisits&&!w.inMonth&&!w.showProgress,"exit on search");
                w.ToggleVisits();w.SetMonth(false);Check(!w.showVisits,"list access");
                File.WriteAllText(data+".visits","invalid");
                w.ToggleVisits();Check(Find<TextBlock>(w,"VisitCount")==null && File.ReadAllText(data+".visits")=="invalid","protect invalid data");
            }
            finally{w.CloseDetached();w.Close();foreach(var ext in new[]{"",".visits",".windows",".bak"})if(File.Exists(data+ext))File.Delete(data+ext);}
        }
        [STAThread] public static int Main(string[] args)
        {
            output=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"review","visits");
            Directory.CreateDirectory(output);
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            try{Test();Console.WriteLine("PASS "+checks+" visits interface checks");return 0;}
            catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
            finally{app.Shutdown();}
        }
    }
}
