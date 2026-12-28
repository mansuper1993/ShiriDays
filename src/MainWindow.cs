using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Shell;
using System.Windows.Threading;
using System.ComponentModel;

namespace Shiri {
public partial class MainWindow: Window {
    internal Book book;
    internal string dataFile;
    internal TextBox search;
    internal StackPanel list,nav;
    internal Grid root,main;
    internal TextBlock todayText,subtitle,groupName,totals,sortName;
    internal Border hero;
    internal Button topper,addBtn,miniBtn,clearSearch;
    internal Border monthArea;
    internal Button listViewButton,monthViewButton;
    internal bool inMonth,showProgress;
    internal Button progressBtn;
    internal LocalChoices choices;
    internal ScrollViewer scroller;
    internal string filter="全部日子";
    internal DateTime today=DateTime.Today;
    internal string[] sortNames={"日期远近","最近添加","名称排序"};
    internal Mini mini;
    internal bool testing,exiting;
    readonly string[] views={"全部日子","已置顶","倒数日","已过去"};
    public MainWindow(Book data,string file,bool test=false){
        book=data;dataFile=file;testing=test;
        choices=LocalChoices.Read(file);
        Title=Program.AppName+" · 倒数日与纪念日";WindowStartupLocation=WindowStartupLocation.CenterScreen;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.CanResize;
        var area=SystemParameters.WorkArea;
        MinWidth=Math.Min(785,area.Width);MinHeight=Math.Min(540,area.Height);
        Width=Math.Min(1020,area.Width-12);Height=Math.Min(782,area.Height-18);
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,GlassFrameThickness=new Thickness(0),ResizeBorderThickness=new Thickness(6),CornerRadius=new CornerRadius(9),UseAeroCaptionButtons=false});
        StateChanged+=delegate{if(root!=null)root.Margin=WindowState==WindowState.Maximized?new Thickness(8):new Thickness(0);};
        SizeChanged+=delegate{Adjust();};
        PreviewKeyDown+=Keys;
        Build("");
        if(!testing)SetupDesktop();
    }
    void Adjust(){
        if(main==null)return;
        double height=ActualHeight>0?ActualHeight:Height;
        double width=ActualWidth>0?ActualWidth:Width;
        double bannerHeight=Math.Max(143,Math.Min(290,Math.Min((width-246)/3.64,height*.255)));
        hero.Height=bannerHeight;
        main.RowDefinitions[0].Height=new GridLength(height<680?59:72);
        main.RowDefinitions[2].Height=new GridLength(height<680?48:59);
        main.Margin=Ui.M(width<925?21:31,0,width<925?21:31,18);
        root.ColumnDefinitions[0].Width=new GridLength(width<895?173:202);
        if(subtitle!=null)subtitle.Visibility=width<874?Visibility.Collapsed:Visibility.Visible;
    }
    internal void Build(string query){
        Ui.Theme(book.Dark);Ui.WindowStyleFor(this);Background=Ui.B("Page");Topmost=book.TopMost;
        root=Ui.GridOf("202,*","*");
        if(WindowState==WindowState.Maximized)root.Margin=new Thickness(8);
        Content=root;
        var rail=Ui.GridOf("*","80,56,*,a");
        rail.Background=Ui.B("Rail");Ui.Put(root,rail);
        var logo=Ui.Row(new Image{Source=Ui.Picture("mark"),Height=35,Width=35},new TextBlock{Text="拾日",FontSize=23,FontWeight=FontWeights.Bold,Margin=Ui.M(11),Foreground=Ui.B("Ink"),VerticalAlignment=VerticalAlignment.Center});
        logo.Margin=Ui.M(24,4);logo.Background=Brushes.Transparent;logo.MouseLeftButtonDown+=DragTop;
        Ui.Put(rail,logo);
        var finder=Ui.GridOf("32,*,25","*");
        var searchIcon=Ui.Icon("search",17,"Hint");searchIcon.Margin=Ui.M(4);
        Ui.Put(finder,searchIcon);
        search=new TextBox{Text=query,VerticalContentAlignment=VerticalAlignment.Center,FontSize=13,BorderThickness=new Thickness(0),Padding=new Thickness(0),CaretBrush=Ui.B("Ink"),Foreground=Ui.B("Ink"),Background=Brushes.Transparent};
        AutomationProperties.SetName(search,"搜索日子");
        var label=Ui.T("搜索日子",13,"Hint");label.IsHitTestVisible=false;label.Margin=Ui.M(2);
        Ui.Put(finder,label,1);Ui.Put(finder,search,1);
        clearSearch=Ui.IconBtn("x",()=>search.Clear(),"清除搜索",23);Ui.Put(finder,clearSearch,2);
        Action change=delegate{label.Visibility=search.Text==""?Visibility.Visible:Visibility.Hidden;clearSearch.Visibility=search.Text==""?Visibility.Hidden:Visibility.Visible;};
        change();search.TextChanged+=delegate{change();showProgress=showVisits=false;Refresh();};
        var searchBox=Ui.Block("Panel",10,finder);searchBox.Margin=Ui.M(16,2,16,17);
        searchBox.BorderThickness=new Thickness(1);searchBox.BorderBrush=Ui.B("Hair");
        Ui.Put(rail,searchBox,0,1);
        nav=new StackPanel{Margin=Ui.M(13,0,13)};
        Ui.Put(rail,Ui.Scroller(nav),0,2);
        var lower=new StackPanel{Margin=Ui.M(13,8,13,12)};
        progressBtn=Ui.Btn(null,ToggleProgress,"Plain","时光进度 · 全年与人生进度  Ctrl+P");
        progressBtn.HorizontalContentAlignment=HorizontalAlignment.Stretch;progressBtn.Height=72;
        progressBtn.Padding=new Thickness(12,5,12,5);progressBtn.Margin=Ui.M(0,0,0,10);
        lower.Children.Add(progressBtn);
        visitLink = new Border();
        lower.Children.Add(visitLink);
        lower.Children.Add(new Border{Background=Ui.B("Hair"),Height=1,Margin=Ui.M(6,0,6,9)});
        lower.Children.Add(SideButton("calc","日期计算",ShowDateTool,false));
        miniBtn=SideButton("widget","桌面小窗",ToggleWidget,false);lower.Children.Add(miniBtn);
        lower.Children.Add(SideButton("settings","偏好设置",Settings,false));
        Ui.Put(rail,lower,0,3);
        var world=Ui.GridOf("*","37,*");Ui.Put(root,world,1);
        var chrome=Ui.GridOf("*,a","*");
        var drag=new Border{Background=Brushes.Transparent};drag.MouseLeftButtonDown+=DragTop;Ui.Put(chrome,drag);
        topper=Ui.IconBtn("top",()=>{book.TopMost=!book.TopMost;Topmost=book.TopMost;Persist();UpdatePin();},"置顶主窗口");
        var controls=Ui.Row(topper,
            Ui.IconBtn("min",()=>WindowState=WindowState.Minimized,"最小化",34),
            Ui.IconBtn("max",Maximize,"最大化或还原",34),
            Ui.IconBtn("x",Close,"关闭",34));
        controls.Margin=Ui.M(0,2,6);Ui.Put(chrome,controls,1);Ui.Put(world,chrome);
        UpdatePin();
        main=Ui.GridOf("*","72,a,59,*");main.MaxWidth=1190;Ui.Put(world,main,0,1);
        var head=Ui.GridOf("*,a","*");head.Margin=Ui.M(0,0,0,10);
        var date=Ui.Row();todayText=Ui.T("",27,"Ink",true);subtitle=Ui.T("",13,"Hint");subtitle.Margin=Ui.M(14,7);
        date.Children.Add(todayText);date.Children.Add(subtitle);
        date.Background=Brushes.Transparent;date.MouseLeftButtonDown+=DragTop;
        Ui.Put(head,date);
        var addContent=Ui.Row(Ui.Icon("plus",18,"BrandOn"),Ui.T(" 新建日子",14,"BrandOn",true));
        addBtn=Ui.Btn(addContent,()=>Edit(null),"Primary","新建日子  Ctrl+N");addBtn.Width=115;addBtn.Height=40;
        listViewButton=ViewButton("列表",false);
        monthViewButton=ViewButton("月历",true);
        var mode=Ui.Block("Soft",11,Ui.Row(listViewButton,monthViewButton));
        mode.Padding=new Thickness(3);mode.Margin=Ui.M(0,0,14);
        standardActions=Ui.Row(mode,addBtn);
        visitActions=new Border();
        Ui.Put(head,standardActions,1);Ui.Put(head,visitActions,1);Ui.Put(main,head);
        hero=Ui.Block("Soft",18);hero.ClipToBounds=true;hero.Cursor=Cursors.Hand;
        Ui.Put(main,hero,0,1);
        var titleBar=Ui.GridOf("*,a","*");titleBar.Margin=Ui.M(1,5,0,0);
        groupName=Ui.T("",17,"Ink",true);totals=Ui.T("",13,"Hint");totals.Margin=Ui.M(10,3);
        Ui.Put(titleBar,Ui.Row(groupName,totals));
        Ui.Put(titleBar,SortButton(),1);Ui.Put(main,titleBar,0,2);
        list=new StackPanel{Background=Ui.B("Panel")};scroller=Ui.Scroller(list);
        var listBox=Ui.Block("Panel",15,scroller);listBox.BorderBrush=Ui.B("Hair");listBox.BorderThickness=new Thickness(1);
        listBox.Padding=new Thickness(4,5,4,5);listBox.VerticalAlignment=VerticalAlignment.Top;
        Ui.Put(main,listBox,0,3);
        monthArea=Ui.Block("Page",0);Grid.SetRowSpan(monthArea,3);Ui.Put(main,monthArea,0,1);
        Adjust();Refresh();
    }
    internal void SetMonth(bool enabled){
        if(enabled==inMonth&&!showProgress&&!showVisits)return;
        showProgress=showVisits=false;inMonth=enabled;Refresh();
    }
    internal void ToggleProgress(){showProgress=!showProgress;inMonth=showVisits=false;Refresh();}
    Button ViewButton(string name,bool isMonth){
        var b=Ui.Btn(name,()=>SetMonth(isMonth),"Plain",name+"视图");
        b.Width=74;b.Height=34;b.Padding=new Thickness(0);return b;
    }
    void MarkView(Button b,bool selected,bool calendar){
        string color=selected?"Brand":"Hint";
        b.Background=selected?Ui.B("Panel"):Brushes.Transparent;
        b.Content=Ui.Row(Ui.Icon(calendar?"calendar":"list",16,color),Ui.T(calendar?" 月历":" 列表",13,color,selected));
    }
    Button SortButton(){
        sortName=Ui.T("",13,"Subtext");sortName.Margin=Ui.M(7,0,9);
        var sort=Ui.MenuButton("sortPick","排序方式",Ui.Row(Ui.Icon("sort",16,"Subtext"),sortName,Ui.Icon("down",13,"Hint")),true);
        sort.Height=34;sort.Padding=new Thickness(11,0,11,0);
        var m=sort.ContextMenu;
        for(int i=0;i<sortNames.Length;i++){
            int k=i;
            var mi=new MenuItem{Header=sortNames[k],IsChecked=book.Sort==k};
            mi.Click+=delegate{
                if(book.Sort==k)return;
                int old=book.Sort;book.Sort=k;
                if(!Persist()){book.Sort=old;return;}
                ((MenuItem)m.Items[old]).IsChecked=false;mi.IsChecked=true;
                Refresh();
            };
            m.Items.Add(mi);
        }
        return sort;
    }
    void UpdatePin(){
        topper.Content=Ui.Icon("top",17,book.TopMost?"Brand":"Hint",book.TopMost);
        topper.ToolTip=book.TopMost?"取消主窗口置顶":"主窗口置顶";
    }
    void Maximize(){WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
    void DragTop(object o,MouseButtonEventArgs e){
        if(e.ClickCount>=2)Maximize();else if(e.LeftButton==MouseButtonState.Pressed&&WindowState==WindowState.Normal)DragMove();
    }
    Button SideButton(string symbol,string name,Action action,bool active,int count=-1){
        string color=active?"Brand":"Ink";
        var g=Ui.GridOf("28,*,a","*");
        if(symbol=="dot"){
            var dot=Ui.Block(Ui.Tone(name),5);dot.Width=dot.Height=9;Ui.Put(g,dot);
        }else Ui.Put(g,Ui.Icon(symbol,19,active?"Brand":"Hint"));
        var txt=Ui.T(name,14,color,active);txt.Margin=Ui.M(9);Ui.Put(g,txt,1);
        if(count>=0)Ui.Put(g,Ui.T(count.ToString(),12,active?"Brand":"Hint"),2);
        var b=Ui.Btn(g,action);b.Height=42;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        b.Padding=new Thickness(9,0,14,0);b.Margin=Ui.M(0,1,0,1);
        if(active)b.Background=Ui.B("Tint");AutomationProperties.SetName(b,name);return b;
    }
    bool Matches(DayItem item,string name){
        if(name==views[0])return true;if(name==views[1])return item.Pinned;
        if(name==views[2])return Delta(item)>=0;if(name==views[3])return Delta(item)<0;
        return item.Category==name;
    }
    internal int Delta(DayItem d){return (Dates.Occurs(d,today)-today).Days;}
    internal IEnumerable<DayItem> Ordered(IEnumerable<DayItem> set){
        var order=set.OrderByDescending(x=>x.Pinned);
        if(book.Sort==1)return set.Reverse().OrderByDescending(x=>x.Pinned);
        if(book.Sort==2)return order.ThenBy(x=>x.Title);
        return order.ThenBy(x=>Math.Abs(Delta(x))).ThenBy(x=>x.Title);
    }
    void Switch(string name){showProgress=showVisits=false;filter=name;search.Clear();Refresh();scroller.ScrollToTop();}
    internal void ShowWidgetDay(DayItem day){
        inMonth=false;
        book.FocusId=day.Id;
        Persist();
        Switch(views[0]);
    }
    void DrawRail(){
        nav.Children.Clear();string[] icons={"all","pin","clock","past"};
        for(int i=0;i<views.Length;i++){
            string name=views[i];nav.Children.Add(SideButton(icons[i],name,()=>Switch(name),!showProgress&&!showVisits&&filter==name,book.Items.Count(x=>Matches(x,name))));
        }
        var caption=Ui.T("分类",12,"Hint",true);caption.Margin=Ui.M(17,24,0,9);nav.Children.Add(caption);
        foreach(string cat in Ui.Categories){
            int count=book.Items.Count(x=>x.Category==cat);
            if(count!=0||filter==cat)nav.Children.Add(SideButton("dot",cat,()=>Switch(cat),!showProgress&&!showVisits&&filter==cat,count));
        }
        var time=Ui.GridOf("*,a","23,34");
        Ui.Put(time,Ui.T("时光进度",14,showProgress?"Brand":"Ink",true));Ui.Put(time,Ui.Icon("right",13,"Hint"),1);
        var year=CompactYear(today);Grid.SetColumnSpan(year,2);Ui.Put(time,year,0,1);
        progressBtn.Content=time;progressBtn.Background=Ui.B(showProgress?"Tint":"Panel");
        var family=SideButton("hourglass","相逢有期",ToggleVisits,showVisits);
        family.Name="OpenVisits";family.ToolTip="查看见面计划  Ctrl+J";
        visitLink.Child=family;
        miniBtn.Background=book.Widget?Ui.B("Tint"):Brushes.Transparent;
        miniBtn.ToolTip=book.Widget?"隐藏桌面小窗":"打开桌面小窗";
    }
    internal void Refresh(){
        if(monthPick==today&&today!=DateTime.Today)monthPick=DateTime.Today;
        today=DateTime.Today;
        todayText.Text=showVisits?"相逢有期":showProgress?"时光进度":today.Month+"月"+today.Day+"日";
        subtitle.Text=showProgress||showVisits?Ui.Stamp(today):"星期"+"日一二三四五六"[(int)today.DayOfWeek]+"  ·  农历"+Dates.Lunar(today);
        standardActions.Visibility=showVisits?Visibility.Collapsed:Visibility.Visible;
        visitActions.Visibility=showVisits?Visibility.Visible:Visibility.Collapsed;
        visitActions.Child=null;
        DrawRail();
        string q=search.Text.Trim();
        var shown=Ordered(book.Items.Where(x=>Matches(x,filter)&&
          (q.Length==0||(x.Title+" "+x.Category+" "+x.Note+" "+x.Date.ToString("yyyy-MM-dd")+
              (x.IsLunar?" 农历"+Dates.LunarFull(x.Date):"")).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0))).ToList();
        groupName.Text=q!=""?"搜索结果":filter;totals.Text=shown.Count.ToString();
        MarkView(listViewButton,!inMonth&&!showProgress,false);MarkView(monthViewButton,inMonth,true);
        bool alternate=inMonth||showProgress||showVisits;
        for(int k=1;k<main.Children.Count-1;k++)main.Children[k].Visibility=alternate?Visibility.Collapsed:Visibility.Visible;
        monthArea.Visibility=alternate?Visibility.Visible:Visibility.Collapsed;
        monthArea.Child=showVisits?VisitsPanel():showProgress?ProgressPanel():inMonth?MonthPanel(shown):null;
        UpdateWidget();
        if(alternate)return;
        sortName.Text=sortNames[book.Sort];
        var picked=shown.Find(x=>x.Id==book.FocusId)??shown.FirstOrDefault();
        hero.Visibility=picked==null?Visibility.Collapsed:Visibility.Visible;
        hero.Child=picked==null?null:Banner(picked,0);
        list.Children.Clear();
        if(shown.Count==0){
            var empty=new StackPanel{Margin=new Thickness(15,42,15,42),HorizontalAlignment=HorizontalAlignment.Center};
            empty.Children.Add(Ui.Icon(q.Length>0?"search":"all",25,"Hint"));
            var hint=Ui.T(q!=""?"没有找到匹配的日子":filter==views[1]?"点日子右边的图钉，就能把它置顶":"这里还没有日子",15,"Hint");hint.Margin=Ui.M(0,15,0,18);empty.Children.Add(hint);
            var reset=Ui.Btn(q!=""?"清除搜索":filter!=views[0]?"返回全部日子":"添加第一个日子",()=>{if(q!="")search.Clear();else if(filter!=views[0])Switch(views[0]);else Edit(null);},"Secondary");
            reset.HorizontalAlignment=HorizontalAlignment.Center;empty.Children.Add(reset);list.Children.Add(empty);
        }
        int rendered=0;Action more=null;
        more=delegate{
            int end=Math.Min(rendered+60,shown.Count);
            for(;rendered<end;rendered++){
                if(rendered>0)list.Children.Add(new Border{Background=Ui.B("Hair"),Height=1,Margin=Ui.M(73,0,14)});
                list.Children.Add(ItemRow(shown[rendered]));
            }
            if(rendered<shown.Count){
                Button next=null;next=Ui.Btn("显示更多",()=>{list.Children.Remove(next);more();});list.Children.Add(next);
            }
        };more();
    }
    FrameworkElement ItemRow(DayItem item){
        var row=Ui.GridOf("*,44","*");row.Height=65;row.Tag=item;
        var line=Ui.GridOf("54,*,a","*");
        var badge=Ui.Badge(item.Category);badge.HorizontalAlignment=HorizontalAlignment.Left;Ui.Put(line,badge);
        if(!string.IsNullOrEmpty(item.StyleId)){
            badge.Child=null;badge.ToolTip=item.Category+" · "+Looks.ThemeLabel(item);
            badge.Background=item.StyleId=="photo" ? new ImageBrush(Looks.Frame(item,1,true)) :
                new ImageBrush(Looks.Picture(item)){Viewbox=new Rect(.615,0,.25,1),ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,Stretch=Stretch.UniformToFill};
        }
        var desc=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=Ui.M(0,0,10)};
        var heading=Ui.T(item.Title,15,"Ink",true);heading.ToolTip=item.Title;desc.Children.Add(heading);
        var occurrence=Dates.Occurs(item,today);
        var dateRow=Ui.Row(Ui.T(Ui.Stamp(item,occurrence),12,"Hint"));dateRow.Margin=Ui.M(0,4);
        if(item.IsLunar)dateRow.ToolTip="公历"+Ui.Stamp(occurrence);
        if(item.Frequency!=0){
            var arrow=Ui.Icon("repeat",13,"Hint");arrow.Margin=Ui.M(12,0,4);
            dateRow.Children.Add(arrow);dateRow.Children.Add(Ui.T(Dates.RepeatName(item.Frequency),12,"Hint"));
        }
        if(item.Alert>=0){var bell=Ui.Icon("bell",13,"Hint");bell.Margin=Ui.M(9);bell.ToolTip=Ui.Reminder(item.Alert);dateRow.Children.Add(bell);}
        desc.Children.Add(dateRow);Ui.Put(line,desc,1);
        int days=Delta(item);var value=Ui.Row();value.Margin=Ui.M(0,0,6);
        if(days==0){
            var todayBadge=Ui.Block("Tint",8,Ui.T("今天",14,"Brand",true));todayBadge.Padding=new Thickness(13,5,13,5);value.Children.Add(todayBadge);
        }else{
            var n=Ui.T(Math.Abs(days).ToString(),26,days<0?"Past":"Brand",true);
            n.FontFamily=new FontFamily("Segoe UI Semibold");n.Margin=Ui.M(8,-2,8,1);
            value.Children.Add(Ui.T(Ui.When(days),13,"Hint"));value.Children.Add(n);value.Children.Add(Ui.T("天",13,"Hint"));
        }
        Ui.Put(line,value,2);
        var open=Ui.Btn(line,()=>Detail(item));open.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        open.Padding=new Thickness(14,0,6,0);open.Height=61;
        AutomationProperties.SetName(open,item.Title+"，"+Ui.Summary(days));Ui.Put(row,open);
        var pin=Ui.IconBtn("pin",()=>Pin(item),item.Pinned?"取消置顶":"置顶并显示在封面",32);
        pin.Content=Ui.Icon("pin",17,item.Pinned?"Brand":"Silver",item.Pinned);pin.Margin=Ui.M(0,0,6);
        Ui.Put(row,pin,1);return row;
    }
    internal FrameworkElement Banner(DayItem item,int kind){
        var rootBox=Looks.Surface(item,today,kind==2,false);
        if(kind==0){
            var b=Ui.Btn("",()=>Detail(item),"Plain","查看详情 · "+item.Title);
            b.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='Transparent'/></ControlTemplate>");
            b.Height=double.NaN;b.VerticalAlignment=VerticalAlignment.Stretch;((Grid)rootBox.Child).Children.Add(b);
        }
        return rootBox;
    }
    void Keys(object s,KeyEventArgs e){
        if(Keyboard.Modifiers==ModifierKeys.Control){
            if(e.Key==Key.P){ToggleProgress();e.Handled=true;return;}
            if(e.Key==Key.J){ToggleVisits();e.Handled=true;return;}
            if(e.Key==Key.D){ShowDateTool();e.Handled=true;return;}
            if(e.Key==Key.L){SetMonth(!inMonth);e.Handled=true;return;}
            if(e.Key==Key.N){Edit(null);e.Handled=true;}
            else if(e.Key==Key.F){search.Focus();search.SelectAll();e.Handled=true;}
            else if(e.Key==Key.M){ToggleWidget();e.Handled=true;}
        }else if(e.Key==Key.Escape&&showVisits){ToggleVisits();e.Handled=true;}
        else if(e.Key==Key.Escape&&search.Text.Length>0){search.Clear();e.Handled=true;}
    }
}
}
