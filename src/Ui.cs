using System;
using System.Text;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Shapes;

namespace Shiri {
public static class Ui {
    public static bool Dark {get; private set;}
    static Dictionary<string,ImageSource> pictures=new Dictionary<string,ImageSource>();
    public static string Text(string file) {
        using(var s=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(file),Encoding.UTF8))return s.ReadToEnd();
    }
    public static ImageSource Picture(string name) {
        ImageSource image;
        if(pictures.TryGetValue(name,out image))return image;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".png")){
            if(stream==null)return Picture("coast");
            var bitmap=new BitmapImage();
            bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();
            pictures[name]=bitmap;return bitmap;
        }
    }
    public static SolidColorBrush Hex(string hex){
        var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));brush.Freeze();return brush;
    }
    public static Brush B(string key){return key.StartsWith("#")?Hex(key):(Brush)Application.Current.Resources[key];}
    public static void Theme(bool dark){
        Dark=dark;
        var dict=Application.Current.Resources;
        Action<string,string,string> c=(key,a,b)=>dict[key]=Hex(dark?b:a);
        c("Ink","#202F33","#F2F6F5");c("Hint","#687579","#A9B8B9");c("Brand","#137664","#60CFB7");
        c("BrandOn","#FFFFFF","#0F302D");c("Tint","#D8EFE6","#1D453E");c("Danger","#C3463E","#FF9787");
        c("Page","#F7F9F9","#151D21");c("Panel","#FFFFFF","#1E282D");c("Rail","#EFF4F3","#192327");
        c("Soft","#ECF1F1","#29383D");c("Hair","#E4EBEA","#303F45");c("Hover","#E3EBEA","#34464A");
        c("Past","#BF633C","#FDB284");c("Silver","#94A09F","#90A1A4");
        c("DangerTint","#FBE9E7","#492E32");c("DangerOn","#FFFFFF","#401A19");
        c("Amber","#A25B15","#FFBD71");c("AmberTint","#FFF0D8","#453728");
        c("Subtext","#536468","#C1CDCD");
        if(dict.MergedDictionaries.Count==0){
            dict["LunarDayText"]=new LunarDayText();
            dict.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Text("Styles.xaml")));
        }
    }
    public static void WindowStyleFor(Window w){
        w.FontFamily=new FontFamily("Microsoft YaHei UI");w.FontSize=14;w.Foreground=B("Ink");w.Background=B("Panel");
        w.Icon=Picture("mark");w.UseLayoutRounding=true;w.SnapsToDevicePixels=true;
        TextOptions.SetTextFormattingMode(w,TextFormattingMode.Display);
        RenderOptions.SetBitmapScalingMode(w,BitmapScalingMode.HighQuality);
    }
    public static TextBlock T(string value,double size=14,string color="Ink",bool heavy=false){
        return new TextBlock{Text=value,FontSize=size,Foreground=B(color),FontWeight=heavy?FontWeights.SemiBold:FontWeights.Normal,
            VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    }
    public static Thickness M(double x,double y=0,double r=0,double b=0){return new Thickness(x,y,r,b);}
    public static StackPanel Row(params UIElement[] kids){
        var p=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        foreach(var e in kids)p.Children.Add(e);return p;
    }
    public static Grid GridOf(string columns,string rows){
        var g=new Grid();
        foreach(string v in columns.Split(','))g.ColumnDefinitions.Add(new ColumnDefinition{Width=Length(v)});
        foreach(string v in rows.Split(','))g.RowDefinitions.Add(new RowDefinition{Height=Length(v)});
        return g;
    }
    static GridLength Length(string v){return v=="*"?new GridLength(1,GridUnitType.Star):v=="a"?GridLength.Auto:new GridLength(double.Parse(v,System.Globalization.CultureInfo.InvariantCulture));}
    public static void Put(Grid g,UIElement element,int col=0,int row=0){
        Grid.SetColumn(element,col);Grid.SetRow(element,row);g.Children.Add(element);
    }
    public static Border Block(string bg,double round,UIElement child=null){
        return new Border{Background=B(bg),CornerRadius=new CornerRadius(round),Child=child};
    }
    internal static string Percent(int passed, int total)
    {
        return Percent(100.0 * passed / total);
    }

    internal static string Percent(double value)
    {
        // Do not round a long plan up to 100% while some days are still left.
        double percent = value >= 100 ? 100 : Math.Min(99.9, value);
        return percent.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%";
    }

    internal static FrameworkElement Meter(int passed, int total, int height, string track)
    {
        return Meter(100.0 * passed / total, height, track, "Brand");
    }

    internal static FrameworkElement Meter(double percent, int height, string track, string color)
    {
        var line = Ui.GridOf("*,*", "*");
        percent = Math.Min(100, Math.Max(0, percent));
        line.ColumnDefinitions[0].Width = new GridLength(percent, GridUnitType.Star);
        line.ColumnDefinitions[1].Width = new GridLength(100 - percent, GridUnitType.Star);
        var fill = Ui.Block(color, height * .5);
        Ui.Put(line, fill);
        var bg = Ui.Block(track, height * .5, line);
        bg.Height = height;
        AutomationProperties.SetName(bg, Percent(percent));
        return bg;
    }

    public static Button Btn(object content, Action action,string style="Plain",string tip=null){
        var b=new Button{Content=content,Style=(Style)Application.Current.FindResource(style)};
        if(tip!=null){b.ToolTip=tip;AutomationProperties.SetName(b,tip);}
        b.Click+=delegate{action();};return b;
    }
    public static Button IconBtn(string glyph,Action click,string tip,double size=32,string color="Hint"){
        var b=Btn(Icon(glyph,16,color),click,"Plain",tip);b.Width=b.Height=size;b.Padding=new Thickness(0);return b;
    }
    internal static Button MenuButton(string name,string label,UIElement content=null,bool alignRight=false){
        if(content==null){
            var title=T(label,14);title.Margin=M(0,0,9);
            var field=GridOf("*,a","*");
            Put(field,title);Put(field,Icon("down",13,"Hint"),1);
            content=field;
        }
        var menu=new ContextMenu{
            Style=(Style)Application.Current.FindResource("ChoiceMenu"),
            Placement=PlacementMode.Custom
        };
        menu.Resources.Add(typeof(ScrollBar),Application.Current.FindResource("Track"));
        menu.CustomPopupPlacementCallback=delegate(Size popup,Size target,Point offset){
            double x=alignRight?target.Width-popup.Width:0;
            return new[]{
                new CustomPopupPlacement(new Point(x,target.Height+4),PopupPrimaryAxis.Horizontal),
                new CustomPopupPlacement(new Point(x,-popup.Height-4),PopupPrimaryAxis.Horizontal)
            };
        };
        var button=Btn(content,()=>menu.IsOpen=true,"Secondary",label);
        button.Name=name;
        button.FocusVisualStyle=(Style)Application.Current.FindResource("ChoiceFocus");
        button.ContextMenu=menu;
        menu.PlacementTarget=button;
        return button;
    }
    public static ScrollViewer Scroller(UIElement content){
        var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=content,
            PanningMode=PanningMode.VerticalOnly,Focusable=false};
        scroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar),Application.Current.FindResource("Track"));return scroll;
    }
    public static string Stamp(DateTime d){
        return d.ToString("yyyy.MM.dd",System.Globalization.CultureInfo.InvariantCulture)+"  ·  周"+"日一二三四五六"[(int)d.DayOfWeek];
    }
    internal static string Stamp(DayItem item,DateTime date){
        return item.IsLunar && Dates.HasLunar(date)
            ? "农历"+Dates.LunarFull(date)+"  ·  周"+"日一二三四五六"[(int)date.DayOfWeek] : Stamp(date);
    }
    public static string When(int days){return days>0?"还有":days<0?"已过":"就是今天";}
    public static string Summary(int days){return days==0?"就是今天":When(days)+" "+Math.Abs(days)+" 天";}
    public static string Reminder(int value){return value<0?"不提醒":value==0?"当天提醒":"提前 "+value+" 天提醒";}
    public static string[] Categories={"生活","生日","纪念日","节日","工作","学习","旅行"};
    public static string Tone(string cat){
        string[] day={"#337763","#CF6F35","#C55067","#D28323","#526EAC","#8165B4","#2389A4"};
        string[] night={"#70CBB3","#F6AF7D","#FF92A8","#FFBD65","#96B5FF","#BEA5F9","#78C9E5"};
        return (Dark?night:day)[Math.Max(0,Array.IndexOf(Categories,cat))];
    }
    public static Border Badge(string cat){
        string[] bg={"#E3F3EC","#FCECE1","#FCE5EC","#FEF1DC","#E7EEFF","#F0E8FF","#DFF2F6"};
        var border=Block(Dark?"Soft":bg[Math.Max(0,Array.IndexOf(Categories,cat))],12,Icon(cat,21,Tone(cat)));
        border.Width=border.Height=40;border.ToolTip=cat;return border;
    }
    static readonly Dictionary<string,string> paths=new Dictionary<string,string>{
        {"hourglass","M5,3H19 M5,21H19 M7,3V6Q7,9 12,12Q17,15 17,18V21 M17,3V6Q17,9 12,12Q7,15 7,18V21 M10,7H14 M10,18H14"},
        {"bin","M3,6H21 M9,6V4Q9,3 10,3H14Q15,3 15,4V6 M5,6L6.2,19Q6.4,21 8,21H16Q17.6,21 17.8,19L19,6 M10,10V17M14,10V17"},
        {"ok","M21.5,12A9.5,9.5 0 1 1 2.5,12A9.5,9.5 0 1 1 21.5,12 M7.5,12L10.6,15.2L16.9,8.8"},
        {"info","M21.5,12A9.5,9.5 0 1 1 2.5,12A9.5,9.5 0 1 1 21.5,12 M12,7.5V7.8 M10.5,11H12V16H13.5"},
        {"warn","M10.25,4.3Q12,1.4 13.75,4.3L21.35,17.6Q22.75,20.5 19.4,20.5H4.6Q1.25,20.5 2.65,17.6Z M12,9V13M12,16.3V16.45"},
        {"failed","M21.5,12A9.5,9.5 0 1 1 2.5,12A9.5,9.5 0 1 1 21.5,12 M9,9L15,15M9,15L15,9"},
        {"import","M12,3V15M7.5,10.5L12,15L16.5,10.5 M4,14V19Q4,21 6,21H18Q20,21 20,19V14"},
        {"contrast","M12,2A10,10 0 1 1 12,22A10,10 0 1 1 12,2 M12,2V22M15,4V20M18,5V19M20,7V17"},
        {"list","M8,5H21M8,12H21M8,19H21M3,5H4M3,12H4M3,19H4"},
        {"calendar","M5,5H19Q21,5 21,7V19Q21,21 19,21H5Q3,21 3,19V7Q3,5 5,5Z M7,3V7M17,3V7M3,10H21M7,14H8M12,14H13M16,14H17M7,17H8M12,17H13"},
        {"calc","M6,2H18Q20,2 20,4V20Q20,22 18,22H6Q4,22 4,20V4Q4,2 6,2Z M8,7H16M8,11H8.5M12,11H12.5M16,11H16.5M8,14.5H8.5M12,14.5H12.5M16,14.5V18M8,18H8.5M12,18H12.5"},
        {"image","M5,3H19Q21,3 21,5V19Q21,21 19,21H5Q3,21 3,19V5Q3,3 5,3Z M3,17L8,12 11,15 16,10 21,15 M10,8A1.5,1.5 0 1 1 7,8A1.5,1.5 0 1 1 10,8"},
        {"drop","M12,2 Q18,10 19,13 A7,7 0 1 1 5,13 Q6,10 12,2Z M9,15Q9,17 11,17.5"},
        {"all","M4,3H9Q10,3 10,4V9Q10,10 9,10H4Q3,10 3,9V4Q3,3 4,3Z M15,3H20Q21,3 21,4V9Q21,10 20,10H15Q14,10 14,9V4Q14,3 15,3Z M4,14H9Q10,14 10,15V20Q10,21 9,21H4Q3,21 3,20V15Q3,14 4,14Z M15,14H20Q21,14 21,15V20Q21,21 20,21H15Q14,21 14,20V15Q14,14 15,14Z"},
        {"search","M17,10A7,7 0 1 1 3,10A7,7 0 1 1 17,10M15,15L21,21"},
        {"plus","M12,4V20 M4,12H20"},{"x","M5,5L19,19 M5,19L19,5"},{"min","M4,12H20"},{"max","M5,5H19V19H5Z"},{"restore","M8,7V4H20V16H17M4,8H16V20H4Z"},
        {"right","M9,5L16,12 9,19"},{"left","M15,5L8,12 15,19"},{"down","M5,9L12,16 19,9"},
        {"pin","M13,3L21,11 19,13 17,12 13,16 13,20 4,11 8,11 12,7 11,5Z M8.5,15.5L3,21"},
        {"top","M7,3H17L16,6V11L20,15H4L8,11V6Z M12,15V22"},
        {"clock","M22,12A10,10 0 1 1 2,12A10,10 0 1 1 22,12M12,6V12L16,14"},
        {"past","M3,5V11H9 M3,11A9,9 0 1 1 5,18M12,7V12L15,14"},
        {"settings","M4,6H11M16,6H20M4,12H7M12,12H20M4,18H13M18,18H20 M16,6A2.5,2.5 0 1 1 11,6A2.5,2.5 0 1 1 16,6M12,12A2.5,2.5 0 1 1 7,12A2.5,2.5 0 1 1 12,12M18,18A2.5,2.5 0 1 1 13,18A2.5,2.5 0 1 1 18,18"},
        {"widget","M4,4H20Q22,4 22,6V17Q22,19 20,19H4Q2,19 2,17V6Q2,4 4,4Z M12,11H19V16H12Z"},
        {"sort","M6,4V20M2,16L6,20 10,16 M12,6H22M12,11H19M13,16H17"},
        {"repeat","M3,11V9Q3,5 7,5H20M16,2L20,5 16,8M21,13V15Q21,19 17,19H4M8,16L4,19 8,22"},
        {"bell","M12,3Q6,3 6,10Q6,14 3,17H21Q18,14 18,10Q18,3 12,3 M10,20Q12,23 14,20"},
        {"pen","M4,16L16,4Q18,2 20,4Q22,6 20,8L8,20 3,21Z M14,6L18,10"},
        {"生活","M3,8H17V14Q17,20 11,20H9Q3,20 3,14Z M17,9H19C24,9 23,15 17,15 M6,3V5M10,2V5M14,3V5"},
        {"生日","M3,20V12Q3,10 5,10H19Q21,10 21,12V20Z M3,14Q6,18 9,14Q12,18 15,14Q18,18 21,14 M7,7V5 M12,7V3 M17,7V5"},
        {"纪念日","M12,21C9,18 2,14 2,8C2,3 9,1 12,7C15,1 22,3 22,8C22,14 15,18 12,21Z"},
        {"节日","M3,8H21V12H3Z M5,12V21H19V12 M12,8V21 M12,8C1,8 5,-2 10,4L12,8C23,8 19,-2 14,4Z"},
        {"工作","M4,7H20Q22,7 22,9V18Q22,20 20,20H4Q2,20 2,18V9Q2,7 4,7Z M8,7V4H16V7 M2,11Q12,16 22,11M12,12V15"},
        {"学习","M12,6Q8,3 2,5V19Q7,17 12,20Q17,17 22,19V5Q16,3 12,6V20"},
        {"旅行","M3,8L5,6 11,8 16,3Q19,1 21,3Q23,5 20,8L15,13 17,19 15,21 10,15 6,18 3,18 6,13Z"}
    };
    public static Viewbox Icon(string key,double size,string color,bool fill=false){
        var path=new System.Windows.Shapes.Path{Data=Geometry.Parse(paths[key]),Stroke=B(color),StrokeThickness=1.8,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        if(fill)path.Fill=B(color);
        var surface=new Canvas{Width=24,Height=24};surface.Children.Add(path);
        return new Viewbox{Child=surface,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
    }
}
}
