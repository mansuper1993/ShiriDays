using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Shiri
{
    internal static class Smoke
    {
        private static string output;
        private static int checks;

        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Failed: " + message);
            checks++;
        }

        private static void Offscreen(Window window)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = window.Top = -10000;
            window.ShowInTaskbar = window.ShowActivated = false;
            window.Topmost = false;
            // Capture only the content. Even if Windows repositions the host it stays invisible.
            window.Opacity = 0;
            window.PreviewGotKeyboardFocus += delegate(object sender, KeyboardFocusChangedEventArgs e) { e.Handled = true; };
            window.Show();
        }

        private static void Capture(Window window, string name)
        {
            window.UpdateLayout();
            window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
            window.UpdateLayout();
            var sheet = window.Template == null ? null : window.Template.FindName("SheetFrame",window) as FrameworkElement;
            var view = sheet ?? (FrameworkElement)window.Content;
            const int dpi = 144;
            double dx=view.Margin.Left+view.Margin.Right, dy=view.Margin.Top+view.Margin.Bottom;
            int width = (int)Math.Ceiling((view.ActualWidth+dx) * dpi / 96.0);
            int height = (int)Math.Ceiling((view.ActualHeight+dy) * dpi / 96.0);
            Check(width > 0 && height > 0, name + " layout");
            var target = new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32);
            var background = new DrawingVisual();
            using (DrawingContext drawing = background.RenderOpen())
                drawing.DrawRectangle(window.Background, null, new Rect(0, 0, view.ActualWidth+dx, view.ActualHeight+dy));
            target.Render(background);
            target.Render(view);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(target));
            using (var file = File.Create(Path.Combine(output, name + ".png"))) png.Save(file);
            Console.WriteLine("{0}.png {1} x {2} px", name, width, height);
            int[] pixels = new int[width * height];
            target.CopyPixels(pixels, width * 4, 0);
            Check(pixels.Distinct().Take(10).Count() == 10, name + " rendered");
        }

        private static void Rows(MainWindow w, int count)
        {
            Check(w.totals.Text == count.ToString(), "total " + count);
            Check(w.list.Children.OfType<Grid>().Count() == count, "day rows " + count);
            Check(w.list.Children.Count == Math.Max(1, count * 2 - 1), "rows with dividers " + count);
            Check((w.hero.Visibility == Visibility.Visible) == (count > 0), "banner visibility");
        }

        private static Button FindButton(DependencyObject parent,string name)
        {
            var button=parent as Button;
            if(button!=null&&button.Name==name)return button;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
                var child=FindButton(VisualTreeHelper.GetChild(parent,i),name);
                if(child!=null)return child;
            }
            return null;
        }

        private static void CheckMenu(Button button,int selected,RenderTargetBitmap picture,double x)
        {
            var menu=button.ContextMenu;
            menu.Opacity=0;
            try {
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                button.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
                menu.UpdateLayout();
                Check(menu.IsOpen && menu.Style==Application.Current.FindResource("ChoiceMenu"),"shared popup style");
                var option=(MenuItem)menu.Items[selected];
                var check=(FrameworkElement)option.Template.FindName("Check",option);
                var label=(TextBlock)option.Template.FindName("Label",option);
                Check(option.IsChecked && check.Visibility==Visibility.Visible && label.FontWeight==FontWeights.Normal,
                    "selected option uses check and regular type");
                Check(menu.Items.OfType<MenuItem>().Count(m=>m.IsChecked)==1,"one checked choice");
                var frame=(FrameworkElement)VisualTreeHelper.GetChild(menu,0);
                var sample=new DrawingVisual();
                using(var dc=sample.RenderOpen()){
                    dc.DrawRectangle(Ui.B("Page"),null,new Rect(x,0,204,214));
                    double left=x+(204-frame.ActualWidth)/2;
                    dc.DrawRectangle(new VisualBrush(button),null,new Rect(left+frame.ActualWidth-button.ActualWidth,
                        58-button.ActualHeight,button.ActualWidth,button.ActualHeight));
                    dc.DrawRectangle(new VisualBrush(frame),null,new Rect(left,62,frame.ActualWidth,frame.ActualHeight));
                }
                picture.Render(sample);
            } finally {menu.IsOpen=false;}
        }

        private static void CheckMenus()
        {
            var image=new RenderTargetBitmap(612,321,144,144,PixelFormats.Pbgra32);
            var data=Path.Combine(output,"menu-test.json");
            var people=new VisitPlan[6];
            for(int i=0;i<3;i++)people[i]=new VisitPlan{Person=i,Age=55+6*i,Until=85,Start=DateTime.Today,Times=4};
            VisitStore.Save(data,people);
            foreach(bool dark in new[]{false,true}){
                var book=Store.Demo(DateTime.Today);book.Dark=dark;
                var host=new MainWindow(book,data,true);
                try{
                    Offscreen(host);host.UpdateLayout();
                    var sort=FindButton(host,"sortPick");
                    double x=dark?204:0;
                    foreach(int index in new[]{1,2,0}){
                        var item=(MenuItem)sort.ContextMenu.Items[index];
                        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                        host.UpdateLayout();
                        Check(Store.Read(data).Sort==index && host.sortName.Text==host.sortNames[index],"sort selection persisted");
                        Check(host.list.Children.OfType<Grid>().Select(g=>g.Tag).SequenceEqual(host.Ordered(book.Items)),"visible sort order");
                        CheckMenu(sort,index,image,x);
                    }
                    host.ToggleVisits();host.UpdateLayout();
                    Check(FindButton(host,"VisitPeople")==null,"no person selector");
                    foreach(var plan in people.Where(p=>p!=null)){
                        var row=FindButton(host,"VisitPerson"+plan.Person);
                        Check(row!=null && row.IsVisible && row.ContextMenu==null,"direct visit summary for "+plan.Name);
                    }
                }finally{host.Close();}
            }
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
            using(var stream=File.Create(Path.Combine(output,"menus.png")))png.Save(stream);
            Ui.Theme(false);
        }

        private static void DialogScreens(MainWindow window)
        {
            var item = new DayItem {Title="我们在一起", Date=new DateTime(2025,7,24), Category="纪念日", StyleId="love", Alert=1};
            var root = new StackPanel();
            var settingsPair=new StackPanel { Orientation=Orientation.Horizontal };
            foreach (bool dark in new [] {false, true})
            {
                window.book.Dark=dark;
                window.Build("");
                string tone = dark ? "dark":"light";
                var parent = window.MakeDetails(item);
                Offscreen(parent);
                try {
                    Capture(parent,"details-"+tone);
                    var choices = new [] {
                        Notice.Deletion(parent,item),
                        Notice.Create(parent,NoticeKind.Import,"导入 3 个日子？","只添加备份中的新日子，已有日子和偏好设置保持不变。","导入","取消","拾日备份-20261226.shiri"),
                        Notice.Create(parent,NoticeKind.Success,"纪念卡已保存","已生成 PNG 图片，备注和提醒不会出现在图片中。","完成",null,@"D:\我的纪念卡\纪念卡-20250724.png"),
                        Program.Recovery(@"D:\拾日\days.json"),
                        Notice.Create(parent,NoticeKind.Warning,"未能保存日子","已保留之前的内容，请检查后重试。","知道了",null,"磁盘空间不足。")
                    };
                    var tiles=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(10,7,10,7)};
                    for (int i=0;i<choices.Length;i++)
                    {
                        var notice=choices[i];
                        try {
                            Offscreen(notice);
                            Capture(notice,"notice-"+tone+"-"+i);
                            Check(notice.WindowStyle==WindowStyle.None && notice.AllowsTransparency,"no OS frame");
                            Check(notice.ActualHeight<355 && notice.ActualHeight>148,"notice sizing");
                            if(i==0||i==1) {
                                var bitmap = new BitmapImage();
                                bitmap.BeginInit();
                                bitmap.CacheOption=BitmapCacheOption.OnLoad;
                                bitmap.UriSource=new Uri(Path.Combine(output,"notice-"+tone+"-"+i+".png"));
                                bitmap.EndInit();bitmap.Freeze();
                                tiles.Children.Add(new Image { Source=bitmap, Width=notice.ActualWidth,Height=notice.ActualHeight });
                            }
                        } finally {notice.Close();}
                    }
                    root.Children.Add(Ui.Block(dark?"#121C20":"#EDF3F2",0,tiles));
                } finally {parent.Close();}
                var settings=window.MakeSettings();
                try {
                    Offscreen(settings);
                    Capture(settings,"settings-"+tone);
                    var frame=(FrameworkElement)settings.Template.FindName("SheetFrame",settings);
                    var snapshot=new RenderTargetBitmap((int)(frame.ActualWidth*1.5),(int)(frame.ActualHeight*1.5),144,144,PixelFormats.Pbgra32);
                    snapshot.Render(frame);snapshot.Freeze();
                    var tile=Ui.Block(dark?"#121C20":"#E9F1EF",0,new Image{Source=snapshot,Width=frame.ActualWidth,Height=frame.ActualHeight});
                    tile.Padding=new Thickness(18);settingsPair.Children.Add(tile);
                } finally {settings.Close();}
            }
            var both=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.WidthAndHeight,Content=root};
            try{Offscreen(both);Capture(both,"dialogs");}finally{both.Close();}
            var prefs=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.WidthAndHeight,Content=settingsPair};
            try{Offscreen(prefs);Capture(prefs,"startup-options");}finally{prefs.Close();}
            window.book.Dark=false;window.Build("");
        }

        private static void Personalization(MainWindow w)
        {
            var day=w.today;
            var love=new DayItem {Title="我们在一起",Date=day.AddDays(-520),Category="纪念日",StyleId="love",Pinned=true};
            var birth=new DayItem {Title="妈妈的生日",Date=day.AddDays(12).AddYears(-1),Category="生日",StyleId="birthday",Repeat=1};
            var exam=new DayItem {Title="英语等级考试",Date=day.AddDays(53),Category="学习",StyleId="exam"};
            var imagePath=Path.Combine(output,"photo-input.png");
            using(var input=typeof(Smoke).Assembly.GetManifestResourceStream("peaks.png"))
            using(var dest=File.Create(imagePath))input.CopyTo(dest);
            var photo=new DayItem {Title="第一次徒步",Date=day.AddDays(-23),Category="旅行",StyleId="photo",PhotoX=77,PhotoY=26,PhotoZoom=138,Photo=Looks.LoadPhoto(imagePath)};
            File.Delete(imagePath);
            Check(photo.Photo[0]==255&&photo.Photo[1]==216,"local JPEG copy");
            Check(w.Change(delegate{w.book.Items.Clear();w.book.FocusId="";}),"clear test book");
            foreach(var d in new[]{love,birth,exam,photo,new DayItem{Title="海边日落之旅",Category="旅行",Date=day.AddDays(79)}})w.Commit(null,d);
            Check(w.book.FocusId==love.Id,"new cover after pinning");
            Rows(w,5);
            Capture(w,"personal");
            w.Width=1460;w.Height=586;Capture(w,"wide");
            w.Width=1020;w.Height=782;
            var editor=new Editor(photo.Copy());
            try { Offscreen(editor);Capture(editor,"my-photo"); } finally {editor.Close();}
            var illustration=new Editor(exam.Copy());
            try { Offscreen(illustration);Capture(illustration,"theme"); } finally {illustration.Close();}
            w.book.FocusId=photo.Id;w.Refresh();Capture(w,"photo");
            var share=MainWindow.CardArt(photo,day);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(share));
            using(var s=File.Create(Path.Combine(output,"photo-card.png")))png.Save(s);
            w.book.FocusId=love.Id;
            File.WriteAllLines(w.dataFile+".life",new[]{"1998-02-14","85"});
            w.ToggleProgress();
            Check(w.showProgress&&w.monthArea.IsVisible&&!w.hero.IsVisible,"progress replaces list");
            Capture(w,"progress");w.ToggleProgress();Rows(w,5);
            var reload=Store.Read(w.dataFile);
            Check(reload.Items.All(d=>d.Photo==null&&d.StyleId==""),"base JSON excludes personal covers");
            Check(CoverStore.Load(w.dataFile,reload)==0&&reload.Items[3].Photo.SequenceEqual(photo.Photo),"reload photo after deleting source");
            Check(reload.Items.Select(d=>d.StyleId).SequenceEqual(w.book.Items.Select(d=>d.StyleId)),"all themes after restart");
            var file=Path.Combine(output,"test-backup.shiri");
            CoverStore.Export(file,w.book);var restored=CoverStore.Import(file);
            var r=restored.Items.Single(d=>d.Id==photo.Id);
            Check(r.PhotoX==77&&r.PhotoY==26&&r.PhotoZoom==138&&r.Photo.SequenceEqual(photo.Photo),"photo archive round-trip");
            Check(restored.Items.Select(d=>d.StyleId).SequenceEqual(w.book.Items.Select(d=>d.StyleId)),"all archived themes");
            var invalid=photo.Copy();invalid.StyleId="exam";invalid.Category="invalid";
            Check(!w.Change(delegate{w.book.Items[3]=invalid;}),"reject invalid update");
            reload=Store.Read(w.dataFile);CoverStore.Load(w.dataFile,reload);
            Check(reload.Items[3].Photo.SequenceEqual(photo.Photo),"rollback photo after failed JSON write");
            w.SelectWidgetCard(love.Id);
            try {
                var card=w.mini;
                Capture(card,"floating");
                w.SelectWidgetCard(birth.Id);Capture(w.mini,"floating-birthday");
                w.SelectWidgetCard(photo.Id);Capture(w.mini,"floating-photo");
                w.SelectWidgetCard(exam.Id);Capture(w.mini,"floating-exam");
                Check(card==w.mini && card.Title.Contains(exam.Title) && Application.Current.Windows.OfType<Mini>().Count()==1,
                    "reuse one desktop widget for every day");
                w.SelectWidgetCard(love.Id);
                var strip=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(6)};
                foreach(var item in new[]{love,birth,exam}){
                    var tile=Looks.Surface(item,day,true,false);
                    tile.Width=354;tile.Height=146;tile.Margin=new Thickness(6);strip.Children.Add(tile);
                }
                var preview=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Width=1110,Height=170,Content=strip,Background=Ui.Hex("#EBF3F0")};
                try { Offscreen(preview);Capture(preview,"theme-cards"); }finally {preview.Close();}
                card.TogglePlain();card.ToggleInk();Capture(card,"floating-plain");
                Check(card.AllowsTransparency&&card.WindowStyle==WindowStyle.None&&card.Background==Brushes.Transparent,"transparent borderless");
                Check(w.choices.Plain&&w.choices.DarkText,"shared appearance");
                w.ResetMini();
                Check(card==w.mini && w.book.WidgetX==(int)Math.Round(card.Left) && w.book.WidgetY==(int)Math.Round(card.Top),"recover the same window");
                w.exiting=true;card.Close();w.exiting=false;
                Check(w.mini==null && Store.Read(w.dataFile).Widget,"remember visibility on exit");
                w.choices=LocalChoices.Read(w.dataFile);
                w.OpenWidget();w.OpenWidget();
                Check(Application.Current.Windows.OfType<Mini>().Count()==1 && w.choices.Plain && w.choices.DarkText,"restore one widget and appearance");
                w.SelectWidgetCard(birth.Id);
                var edited=w.book.Items[1].Copy();edited.Title="生日聚餐";w.Commit(w.book.Items[1],edited);
                Check(w.mini.Title.Contains(edited.Title),"live update");
                w.SelectWidgetCard(photo.Id);
                w.Change(delegate{w.book.Items.RemoveAll(d=>d.Id==photo.Id);});
                Check(w.mini!=null&&!w.mini.Title.Contains(photo.Title),"fall back after deleting the selected day");
                Check(!File.Exists(Path.Combine(w.dataFile+".covers",photo.Id+".cover")),"remove deleted photo");
                w.ToggleWidget();
                Check(w.mini==null && !Store.Read(w.dataFile).Widget,"remember manual close");
            }
            finally { w.exiting=false;if(w.mini!=null)w.mini.Close(); }
        }

        private static void Run()
        {
            CheckMenus();
            var w = new MainWindow(Store.Demo(DateTime.Today), Path.Combine(output, "test-data.json"), true);
            w.choices=new LocalChoices();
            try
            {
                Offscreen(w);
                Capture(w, "main");
                Rows(w, 5);
                DayItem first = w.book.Items.Single(d => d.Pinned);
                Check(w.Delta(first) == (new DateTime(w.today.Year + 1, 1, 1) - w.today).Days, "new year");
                Check(w.Delta(w.book.Items.Single(d => d.Repeat == 0)) == 1 - w.today.DayOfYear, "past date");
                Check(w.Delta(w.book.Items.Single(d => d.Repeat == 3)) == 6 - (int)w.today.DayOfWeek, "Saturday");
                Check(w.Delta(new DayItem { Date = w.today }) == 0, "today");
                Check(w.Ordered(w.book.Items).First().Id == first.Id, "pinned order");
                w.Width = 804;
                w.Height = 560;
                Capture(w, "small");
                w.Width = 1020;
                w.Height = 782;
                w.book.Dark = true;
                w.Build("");
                Capture(w, "dark");
                Check(Ui.Dark, "dark palette");
                Rows(w, 5);
                w.book.Dark = false;
                w.Build("");
                Check(!Ui.Dark, "light palette");
                w.search.Text = "春节";
                Capture(w, "search");
                Rows(w, 1);
                w.search.Text = "___NO_SUCH_DAY___";
                Rows(w, 0);
                w.search.Clear();
                Rows(w, 5);

                var editor = new Editor(DayItem.NewDay(DateTime.Today,"生活"));
                try {
                    Offscreen(editor); Capture(editor, "editor");
                    var form = (FrameworkElement)editor.Content;
                    Check((string)((ComboBox)form.FindName("CalendarBox")).SelectedItem=="阳历" &&
                        (string)((ComboBox)form.FindName("RepeatBox")).SelectedItem=="不重复","new life event defaults to one-time solar");
                }
                finally { editor.Close(); }

                var mini = new Mini(w);
                try
                {
                    Offscreen(mini);
                    mini.UpdateCard();
                    Capture(mini, "mini");
                    mini.SwapMode();Capture(mini,"triple");
                    Check(mini.Height>210&&w.choices.Multi,"expand widget");
                    Check(LocalChoices.Read(w.dataFile).Multi,"persist widget choice");
                    mini.SwapMode();Check(mini.Height<170,"collapse widget");
                }
                finally { mini.Close(); }
                var detail=w.MakeDetails(first);
                try {Offscreen(detail);Capture(detail,"detail");} finally {detail.Close();}
                var pref=w.MakeSettings();
                try {Offscreen(pref);Capture(pref,"settings");} finally {pref.Close();}
                var tool=w.MakeDateTool();
                try {Offscreen(tool);Capture(tool,"date-tool");} finally {tool.Close();}
                w.SetMonth(true);Capture(w,"calendar");
                Check(w.monthArea.IsVisible&&!w.hero.IsVisible&&w.monthArea.ActualHeight>430,"calendar replaces list");
                w.Width=785;w.Height=540;w.monthPick=new DateTime(2028,1,15);w.Refresh();Capture(w,"tinycalendar");
                Check(w.monthArea.ActualHeight>=414&&w.monthArea.ActualHeight<=540,"small month height");
                w.Height=782;w.Width=1020;w.book.Dark=true;w.Build("");Capture(w,"calendar-dark");
                w.monthPick=DateTime.Today;w.book.Dark=false;w.Build("");w.SetMonth(false);Rows(w,5);
                var occurrences=MainWindow.MonthOccurrences(new[]{new DayItem{Title="月末",Date=new DateTime(2028,1,31),Repeat=2}},new DateTime(2028,1,1),new DateTime(2028,4,1));
                Check(occurrences.Count==3&&occurrences.ContainsKey(new DateTime(2028,2,29))&&occurrences.ContainsKey(new DateTime(2028,3,31)),"recurring month ends");
                var fixture=new DayItem{Title="第一次在海边看日出",Category="旅行",Date=new DateTime(2025,10,14),Cover="dusk",Note="unshared"};
                var picture=MainWindow.CardArt(fixture,new DateTime(2026,12,26));
                Check(picture.PixelWidth==1800&&picture.PixelHeight==1000,"share image dimensions");
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(picture));using(var stream=File.Create(Path.Combine(output,"sample-card.png")))png.Save(stream);
                fixture.Note="modified";fixture.Alert=3;
                var other=MainWindow.CardArt(fixture,new DateTime(2026,12,26));
                int[] a=new int[1800*1000],b=new int[1800*1000];picture.CopyPixels(a,7200,0);other.CopyPixels(b,7200,0);
                Check(a.SequenceEqual(b),"notes and alert excluded");
                var area=new Rect(-1440,0,1440,860);
                Check(Mini.Fitted(new Point(-1432,20),new Size(366,245),area,true)==new Point(-1434,6),"snap left");
                Check(Mini.Fitted(new Point(4000,3000),new Size(366,245),area,false)==new Point(-372,609),"recover offscreen");
                int mins;Check(LocalChoices.TryMinutes("21:45",out mins)&&mins==1305,"time parsing");
                Check(!LocalChoices.TryMinutes("24:00",out mins)&&!LocalChoices.TryMinutes("2:61",out mins),"invalid times");
                var cfg=new LocalChoices{Minutes=1305,Multi=true,Opacity=70};cfg.Save(w.dataFile);
                cfg=LocalChoices.Read(w.dataFile);Check(cfg.Multi&&cfg.Opacity==70&&cfg.TimeText=="21:45","time and opacity saved");
                var fresh=new DayItem{Title="去看海",Date=DateTime.Today.AddDays(3),Alert=3,Category="旅行",Cover="spring",Pinned=true};
                w.Commit(null,fresh);Rows(w,6);
                var snap=Store.Read(w.dataFile);
                Check(snap.Items.Last().Title==fresh.Title&&snap.FocusId==fresh.Id,"new record");
                var morning=DateTime.Today.AddHours(9);
                Check(MainWindow.Due(snap,morning).Count==1,"reminder");
                Check(MainWindow.Due(snap,DateTime.Today.AddMinutes(1304),1305).Count==0,"custom not yet");
                Check(MainWindow.Due(snap,DateTime.Today.AddMinutes(1305),1305).Count==1,"custom now");
                Check(MainWindow.Due(snap,morning.AddMinutes(-1)).Count==0,"no early reminder");
                Check(MainWindow.Due(snap,morning.AddDays(1)).Count==0,"no reminder after day");
                var duplicate=snap.Items.Last();
                duplicate.LastAlert=duplicate.Date.ToString("yyyyMMdd")+"-3";
                Check(MainWindow.Due(snap,morning).Count==0,"no repeated reminder");
                duplicate.LastAlert="";duplicate.Repeat=3;duplicate.Alert=7;duplicate.Date=morning.Date.AddDays(-7);
                Check(MainWindow.Due(snap,morning).Count==1,"weekly reminder exact interval");
                var lunar=new DayItem{Title="每月初一",Date=new DateTime(2025,6,25),Alert=1};
                lunar.SetSchedule(true,2);
                var reminders=new Book();reminders.Items.Add(lunar);
                Check(MainWindow.Due(reminders,new DateTime(2025,7,24,9,0,0)).Count==1,"leap month reminder");
                Check(MainWindow.Due(reminders,new DateTime(2025,8,22,9,0,0)).Count==1,"month after leap reminder");
                lunar.SetSchedule(true,0);
                Check(MainWindow.Due(reminders,new DateTime(2025,7,24,9,0,0)).Count==0,"one-time lunar reminder");
                var changed=fresh.Copy();changed.Title="去山里徒步";changed.Date=DateTime.Today.AddDays(-1);
                changed.Alert=-1;changed.Cover="peaks";w.Commit(fresh,changed);
                Check(Store.Read(w.dataFile).Items.Last().Title==changed.Title,"updated date persisted");
                w.Pin(changed);Check(!Store.Read(w.dataFile).Items.Last().Pinned,"unpin");
                w.filter="旅行";w.Refresh();Rows(w,1);
                w.filter="全部日子";w.Refresh();
                w.Change(delegate{w.book.Items.Remove(changed);});Rows(w,5);
                Check(Store.Read(w.dataFile).Items.Count==5,"removed only one");
                Check(Store.Read(w.dataFile+".bak").Items.Count==6,"rotated backup");
                DialogScreens(w);
                Personalization(w);
            }
            finally { w.Close(); }
        }

        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length != 1 || !Path.IsPathRooted(args[0])) return 2;
            output = Path.GetFullPath(args[0]);
            Directory.CreateDirectory(output);
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            try
            {
                Run();
                Console.WriteLine("PASS " + checks + " UI checks");
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e);
                return 1;
            }
            finally { app.Shutdown(); }
        }
    }
}
