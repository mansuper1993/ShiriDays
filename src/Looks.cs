using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shiri {
public static class Looks {
    public static string Name(DayItem d){
        switch (d.StyleId) {
            case "love":case "birthday":case "exam":return d.StyleId;
            case "photo":if(d.Photo!=null)return "photo";break;
        }
        return d.Cover??"coast";
    }
    public static string Ink(DayItem d){
        switch(Name(d)){
            case "love":return "#732D4F";
            case "birthday":return "#733A1F";
            case "exam":return "#1F405B";
            case "photo":return "#192F3B";
            default:return "#143D3B";
        }
    }
    public static string Accent(DayItem d){
        switch(Name(d)){
            case "love":return "#B93660";
            case "birthday":return "#B64A16";
            case "exam":return "#235F99";
            case "spring":return "#A64644";
            case "dusk":return "#AC4D32";
            case "peaks":return "#206458";
            case "photo":return "#295D68";
            default:return "#12695F";
        }
    }
    public static string ThemeLabel(DayItem d){
        switch(Name(d)){
            case "love":return "恋爱";
            case "birthday":return "生日";
            case "exam":return "考试";
            case "photo":return "我的照片";
            case "dusk":return "晚霞";
            case "spring":return "春日";
            case "peaks":return "山峰";
            default:return "海岸";
        }
    }
    // Cache at most one decoded bitmap per still-referenced immutable photo, rather than per pan position.
    static readonly ConditionalWeakTable<byte[],WeakReference> Cache=new ConditionalWeakTable<byte[],WeakReference>();
    static readonly ConditionalWeakTable<byte[],WeakReference> Thumbnails=new ConditionalWeakTable<byte[],WeakReference>();
    public static byte[] LoadPhoto(string path){
        using(var s=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            if(s.Length>40*1024*1024L||s.Length<10)throw new InvalidDataException("请选择 40 MB 以内的 JPG、PNG 或 BMP 图片。");
            try{
                var decoder=BitmapDecoder.Create(s,BitmapCreateOptions.DelayCreation|BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None);
                if(!(decoder is JpegBitmapDecoder||decoder is PngBitmapDecoder||decoder is BmpBitmapDecoder))throw new InvalidDataException("支持 JPG、PNG 和 BMP 图片。");
                var raw=decoder.Frames[0];
                int w=raw.PixelWidth,h=raw.PixelHeight;
                if(w<1||h<1||w*(long)h>65000000||w>36000||h>36000)throw new InvalidDataException("图片尺寸超出范围，请选用 6500 万像素以内的图片。");
                int orientation=1;
                if(decoder is JpegBitmapDecoder){
                    try{
                        var meta=raw.Metadata as BitmapMetadata;
                        if(meta!=null){object value=meta.GetQuery("/app1/ifd/{ushort=274}");if(value!=null)orientation=Convert.ToInt32(value);}
                    }catch(Exception){orientation=1;}
                }
                s.Position=0;
                var small=new BitmapImage();
                small.BeginInit();small.CacheOption=BitmapCacheOption.OnLoad;small.CreateOptions=BitmapCreateOptions.PreservePixelFormat;
                if(w>=h)small.DecodePixelWidth=Math.Min(2560,w);else small.DecodePixelHeight=Math.Min(2560,h);
                small.StreamSource=s;small.EndInit();small.Freeze();
                BitmapSource src=small;
                // Apply EXIF orientation to the pixels, so no metadata or local path is embedded in a backup.
                Matrix matrix=Matrix.Identity;
                switch(orientation){
                    case 2:matrix.Scale(-1,1);break;
                    case 3:matrix.Rotate(180);break;
                    case 4:matrix.Scale(1,-1);break;
                    case 5:matrix=new Matrix(0,1,1,0,0,0);break;
                    case 6:matrix.Rotate(90);break;
                    case 7:matrix=new Matrix(0,-1,-1,0,0,0);break;
                    case 8:matrix.Rotate(270);break;
                }
                if(!matrix.IsIdentity)src=new TransformedBitmap(src,new MatrixTransform(matrix));
                int width=src.PixelWidth,height=src.PixelHeight;
                var visual=new DrawingVisual();
                using(var g=visual.RenderOpen()){
                    var area=new Rect(0,0,width,height);
                    g.DrawRectangle(Brushes.White,null,area);g.DrawImage(src,area);
                }
                var clean=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
                clean.Render(visual);
                using(var ms=new MemoryStream()){
                    var enc=new JpegBitmapEncoder{QualityLevel=91};
                    enc.Frames.Add(BitmapFrame.Create(clean));enc.Save(ms);
                    if(ms.Length>10*1024*1024)throw new InvalidDataException("压缩后的照片过大，请降低图片分辨率。");
                    return ms.ToArray();
                }
            }
            catch(InvalidDataException){throw;}
            catch(Exception ex){throw new InvalidDataException("这张图片无法读取，请尝试其他 JPG、PNG 或 BMP 文件。",ex);}
        }
    }
    internal static BitmapSource Decoded(byte[] bytes,bool thumbnail=false){
        var entry=(thumbnail?Thumbnails:Cache).GetValue(bytes,x=>new WeakReference(null));
        var cached=entry.Target as BitmapSource;if(cached!=null)return cached;
        if(bytes.Length<4||bytes.Length>10*1024*1024||bytes[0]!=255||bytes[1]!=216)
            throw new InvalidDataException("照片内容无法识别。");
        using(var s=new MemoryStream(bytes,false)){
            var jpeg=new JpegBitmapDecoder(s,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
            int w=jpeg.Frames[0].PixelWidth,h=jpeg.Frames[0].PixelHeight;
            if(w<1||h<1||w>2560||h>2560)throw new InvalidDataException("照片尺寸无效。");
            s.Position=0;
            var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=s;
            if(thumbnail && Math.Max(w,h)>384){
                if(w>h)image.DecodePixelWidth=384;else image.DecodePixelHeight=384;
            }
            image.EndInit();image.Freeze();entry.Target=image;return image;
        }
    }
    public static ImageSource Picture(DayItem item){return Frame(item,4.0);}
    internal static ImageSource Frame(DayItem item,double aspect,bool thumbnail=false){
        var name=Name(item);
        if(name!="photo")return Ui.Picture(name);
        var img=Decoded(item.Photo,thumbnail);
        const double h=600;
        double w=h*aspect;
        double scale=Math.Max(w/img.PixelWidth,h/img.PixelHeight)*Math.Min(250,Math.Max(100,item.PhotoZoom))/100.0;
        double dx=img.PixelWidth*scale,dy=img.PixelHeight*scale;
        var group=new DrawingGroup{ClipGeometry=new RectangleGeometry(new Rect(0,0,w,h))};
        using(var g=group.Open()){
            g.DrawImage(img,new Rect((w-dx)*item.PhotoX/100.0,(h-dy)*item.PhotoY/100.0,dx,dy));
        }
        group.Freeze();var output=new DrawingImage(group);output.Freeze();return output;
    }
    public static FrameworkElement Preview(DayItem d){return Surface(d,DateTime.Today,false,false);}
    public static Border Surface(DayItem item,DateTime asOf,bool compact,bool plain,bool darkText=false){
        var date=Dates.Occurs(item,asOf);
        int delta=(date-asOf.Date).Days;
        return Counter(item,Ui.When(delta),Math.Abs(delta).ToString(),delta==0?"":"天",
            Ui.Stamp(item,date),compact,plain,darkText,"DayCount");
    }
    // A desktop card always has a title, a quantity (or status) and one caption.
    // Use the same artwork, typography and contrast rules for both kinds of card.
    internal static Border Counter(DayItem item,string lead,string value,string suffix,string caption,
                                   bool compact,bool plain,bool darkText,string countName){
        bool night=plain?!darkText:Ui.Dark;
        bool photo=Name(item)=="photo";
        var root=Ui.Block("#01000000",plain?0:compact?14:17);
        var layout=new Grid();root.Child=layout;
        if(!plain){
            var art=new ImageBrush(Picture(item)){Stretch=photo?Stretch.Fill:Stretch.UniformToFill,AlignmentX=AlignmentX.Center};
            if(photo)root.SizeChanged+=delegate{
                if(root.ActualWidth>0&&root.ActualHeight>0)
                    art.ImageSource=Frame(item,root.ActualWidth/root.ActualHeight);
            };
            else root.SizeChanged+=delegate{
                double ratio=root.ActualWidth/Math.Max(root.ActualHeight,1);
                if(ratio<=0)return;
                // Keep the subject on the right of the numbers in narrow widgets.
                double span=Math.Min(1,ratio/4.0);
                art.Viewbox=new Rect((1-span)*.79,0,span,1);
                if(ratio>4.85){
                    // Wide monitors get a longer paper margin instead of a distorted illustration.
                    double portion=4.65/ratio;
                    art.Viewport=new Rect(1-portion,0,portion,1);
                    var bg=new DrawingGroup();
                    var area=new Rect(0,0,ratio,1);
                    using(var g=bg.Open()){
                        var edge=new ImageBrush(art.ImageSource){Viewbox=new Rect(0,0,.001,1),Stretch=Stretch.Fill};
                        g.DrawRectangle(edge,null,area);
                        g.DrawRectangle(art,null,area);
                    }
                    root.Background=new DrawingBrush(bg){Stretch=Stretch.Fill};
                }else{
                    art.Viewport=new Rect(0,0,1,1);
                    root.Background=art;
                }
            };
            root.Background=art;
            if(night||photo||compact){
                var shade=Ui.Block("Panel",compact?14:17);
                var fade=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
                var left=night?Color.FromRgb(15,34,43):Color.FromRgb(249,249,244);
                var solid=left;solid.A=245;var mid=left;mid.A=202;var clear=left;clear.A=(byte)(night?53:0);
                fade.GradientStops.Add(new GradientStop(solid,0));fade.GradientStops.Add(new GradientStop(mid,compact?.42:.36));
                fade.GradientStops.Add(new GradientStop(clear,compact&&!photo?.63:compact?.83:.75));shade.Background=fade;layout.Children.Add(shade);
            }
        }
        var ink=plain?(darkText?"#122329":"#FFFFFF"):night?"#F8FFFE":Ink(item);
        string number=night||plain?ink:Accent(item);
        var dim=night||plain?ink:photo?"#294C50":"#435157";
        var text=new StackPanel{Width=compact?(plain?286:198):310,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
        var title=Ui.T(String.IsNullOrWhiteSpace(item.Title)?"我的日子":item.Title,compact?18:23,ink,true);
        title.ToolTip=item.Title;text.Children.Add(title);
        var row=Ui.Row();row.Margin=Ui.M(0,compact?3:4,0,compact?4:6);
        if(suffix==""){
            var status=Ui.T(lead,compact?28:42,number,true);
            status.Name=countName;row.Children.Add(status);
        }else{
            var prefix=Ui.T(lead,compact?14:18,ink,true);prefix.Margin=Ui.M(0,compact?14:25,compact?6:10);row.Children.Add(prefix);
            var n=Ui.T(value,compact?(value.Length>3?32:43):(value.Length>3?53:69),number,true);
            TextOptions.SetTextFormattingMode(n,TextFormattingMode.Ideal);
            n.Name=countName;n.FontFamily=new FontFamily("Segoe UI Semibold");n.Margin=Ui.M(0,-7);row.Children.Add(n);
            var unit=Ui.T(suffix,compact?14:18,ink,true);unit.Margin=Ui.M(compact?6:10,compact?14:25);row.Children.Add(unit);
        }
        text.Children.Add(row);text.Children.Add(Ui.T(caption,compact?12:14,dim));
        if(plain)text.Effect=FloatingShadow(darkText);
        var v=new Viewbox{Child=text,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Margin=compact?new Thickness(18,16,14,17):new Thickness(30,16,26,16)};
        layout.Children.Add(v);return root;
    }
    internal static System.Windows.Media.Effects.DropShadowEffect FloatingShadow(bool black){
        return new System.Windows.Media.Effects.DropShadowEffect{ShadowDepth=1,BlurRadius=5,Direction=270,Opacity=.93,Color=black?Colors.White:Colors.Black};
    }
}
}
