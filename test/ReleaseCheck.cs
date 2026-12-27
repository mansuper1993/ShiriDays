using System;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.IO;
using System.Windows.Forms;
using App=System.Windows.Application;

internal static class ReleaseCheck {
    static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Get(object obj,string name){return obj.GetType().GetField(name,flags).GetValue(obj);}
    static void Call(object obj,string name){obj.GetType().GetMethod(name,flags).Invoke(obj,null);}
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);Console.WriteLine("PASS "+what);}
    static void Idle(){Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
    [STAThread] public static int Main(string[] args){
        var app=new App{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        Window w=null;
        try{
            var asm=Assembly.LoadFrom(args[0]);
            Check(asm.EntryPoint!=null&&asm.EntryPoint.DeclaringType.FullName=="Shiri.Program","release entrypoint");
            var store=asm.GetType("Shiri.Store");
            var book=store.GetMethod("Demo").Invoke(null,new object[]{DateTime.Today});
            var ui=asm.GetType("Shiri.MainWindow");
            w=(Window)Activator.CreateInstance(ui,new object[]{book,args[1],false});
            w.ShowActivated=false;w.Opacity=0;w.ShowInTaskbar=false;w.WindowStartupLocation=WindowStartupLocation.Manual;
            w.Left=-9000;w.Top=-9000;app.MainWindow=w;
            ui.GetField("hinted",flags).SetValue(w,true);
            w.Show(); Idle();
            Check(w.IsVisible && w.IsLoaded && ((FrameworkElement)w.Content).ActualWidth>0,"release window");
            var tray=Get(w,"tray") as NotifyIcon;
            Check(tray!=null && tray.Visible,"notification area integration");
            Check(((DispatcherTimer)Get(w,"clock")).IsEnabled,"daily refresh timer");
            w.Close(); Idle();
            Check(!w.IsVisible && tray.Visible,"close to tray");
            w.Show(); Idle();
            Check(w.IsVisible&&w.IsLoaded,"restore");
            Call(w,"Quit");Idle();
            Check(!w.IsVisible&&Get(w,"tray")==null,"complete shutdown");w=null;
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        finally{if(w!=null)Call(w,"Quit");app.Shutdown();}
    }
}
