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
        static void CheckOverview(MainWindow w, VisitPlan[] plans)
        {
            w.UpdateLayout();
            Check(w.showVisits && w.selectedPerson==-1 && Find<Button>(w,"AddVisit")!=null,"overview with add action");
            Check(Find<TextBlock>(w,"VisitCount")==null && Find<VisitDots>(w,"VisitGrid")==null,"no detail on overview");
            foreach(var name in new[]{"VisitPeople","FocusVisit","ExportVisits","ArrangeVisit","EditVisit","ClearVisit"})
                Check(Find<Button>(w,name)==null,"overview excludes "+name);
            for(int i=0;i<plans.Length;i++)
            {
                var row=Find<Button>(w,"VisitPerson"+i);
                if(plans[i]==null){Check(row==null,"unused slot "+i);continue;}
                Check(row!=null && row.IsEnabled && row.IsVisible && row.ActualHeight>0,"accessible summary "+i);
                int left=plans[i].Remaining(w.today);
                var count=Find<TextBlock>(row,"VisitSummaryCount"+i);
                var percent=Find<TextBlock>(row,"VisitSummaryPercent"+i);
                var meter=Find<FrameworkElement>(row,"VisitMeter"+i);
                Check(count!=null && count.Text==(left==0?"已到期":VisitArt.Number(left)),"summary count "+i);
                Check(percent!=null && percent.Text.EndsWith("%") && (percent.Text=="100.0%")==(left==0),"summary progress "+i);
                Check(meter!=null && meter.ActualHeight>0 && meter.ActualWidth>0,"summary meter "+i);
            }
        }
        static void SelectPerson(MainWindow w, int number)
        {
            if(w.selectedPerson>=0)Click(w,"BackToVisits");
            var count=Find<TextBlock>(w,"VisitSummaryCount"+number).Text;
            var percent=Find<TextBlock>(w,"VisitSummaryPercent"+number).Text;
            Click(w,"VisitPerson"+number);
            Check(w.selectedPerson==number && Find<Button>(w,"VisitPeople")==null && Find<Button>(w,"BackToVisits")!=null,
                "open person "+number+" without a picker");
            Check(Find<TextBlock>(w,"VisitCount").Text==count && Find<TextBlock>(w,"VisitPercent").Text.EndsWith(percent),
                "detail agrees with summary "+number);
        }
        static void Escape(MainWindow w)
        {
            w.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),Environment.TickCount,Key.Escape)
                {RoutedEvent=Keyboard.PreviewKeyDownEvent});
        }
        static Button FindTool(DependencyObject root, string tip)
        {
            var button = root as Button;
            if (button != null && button.ToolTip as string == tip) return button;
            foreach (var kid in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            {
                var hit = FindTool(kid, tip);
                if (hit != null) return hit;
            }
            return null;
        }
        static void WidgetTool(Mini window, string tip)
        {
            window.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount) { RoutedEvent = UIElement.MouseEnterEvent });
            var button = FindTool(window,tip);
            Check(button != null && button.IsEnabled && button.IsVisible, "widget tool " + tip);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        static void InDialog<T>(Window owner, string button, Action<T> action) where T : Window
        {
            Exception failure = null;
            owner.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(delegate {
                var dialog = owner.OwnedWindows.OfType<T>().FirstOrDefault();
                if (dialog == null) { failure = new Exception("Missing dialog for " + button); return; }
                try { action(dialog); }
                catch (Exception e) { failure = e; }
                finally { if (dialog.IsVisible) dialog.Close(); }
            }));
            Click(owner, button);
            if (failure != null) throw failure;
        }
        static void Hide(Window w)
        {
            w.WindowStartupLocation=WindowStartupLocation.Manual;
            w.Left=w.Top=-10000;w.Opacity=0;
            w.ShowInTaskbar=w.Topmost=w.ShowActivated=false;
        }
        static BitmapSource Shot(Window w,string name)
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
            return target;
        }
        static void CheckBannerNumber(MainWindow w, BitmapSource image)
        {
            // A measured TextBlock with the right Text can still have no visible glyphs.
            var count = Find<TextBlock>(w,"VisitCount");
            Point at = count.TranslatePoint(new Point(), (FrameworkElement)w.Content);
            var area = new Int32Rect((int)at.X, (int)at.Y, (int)count.ActualWidth, (int)count.ActualHeight);
            var pixels = new int[area.Width * area.Height];
            image.CopyPixels(area, pixels, 4 * area.Width, 0);
            var ink = ((SolidColorBrush)count.Foreground).Color;
            int color = (ink.R << 16) | (ink.G << 8) | ink.B;
            Check(pixels.Count(pixel => (pixel & 0xffffff) == color) > 25, "banner digits actually painted");
        }
        static VisitPlan Make(int p,int age,int times,int unit=0)
        {
            return new VisitPlan {Person=p,Start=DateTime.Today,Age=age,Until=85,Times=times,Period=unit};
        }
        static void MixedWidget(MainWindow w, string data, VisitPlan plan)
        {
            var cards=w.WidgetCards();
            Check(cards.Count==w.book.Items.Count+2 && cards.Last().Plan.Name==plan.Name,"visits join normal cards");
            string focus=w.book.FocusId;
            Click(w,"FocusVisit");
            var widget=w.mini;
            Check(w.choices.MainVisit=="visit:6" && widget!=null && Find<TextBlock>(widget,"VisitMiniCount")!=null,"custom main widget");
            Check(w.book.FocusId==focus && LocalChoices.Read(data).MainVisit=="visit:6","visit focus keeps date selection");
            WidgetTool(w.mini,"下一张卡片");
            Check(w.mini==widget && w.choices.MainVisit=="" && w.book.FocusId==cards[0].Id && Find<TextBlock>(w.mini,"VisitMiniCount")==null,"cycle to a date");
            WidgetTool(w.mini,"上一张卡片");
            Check(w.mini==widget && w.choices.MainVisit=="visit:6" && w.mini.Title.Contains(plan.Name),"cycle back to visit");
            WidgetTool(w.mini,"切换到多卡模式（最多 3 张）");
            Shot(w.mini,"mixed");
            var next=w.WidgetNeighbors(cards.Last(),cards).ToArray();
            Check(w.choices.Multi && w.mini.Height>210 && next.Length==2 && next[0].Day!=null && next[1].Plan.Person==0,"combined list");
            WidgetTool(w.mini,"切换到「"+next[1].Title+"」");
            Check(w.choices.MainVisit=="visit:0" && w.mini==widget && Application.Current.Windows.OfType<Mini>().Count()==1,"one widget after switching to another person");
            WidgetTool(w.mini,"切换到「"+next[0].Title+"」");
            Check(w.choices.MainVisit=="" && w.book.FocusId==next[0].Id,"return to date from list");
            WidgetTool(w.mini,"切换到单卡模式（仅 1 张）");
            Check(!w.choices.Multi && w.mini.Height<170,"collapse card");
            Click(w,"FocusVisit");
        }
        static void CustomPerson(MainWindow w,string data)
        {
            CheckOverview(w,VisitStore.Load(data));
            InDialog<VisitEditor>(w,"AddVisit",dlg=>{
                Find<TextBox>(dlg,"VisitName").Text="取消的人";
                Find<TextBox>(dlg,"VisitAge").Text="35";
                Click(dlg,"VisitCancel");
            });
            Check(VisitStore.Load(data).Count(p=>p!=null)==1,"cancel does not create a contact");
            InDialog<VisitEditor>(w,"AddVisit",dlg=>{
                var name=Find<TextBox>(dlg,"VisitName");
                var save=Find<Button>(dlg,"VisitSave");
                var preset=Find<Button>(dlg,"VisitPresets").ContextMenu.Items[0] as MenuItem;
                Check(!preset.IsEnabled,"preset already added");
                Find<TextBox>(dlg,"VisitAge").Text="35";
                name.Text="   ";Check(!save.IsEnabled,"reject blank name");
                name.Text="妈妈";Check(!save.IsEnabled,"reject duplicate name");
                name.Text=" 测试_小|满 ";
                Click(dlg,"VisitSave");
            });
            var plans=VisitStore.Load(data);
            CheckOverview(w,plans);
            var plan=plans[6];
            SelectPerson(w,6);
            Check(plan.Name=="测试_小|满" && w.selectedPerson==6,"custom name and selection");
            Check(MainWindow.VisitDraft(plan,DateTime.Today).Title=="和测试_小|满见面","custom meeting draft");
            Check(VisitArt.Poster(plan,DateTime.Today)!=null && VisitArt.Icon(plan,DateTime.Today,128)!=null,"custom exports");
            Click(w,"FocusVisit");
            var widget=w.mini;
            Check(widget!=null && widget.Title.Contains(plan.Name) && Find<Button>(w,"FloatVisit")==null,"one action for a person");
            InDialog<VisitEditor>(w,"EditVisit",dlg=>{
                var name=Find<TextBox>(dlg,"VisitName");
                Check(name.Text==plan.Name,"edit existing custom name");
                name.Text="一二三四五六七八九十一二三四五六七八九十";
                Click(dlg,"VisitSave");
            });
            var renamed=VisitStore.Load(data)[6];
            Check(renamed.Name.Length==20 && renamed.Start==plan.Start && w.selectedPerson==6 && widget==w.mini && widget.Title.Contains(renamed.Name),
                "rename preserves identity, start and widget");
            w.Width=785;w.Height=540;Shot(w,"custom-compact");
            Click(w,"BackToVisits");Shot(w,"overview-long-name");
            CheckOverview(w,VisitStore.Load(data));
            SelectPerson(w,6);
            w.Width=1020;w.Height=782;
            MixedWidget(w,data,renamed);
            SelectPerson(w,0); SelectPerson(w,6);
            InDialog<Notice>(w,"ClearVisit",dlg=>Click(dlg,"CancelAction"));
            Check(VisitStore.Load(data)[6]!=null,"cancel keeps custom person");
            InDialog<Notice>(w,"ClearVisit",dlg=>Click(dlg,"AcceptAction"));
            Check(LocalChoices.Read(data).MainVisit=="" && widget==w.mini, "remove clears selected person, same widget stays open");
            plans=VisitStore.Load(data);
            Check(plans[6]==null && plans[0]!=null,"remove retains other people");
            CheckOverview(w,plans);
            Check(w.mini!=null && Find<TextBlock>(w.mini,"VisitMiniCount")==null &&
                w.mini.Title.Contains(w.book.Items.Single(d=>d.Id==w.book.FocusId).Title),"removed main visit falls back to date");
            if(w.mini!=null)w.mini.Close();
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
                Check(Find<Button>(w,"VisitPeople")==null,"no default people");
                Check(MainWindow.VisitIndex("visit:10")==10 && MainWindow.VisitIndex("visit:05")==-1 &&
                    MainWindow.VisitIndex("visit:-2")==-1 && MainWindow.VisitIndex("visit:2147483648")==-1, "parse custom widget IDs");
                InDialog<VisitEditor>(w,"AddVisit",dlg=>{
                    var presets=Find<Button>(dlg,"VisitPresets").ContextMenu.Items.OfType<MenuItem>().ToArray();
                    Check(presets.Length==6 && presets.All(item=>item.IsEnabled) &&
                        presets.Select(item=>(string)item.Header).SequenceEqual(VisitPlan.Names),"six on-demand presets");
                    presets[5].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Check(Find<TextBox>(dlg,"VisitName").Text=="外公","grandfather shortcut");
                    presets[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Check(Find<TextBox>(dlg,"VisitName").Text=="妈妈","preset fills editable name");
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
                });
                var plans=VisitStore.Load(data);
                Check(plans[0]!=null && plans[0].Age==64 && plans[0].Remaining(DateTime.Today)==42,"save member");
                Check(!File.Exists(data),"original book untouched");
                CustomPerson(w,data);
                plans=VisitStore.Load(data);
                plans[1]=Make(1,66,2);
                plans[2]=Make(2,79,3);
                plans[3]=Make(3,81,2);
                plans[4]=Make(4,77,2);
                plans[5]=Make(5,80,3);
                VisitStore.Save(data,plans);
                w.Refresh();Shot(w,"overview");
                CheckOverview(w,plans);
                Check(Find<TextBlock>(w,"VisitYearEstimate").Text.Contains("14 次"),"one year across all six plans");
                Check(Find<TextBlock>(w,"VisitSummaryPercent0").Text=="75.3%","elapsed planning time for age 64 of 85");
                Check(Find<ScrollViewer>(w,"VisitScroll").ScrollableHeight<1,"all six plans fit at regular size");
                w.Width=785;w.Height=540;Shot(w,"overview-compact");
                CheckOverview(w,plans);
                Check(Find<ScrollViewer>(w,"VisitScroll").ScrollableHeight<1,"all six plans fit at minimum size");
                w.Width=1020;w.Height=782;
                SelectPerson(w,0);CheckBannerNumber(w,Shot(w,"family"));
                Check(Find<TextBlock>(w,"VisitCount").Text=="42","readback");
                var scroll=Find<ScrollViewer>(w,"VisitScroll");
                Check(scroll.ScrollableHeight<1,"regular size shows whole panel");
                SelectPerson(w,4);
                Check(Find<TextBlock>(w,"VisitCount").Text=="16","switch to grandmother");
                Click(w,"FocusVisit");
                var widget=w.mini;
                Shot(widget,"widget");
                Check(Find<TextBlock>(widget,"VisitMiniCount").Text=="16","widget count");
                Escape(w);CheckOverview(w,plans);
                Escape(w);Check(!w.showVisits,"escape exits overview");
                WidgetTool(widget,"打开拾日");
                Check(w.showVisits && w.selectedPerson==4 && Find<TextBlock>(w,"VisitCount").Text=="16","widget opens matching detail");
                widget.TogglePlain();widget.ToggleInk();
                var settings=LocalChoices.Read(data);
                Check(settings.MainVisit=="visit:4" && settings.Plain && settings.DarkText,"restorable window");
                SelectPerson(w,0);Click(w,"FocusVisit");
                Check(widget==w.mini && widget.Title.Contains("妈妈") && w.choices.Plain && w.choices.DarkText,"reuse window and style");
                widget.TogglePlain();
                w.exiting=true;widget.Close();w.exiting=false;
                w.choices=LocalChoices.Read(data);
                w.OpenWidget();w.OpenWidget();
                Check(Application.Current.Windows.OfType<Mini>().Count()==1 && w.mini.Title.Contains("妈妈"),"restore a single person once");
                w.mini.Close();
                Check(!Store.Read(data).Widget && w.mini==null,"dismiss widget");
                SelectPerson(w,4);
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
                Click(w,"BackToVisits");Shot(w,"overview-dark");
                CheckOverview(w,plans);
                SelectPerson(w,3);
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
                Click(w,"BackToVisits");CheckOverview(w,plans);
                SelectPerson(w,3);
                plans[3].Start=DateTime.Today.AddYears(-56);
                VisitStore.Save(data,plans);w.Refresh();
                Check(Find<TextBlock>(w,"VisitCount").Text=="已到期","no negative counts");
                Click(w,"BackToVisits");CheckOverview(w,plans);
                SelectPerson(w,3);
                var draft=MainWindow.VisitDraft(plans[3],DateTime.Today);
                Check(draft.Title=="和爷爷见面"&&draft.Date>DateTime.Today&&draft.Alert==1&&draft.Repeat==0,"next visit draft");
                int previous=w.book.Items.Count;
                InDialog<Editor>(w,"ArrangeVisit",editor=>Click(editor,"Save"));
                Check(!w.showVisits&&w.book.Items.Count==previous+1,"save date from family panel");
                Check(Store.Load(data).Items.Any(x=>x.Title==draft.Title&&x.Alert==1&&x.Date==draft.Date&&x.Repeat==0),"one-time meeting reminder");
                w.ToggleVisits();CheckOverview(w,plans);
                w.ToggleProgress();Check(w.showProgress&&!w.showVisits,"switch progress");
                w.ToggleVisits();w.SetMonth(true);Check(w.inMonth&&!w.showVisits,"switch calendar");
                w.ToggleVisits();w.search.Text="生日";Check(!w.showVisits&&!w.inMonth&&!w.showProgress,"exit on search");
                w.ToggleVisits();w.SetMonth(false);Check(!w.showVisits,"list access");
                w.book.Items.Clear();w.book.FocusId="";
                var many=new VisitPlan[24];
                for(int i=6;i<many.Length;i++){many[i]=Make(i,40+i,2);many[i].Name="同学"+i;}
                VisitStore.Save(data,many);
                w.ToggleVisits();CheckOverview(w,many);
                scroll=Find<ScrollViewer>(w,"VisitScroll");
                Check(scroll.ScrollableHeight>0,"long overview scrolls");
                scroll.ScrollToEnd();Shot(w,"overview-end");
                Check(scroll.VerticalOffset>0 && scroll.ScrollableHeight-scroll.VerticalOffset<1,"reach last plan");
                SelectPerson(w,23);
                Click(w,"BackToVisits");
                w.UpdateLayout();
                var restored=Find<ScrollViewer>(w,"VisitScroll");
                Check(restored.VerticalOffset>0 && restored.ScrollableHeight-restored.VerticalOffset<1,"back keeps place in long list");
                restored.ScrollToTop();w.UpdateLayout();
                InDialog<VisitEditor>(w,"AddVisit",dlg=>{
                    Find<TextBox>(dlg,"VisitName").Text="同学24";
                    Find<TextBox>(dlg,"VisitAge").Text="33";
                    Click(dlg,"VisitSave");
                });
                Shot(w,"overview-added");
                scroll=Find<ScrollViewer>(w,"VisitScroll");
                var added=Find<Button>(w,"VisitPerson24");
                Check(added!=null && added.TranslatePoint(new Point(0,added.ActualHeight),scroll).Y<=scroll.ActualHeight+1,
                    "adding a person reveals their row");
                SelectPerson(w,23);
                var only=new VisitPlan[11];
                only[10]=Make(10,61,3);only[10].Name="老同学";
                VisitStore.Save(data,only);
                w.Refresh();CheckOverview(w,only);
                SelectPerson(w,10);Click(w,"FocusVisit");
                Check(w.HasWidgetCards() && w.mini.Title.Contains("老同学"),"visit without dates");
                InDialog<Notice>(w,"ClearVisit",dlg=>Click(dlg,"AcceptAction"));
                Check(w.mini==null && !w.book.Widget && !w.HasWidgetCards(),"last card closes the main widget");
                Check(Find<TextBlock>(w,"VisitCount").Text=="50" && Find<Button>(w,"AddVisit")!=null,"remove last person restores example");
                w.ToggleVisits();
                File.WriteAllText(data+".visits","invalid");
                w.ToggleVisits();Check(Find<TextBlock>(w,"VisitCount")==null && File.ReadAllText(data+".visits")=="invalid","protect invalid data");
            }
            finally{if(w.mini!=null)w.mini.Close();w.Close();foreach(var ext in new[]{"",".visits",".display",".bak"})if(File.Exists(data+ext))File.Delete(data+ext);}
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
