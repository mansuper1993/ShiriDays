using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;

namespace Shiri
{
    internal static class StartupTest
    {
        static int checks;
        static void Check(bool yes,string label)
        {
            if (!yes) throw new Exception("Failure: " + label);
            ++checks;
        }
        static void Fails(Action a,string message)
        {
            bool failed=false;
            try { a(); } catch(Exception) { failed=true; }
            Check(failed,message);
        }
        static StartupSettings Reopen(string file,string exe,string folder)
        {
            var settings=new StartupSettings(file,exe,folder);
            settings.Initialize();
            return settings;
        }
        static void Registration(string dir,string mock)
        {
            var data=Path.Combine(dir,"mock.json");
            var exe=Path.Combine(dir,"拾日 旧版本.exe");
            var newer=Path.Combine(dir,"拾日 1.2.2.exe");
            var prefs=data+".startup";
            var self=Assembly.GetExecutingAssembly().Location;
            // Paths supplied explicitly. Neither test executable is started.
            File.Copy(self,exe);
            var x=Reopen(data,exe,mock);
            Check(x.Error==null && x.Enabled && x.ToTray,"defaults: "+x.Error);
            Check(StartupSettings.FromLogin(new[]{"--startup"}),"login argument");
            Check(!StartupSettings.FromLogin(new string[0]) && !StartupSettings.FromLogin(new[]{"--unknown"}),"manual launch");
            Check(File.Exists(x.Shortcut) && StartupSettings.TargetOf(x.Shortcut)==exe,"target and arguments");
            Check(!File.Exists(data),"separate settings");
            var stamp=File.GetLastWriteTimeUtc(x.Shortcut);
            var saved=File.GetLastWriteTimeUtc(prefs);
            x=Reopen(data,exe,mock);
            Check(File.GetLastWriteTimeUtc(x.Shortcut)==stamp && File.GetLastWriteTimeUtc(prefs)==saved,
                "no writes when already registered");
            x.Apply(true,false);
            Check(File.GetLastWriteTimeUtc(x.Shortcut)==stamp,"presentation mode does not change link");
            File.Move(exe,newer);
            x=Reopen(data,newer,mock);
            Check(x.Enabled && !x.ToTray && x.Error==null,"relocation preserves choices");
            Check(StartupSettings.TargetOf(x.Shortcut)==newer,"relocated shortcut");
            Check(Directory.GetFiles(mock).Length==1,"one entry");
            x.Apply(false,false);
            Check(!File.Exists(x.Shortcut),"disabled removes shortcut");
            File.Move(newer,exe);
            x=Reopen(data,exe,mock);
            Check(!x.Enabled && !x.ToTray && !File.Exists(x.Shortcut),"off survives upgrade");
            x.Apply(true,true);
            File.Delete(x.Shortcut);
            x=Reopen(data,exe,mock);
            Check(!x.Enabled && !File.Exists(x.Shortcut),"external removal respected");
            File.WriteAllText(x.Shortcut,"existing unrelated shortcut");
            Fails(()=>x.Apply(true,true),"refuse replacing another file");
            Fails(()=>x.Apply(false,true),"refuse deleting another file");
            Check(File.ReadAllText(x.Shortcut)=="existing unrelated shortcut","same-name file unchanged");
            var collision=Reopen(Path.Combine(dir,"other.json"),exe,mock);
            Check(!collision.Enabled && !String.IsNullOrEmpty(collision.Error),"first-run collision reported");
            File.Delete(x.Shortcut);
            x.Apply(true,true);
            using(File.Open(prefs,FileMode.Open,FileAccess.Read,FileShare.None))
                Fails(()=>x.Apply(false,true),"locked preferences");
            Check(File.Exists(x.Shortcut) && x.Enabled && StartupSettings.TargetOf(x.Shortcut)==exe,"disable rollback");
            x.Apply(false,true);
            using(File.Open(prefs,FileMode.Open,FileAccess.Read,FileShare.None))
                Fails(()=>x.Apply(true,true),"locked preferences during enable");
            Check(!x.Enabled && !File.Exists(x.Shortcut),"enable rollback");
            Check(Directory.GetFiles(mock).Length==0,"no temporary files");
            File.WriteAllText(prefs,"damaged");
            x=Reopen(data,exe,mock);
            Check(!x.Enabled && !String.IsNullOrEmpty(x.Error) && !File.Exists(x.Shortcut),"damaged prefs do not enable");
            x.Apply(true,true);
            Check(x.Enabled && x.Error==null && File.Exists(x.Shortcut),"repair after deliberate opt-in");
            x.Apply(false,true);
        }

        static object Field(MainWindow w,string name)
        {
            return typeof(MainWindow).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(w);
        }

        static void TraySession(Application app,string dir)
        {
            UIElement.OpacityProperty.OverrideMetadata(typeof(Mini),new FrameworkPropertyMetadata(0.0,null,(o,v)=>0.0));
            Window.ShowActivatedProperty.OverrideMetadata(typeof(Mini),new FrameworkPropertyMetadata(false,null,(o,v)=>false));
            Window.TopmostProperty.OverrideMetadata(typeof(Mini),new FrameworkPropertyMetadata(false,null,(o,v)=>false));
            var book=Store.Demo(DateTime.Today);
            var path=Path.Combine(dir,"session.json");
            book.Widget=true;
            var layout=new WindowLayout();
            var key=book.Items[0].Id;
            layout.Entries[key]=new FloatStyle{Id=key,Open=true,Top=false};
            layout.Save(path);
            var window=new MainWindow(book,path,false);
            app.MainWindow=window;
            window.ShowActivated=false;window.ShowInTaskbar=false;window.Opacity=0;
            var clock=(DispatcherTimer)Field(window,"clock");
            try {
                Check(!window.StartInTray(false),"manual opening");
                window.startup.Apply(true,false);
                Check(!window.StartInTray(true),"open main at login");
                window.startup.Apply(false,true);
                Check(!window.StartInTray(true),"disabled");
                window.startup.Apply(true,true);
                Check(window.StartInTray(true),"tray starts");
                var widget=window.mini;
                Check(widget!=null && widget.IsVisible && widget.Opacity==0,"widget restored");
                Check(window.detached.Count==1 && window.detached.ContainsKey(key),"detached restored");
                Check(clock.IsEnabled && !window.IsVisible,"timer running without main window");
                window.Show();
                window.UpdateLayout();
                Check(window.IsVisible && widget==window.mini && window.detached.Count==1,"no duplicate widgets after opening");
            }finally{window.Quit();}
            Check(!clock.IsEnabled && Field(window,"tray")==null && window.detached.Count==0,"shutdown");
            // Run a separate WPF message loop without ever displaying the main window.
            var early=new MainWindow(Store.Demo(DateTime.Today),Path.Combine(dir,"quiet.json"),false);
            app.MainWindow=early;
            app.ShutdownMode=ShutdownMode.OnMainWindowClose;
            early.Opacity=0;early.ShowActivated=early.ShowInTaskbar=false;
            Check(early.StartInTray(true),"background launch");
            bool hidden=false;
            early.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate{
                hidden=!early.IsVisible && !early.IsLoaded;
                early.Quit();
            }));
            var timeout=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};
            timeout.Tick+=delegate {hidden=false;app.Shutdown();};timeout.Start();
            app.Run();
            Check(hidden && Field(early,"tray")==null,"quit without ever showing main");
        }

        [STAThread] public static int Main()
        {
            var dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Startup-"+Guid.NewGuid().ToString("N"));
            var mock=Path.Combine(dir,"模拟启动目录");
            Directory.CreateDirectory(mock);
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            try {
                Registration(dir,mock);
                TraySession(app,dir);
                Console.WriteLine("PASS "+checks+" shortcut and tray checks");return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
            finally {
                if(!app.Dispatcher.HasShutdownStarted)app.Shutdown();
                foreach(string path in new[]{mock,dir}){
                    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Unexpected test link.");
                    foreach(string file in Directory.GetFiles(path))File.Delete(file);
                    Directory.Delete(path);
                }
            }
        }
    }
}
