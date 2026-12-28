using System;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
namespace Shiri {
    // Widget appearance and contact selection are local to this installation.
    internal sealed class LocalChoices {
        public int Minutes=540;
        public int Opacity=100;
        public bool Multi,Plain,DarkText;
        public string MainVisit="";
        public string TimeText{get{return (Minutes/60).ToString("00")+":"+(Minutes%60).ToString("00");}}
        public static bool TryMinutes(string input,out int minutes){
            minutes=0;DateTime clock;
            if(!DateTime.TryParseExact((input??"").Trim().Replace('：',':'),new[]{"H:mm","HH:mm","HHmm"},CultureInfo.InvariantCulture,DateTimeStyles.None,out clock))return false;
            minutes=clock.Hour*60+clock.Minute;return true;
        }
        static string Prefs(string file){return file+".display";}
        public static LocalChoices Read(string file){
            var x=new LocalChoices();
            try{
                string path=Prefs(file);
                if(!File.Exists(path)||new FileInfo(path).Length>256)return x;
                string[] p=File.ReadAllLines(path);
                int n;
                if(p.Length==6){
                    if(TryMinutes(p[0],out n))x.Minutes=n;
                    if(int.TryParse(p[1],out n)&&n>=50&&n<=100)x.Opacity=n;
                    x.Multi=p[2]=="3";
                    x.Plain=p[3]=="1";
                    x.DarkText=p[4]=="1";
                    if(MainWindow.VisitIndex(p[5])>=0)x.MainVisit=p[5];
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return x;
        }
        public void Save(string file){
            string path=Prefs(file);string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                File.WriteAllLines(temp,new[]{TimeText,Opacity.ToString(),Multi?"3":"1",Plain?"1":"0",DarkText?"1":"0",MainVisit});
                if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
    }
    public partial class MainWindow {
        internal void SaveChoices(){
            try{choices.Save(dataFile);}
            catch(Exception ex){
                if(!testing)Notice.Warn(this,"偏好设置未保存","小窗和提醒时间的更改仅在本次运行中生效。",ex.Message);
            }
        }
        TextBox TimeEntry(string label){
            var field=new TextBox{Text=label,Name="AlertClock",Width=77,Height=33,TextAlignment=TextAlignment.Center,
                VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(4),MaxLength=5,Margin=Ui.M(12,0,12),
                Background=Ui.B("Page"),Foreground=Ui.B("Ink"),CaretBrush=Ui.B("Ink"),BorderBrush=Ui.B("Hair")};
            AutomationProperties.SetName(field,"每日提醒时间");return field;
        }
    }
}
