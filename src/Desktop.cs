using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Reflection;
using System.Collections.Generic;
using Forms=System.Windows.Forms;

[assembly:AssemblyTitle("拾日")]
[assembly:AssemblyProduct("拾日 · 倒数日与纪念日")]
[assembly:AssemblyVersion("1.3.1.0")]

namespace Shiri {
class Program {
    // A corrupt main file may still have a readable backup with the user's theme.
    internal static bool EarlyTheme(string file){
        foreach(string path in new[]{file,file+".bak"}){
            if(!File.Exists(path))continue;
            try{
                using(var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                    if(input.Length>16L*1024*1024)continue;
                    using(var bytes=new MemoryStream()){
                        input.CopyTo(bytes);return Store.Decode(bytes.ToArray()).Dark;
                    }
                }
            }catch(Exception){}
        }
        try{
            object value=Microsoft.Win32.Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1);
            return value is int&&(int)value==0;
        }catch(Exception){return false;}
    }

    internal static Notice OlderVersion(){
        return Notice.Create(null,NoticeKind.Info,"旧版拾日仍在运行",
            "请右键任务栏托盘中的拾日图标，选择「退出拾日」，然后打开新版。原有日子会自动保留。",
            "打开新版","取消");
    }

    internal static Notice Recovery(string file){
        return Notice.Create(null,NoticeKind.Restore,"从备份恢复日子？",
            "当前日子库无法读取。拾日会保留原文件，并从上次备份恢复日子。","恢复备份","取消",file);
    }

    internal static Book OpenBook(string file){
        try{
            var data=Store.Load(file);
            Ui.Theme(data.Dark);
            if(!File.Exists(file))Store.Save(file,data);
            return data;
        }catch(Exception ex){
            Ui.Theme(EarlyTheme(file));
            if(!File.Exists(file+".bak")){
                Notice.Fail(null,"无法打开日子库","请检查文件内容和读写权限，再重新打开拾日。",file+"\n"+ex.Message);
                return null;
            }
            if(!Recovery(file).Present())return null;
            try{
                var book=Store.Read(file+".bak");
                Ui.Theme(book.Dark);
                string original=file+".unreadable-"+DateTime.Now.ToString("yyyyMMddHHmmss");
                if(File.Exists(file))File.Move(file,original);
                try{Store.Save(file,book);}
                catch{
                    if(!File.Exists(file)&&File.Exists(original))File.Move(original,file);
                    throw;
                }
                return book;
            }catch(Exception error){
                Notice.Fail(null,"未能恢复日子","请检查备份内容和文件的读写权限。已保留原文件和备份。",error.Message);
                return null;
            }
        }
    }

    [STAThread]
    static void Main(string[] args){
        bool login=StartupSettings.FromLogin(args);
        string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShiriDays","days.json");
        bool primary;
        using(var gate=new Mutex(true,@"Local\ShiriDays_CAE155E4_Book",out primary))
        using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\ShiriDays_CAE155E4_Show")){
            if(!primary){
                // Windows may run the shortcut after the user has already opened the app.
                if(login)return;
                bool newer;
                using(var probe=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\ShiriDays_CAE155E4_v131",out newer)){
                    if(!newer){wake.Set();return;}
                }
            }
            // The first WPF window may be a startup prompt. Closing it must not stop the dispatcher.
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            Ui.Theme(false);
            if(!primary){
                Ui.Theme(EarlyTheme(file));
                wake.Set();
                while(true){
                    if(!OlderVersion().Present())return;
                    try{if(gate.WaitOne(400))break;}catch(AbandonedMutexException){break;}
                }
            }
            using(var lunarVersion=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\ShiriDays_CAE155E4_v131"))
            using(var visitsVersion=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\ShiriDays_CAE155E4_v130"))
            using(var version=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\ShiriDays_CAE155E4_v122"))
            using(var dialogs=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\ShiriDays_CAE155E4_v121"))
            using(var prior=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\ShiriDays_CAE155E4_v12"))
            using(var previous=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\ShiriDays_CAE155E4_v11"))
            try{
                Book book=OpenBook(file);
                if(book==null)return;
                var launch=StartupSettings.ForCurrentUser(file);
                launch.Initialize();
                if(login && !launch.Enabled && launch.Error==null)return;
                int missing=CoverStore.Load(file,book);
                if(missing>0)Notice.Warn(null,"部分封面未能读取","有 "+missing+" 个日子暂时使用默认封面。日子和原封面文件都已保留。");
                var window=new MainWindow(book,file){startup=launch};
                app.MainWindow=window;
                app.ShutdownMode=ShutdownMode.OnMainWindowClose;
                var handle=ThreadPool.RegisterWaitForSingleObject(wake,delegate{
                    window.Dispatcher.BeginInvoke(new Action(window.ShowMain));
                },null,Timeout.Infinite,false);
                try{
                    if(window.StartInTray(login))app.Run();
                    else app.Run(window);
                }finally{handle.Unregister(null);}
            }catch(Exception ex){
                if(!app.Dispatcher.HasShutdownStarted)Notice.Fail(null,"拾日未能正常运行","请关闭后重新打开拾日。",ex.Message);
            }
            finally{gate.ReleaseMutex();}
        }
    }
}

public partial class MainWindow {
    Forms.NotifyIcon tray;
    DispatcherTimer clock;
    bool hinted;
    bool launched;
    internal bool StartInTray(bool login){
        if(!login||!startup.Enabled||!startup.ToTray||tray==null||!tray.Visible)return false;
        // Do not show then hide the main window. Start widgets and reminders independently.
        StartServices();
        return true;
    }
    void StartServices(){
        if(launched||exiting)return;
        launched=true;
        if(book.Widget&&book.Items.Any())OpenWidget();
        RestoreDetached();
        NotifyDue(DateTime.Now);clock.Start();
        if(!String.IsNullOrEmpty(startup.Error))
            Balloon("开机自启未能启用","拾日已正常打开。请在「偏好设置」的「启动」中查看原因。");
    }
    void SetupDesktop(){
        try{
            var menu=new Forms.ContextMenuStrip();
            menu.Items.Add("打开拾日",null,delegate{ShowMain();});
            menu.Items.Add("新建日子",null,delegate{ShowMain();if(IsEnabled)Edit(null);});
            menu.Items.Add("显示 / 隐藏小窗",null,delegate{if(IsEnabled)ToggleWidget();});
            menu.Items.Add("找回全部小窗",null,delegate{if(IsEnabled)FindWindows();});
            menu.Items.Add("收起全部独立悬浮窗",null,delegate{if(IsEnabled)CloseDetached();});
            menu.Items.Add("时光进度",null,delegate{ShowMain();if(IsEnabled&&!showProgress)ToggleProgress();});
            menu.Items.Add("还能见几面",null,delegate{ShowMain();if(IsEnabled&&!showVisits)ToggleVisits();});
            menu.Items.Add("日期计算",null,delegate{ShowMain();if(IsEnabled)ShowDateTool();});
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("退出拾日",null,delegate{if(IsEnabled)Quit();else ShowMain();});
            tray=new Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location),Text="拾日 · 倒数日与纪念日",ContextMenuStrip=menu,Visible=true};
            tray.MouseClick+=delegate(object s,Forms.MouseEventArgs a){if(a.Button==Forms.MouseButtons.Left)ShowMain();};
            tray.BalloonTipClicked+=delegate{ShowMain();};
        }catch{if(tray!=null)tray.Dispose();tray=null;}
        clock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(20)};
        clock.Tick+=delegate{
            WakeRefresh();
        };
        Loaded+=delegate{StartServices();};
        Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){
            if(!exiting&&tray!=null&&book.Tray&&!Dispatcher.HasShutdownStarted){
                e.Cancel=true;Hide();
                if(!hinted){hinted=true;Balloon("拾日仍在运行","单击托盘图标返回。要完全关闭，请右键选择「退出拾日」。");}
            }
        };
        Application.Current.SessionEnding+=delegate{exiting=true;};
        Microsoft.Win32.SystemEvents.PowerModeChanged+=PowerChange;
        Microsoft.Win32.SystemEvents.TimeChanged+=TimeChange;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=DisplayChange;
        Closed+=delegate{
            exiting=true;clock.Stop();
            Microsoft.Win32.SystemEvents.PowerModeChanged-=PowerChange;
            Microsoft.Win32.SystemEvents.TimeChanged-=TimeChange;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=DisplayChange;
            if(mini!=null)mini.Close();
            CloseDetached();
            if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}
        };
    }
    void WakeRefresh(){
        if(exiting)return;
        if(DateTime.Today!=today)Refresh();
        NotifyDue(DateTime.Now);
    }
    void TimeChange(object s,EventArgs e){Dispatcher.BeginInvoke(new Action(WakeRefresh));}
    void PowerChange(object s,Microsoft.Win32.PowerModeChangedEventArgs e){
        if(e.Mode==Microsoft.Win32.PowerModes.Resume)TimeChange(s,e);
    }
    void DisplayChange(object s,EventArgs e){
        Dispatcher.BeginInvoke(new Action(delegate{
            if(exiting)return;
            if(mini!=null)mini.FitWorkArea(false);
            foreach(var w in detached.Values)w.FitWorkArea(false);
        }));
    }
    internal void Quit(){exiting=true;Close();}
    internal void ShowMain(){
        if(exiting)return;
        if(!IsVisible)Show();
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        var active=Notice.ActiveOwner(this);
        if(active!=null&&active!=this){active.Activate();return;}
        Activate();
    }
    bool Balloon(string title,string text){
        if(tray==null)return false;
        try{tray.ShowBalloonTip(8000,title,text.Length>220?text.Substring(0,215)+"…":text,Forms.ToolTipIcon.Info);return true;}catch{return false;}
    }
    internal static List<DayItem> Due(Book book,DateTime now,int minutes=540){
        if(now.Hour*60+now.Minute<minutes)return new List<DayItem>();
        return book.Items.Where(d=>{
            if(d.Alert<0)return false;
            var target=now.Date.AddDays(d.Alert);
            return d.LastAlert!=target.ToString("yyyyMMdd")+"-"+d.Alert&&Dates.Occurs(d,target)==target;
        }).ToList();
    }
    bool showingReminder;
    void NotifyDue(DateTime now){
        if(showingReminder)return;
        var due=Due(book,now,choices.Minutes);
        if(due.Count==0)return;
        var lines=due.Take(4).Select(x=>x.Title+"  ·  "+Ui.Summary(x.Alert));
        var body=String.Join("\n",lines)+(due.Count>4?"\n共 "+due.Count+" 个提醒":"");
        if(!Balloon("拾日 · 今日提醒",body)&&!testing){
            showingReminder=true;
            try{Notice.Create(this,NoticeKind.Reminder,"今日提醒",body,"知道了").Present();}
            finally{showingReminder=false;}
        }
        foreach(var d in due)d.LastAlert=now.Date.AddDays(d.Alert).ToString("yyyyMMdd")+"-"+d.Alert;
        Persist(true);
    }
    internal void FocusDay(DayItem d){
        book.FocusId=d.Id;book.Widget=true;Persist();Refresh();OpenWidget();
    }
    internal void OpenWidget(){
        if(mini==null){
            mini=new Mini(this);if(book.WidgetX==-32000)PlaceAvailable(mini);
            mini.Closed+=delegate{mini=null;if(book.Widget&&!exiting){book.Widget=false;Persist();DrawRail();}};
            mini.Show();
        }else{mini.UpdateCard();mini.Show();}
    }
    internal void ToggleWidget(){
        if(mini!=null){mini.Close();return;}
        if(!book.Items.Any()){ShowMain();Edit(null);if(!book.Items.Any())return;}
        book.Widget=true;Persist();OpenWidget();DrawRail();
    }
}

public partial class Mini:Window {
    readonly MainWindow host;
    readonly Grid scene;
    public Mini(MainWindow parent):this(parent,parent.layoutState.Main){}
    internal Mini(MainWindow parent,FloatStyle state){
        style=state;
        host=parent;Title="拾日 · 桌面小窗";Ui.WindowStyleFor(this);
        Topmost=Independent?state.Top:parent.book.WidgetTop;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;
        Width=366;Height=158;ShowInTaskbar=false;ShowActivated=false;
        WindowStartupLocation=WindowStartupLocation.Manual;
        var area=SystemParameters.WorkArea;
        Left=area.Right-Width-24;Top=area.Top+30;
        int startX=Independent?state.X:parent.book.WidgetX,startY=Independent?state.Y:parent.book.WidgetY;
        if(startX!=-32000&&startY!=-32000){
            double x=startX,y=startY;
            if(x>=SystemParameters.VirtualScreenLeft&&x+Width<=SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth&&
               y>=SystemParameters.VirtualScreenTop&&y+Height<=SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight){Left=x;Top=y;}
        }
        Content=scene=new Grid{Margin=new Thickness(6),Background=Brushes.Transparent};
        Loaded+=delegate{if(!host.testing)FitWorkArea(false);};
        UpdateCard();
    }
    public void UpdateCard(){
        var set=host.Ordered(host.book.Items).ToList();
        int person=MainWindow.VisitIndex(style.Id);
        var plan=person<0?null:host.FindVisit(person);
        var d=set.Find(x=>x.Id==(Independent?style.Id:host.book.FocusId));
        if(person<0&&d==null&&(Independent||set.Count==0))return;
        if(person<0&&d==null)d=set[0];
        Title=person>=0?"拾日 · 和"+VisitPlan.Names[person]+"见面":Independent?"拾日 · "+d.Title:"拾日 · 桌面小窗";
        Ui.WindowStyleFor(this);Background=Brushes.Transparent;
        FrameworkElement tile=person>=0?VisitArt.Miniature(plan,host.today,style):
            (FrameworkElement)Looks.Surface(d,host.today,true,style.Plain,style.DarkText);
        Action open=delegate{
            host.ShowMain();
            if(person>=0&&host.IsEnabled){host.selectedPerson=person;if(!host.showVisits)host.ToggleVisits();else host.Refresh();}
        };
        tile.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
            if(e.ClickCount==2){open();return;}
            if(e.LeftButton==MouseButtonState.Pressed){
                DragMove();
                FitWorkArea(true);
            }
        };
        Action<int> cycle=step=>{
            int n=(set.IndexOf(d)+step+set.Count)%set.Count;
            host.book.FocusId=set[n].Id;host.Persist();host.Refresh();
        };
        var controls=Ui.Row();
        if(!Independent){
            controls.Children.Add(Ui.IconBtn("left",()=>cycle(-1),"上一个日子",25));
            controls.Children.Add(Ui.IconBtn("right",()=>cycle(1),"下一个日子",25));
            controls.Children.Add(Ui.IconBtn("list",SwapMode,host.choices.Multi?"切换为单日卡片":"同时显示 3 个日子",25,host.choices.Multi?"Brand":"Hint"));
        }
        controls.Children.Add(Ui.IconBtn("drop",TogglePlain,style.Plain?"恢复封面":"透明无底色",25,style.Plain?"Brand":"Hint"));
        if(style.Plain)controls.Children.Add(Ui.IconBtn("contrast",ToggleInk,"切换黑白字",25));
        controls.Children.Add(Ui.IconBtn("top",ToggleTop,Topmost?"取消小窗置顶":"小窗置顶",25,Topmost?"Brand":"Hint"));
        controls.Children.Add(Ui.IconBtn("all",open,"打开拾日",25));
        controls.Children.Add(Ui.IconBtn("x",Close,"收起此窗口",25));
        var bar=Ui.Block("Panel",10,controls);bar.Padding=new Thickness(3);bar.Margin=Ui.M(0,7,7,0);bar.VerticalAlignment=VerticalAlignment.Top;
        bar.HorizontalAlignment=HorizontalAlignment.Right;
        var body=Independent?tile:MakeBody(tile,d,set);
        if(!style.Plain)body.Effect=new System.Windows.Media.Effects.DropShadowEffect{Direction=270,ShadowDepth=2,BlurRadius=7,Opacity=.21};
        body.Opacity=host.choices.Opacity/100.0;
        scene.Children.Clear();scene.Children.Add(body);scene.Children.Add(bar);
        if(IsLoaded&&!host.testing)FitWorkArea(false);
        bar.Visibility=IsMouseOver?Visibility.Visible:Visibility.Collapsed;
        MouseEnter-=OnOver;MouseLeave-=OnOut;MouseEnter+=OnOver;MouseLeave+=OnOut;
    }
    void OnOver(object s,MouseEventArgs e){scene.Children[1].Visibility=Visibility.Visible;}
    void OnOut(object s,MouseEventArgs e){scene.Children[1].Visibility=Visibility.Collapsed;}
}
}
