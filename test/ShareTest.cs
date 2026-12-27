using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Diagnostics;
namespace Shiri {
public partial class MainWindow:Window{
    [STAThread]
    public static void Main() {
        var titles=new[]{"新年第一天",new string('山',120),"第一次在海边看见日出", "春日里的约定",new string('W',120)};
        var covers=new[]{"coast","peaks","dusk","spring","coast"};
        var categories=new[]{"节日","纪念日","旅行","生活","工作"};
        DateTime now = new DateTime(2026,12,26);
        int[] spans={6,25730,-438,0,1};
        for(int i=0;i<titles.Length;i++){
            var item=new DayItem{Title=titles[i],Category=categories[i],Cover=covers[i],Date=now.AddDays(spans[i])};
            var watch=Stopwatch.StartNew();
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(CardArt(item,now)));
            using(var stream = File.Create("../test/Share"+i+".png"))png.Save(stream);
            Console.WriteLine(i+" "+watch.ElapsedMilliseconds);
        }
    }
}
}
