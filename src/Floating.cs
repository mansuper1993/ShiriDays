using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Shiri {
    internal sealed class FloatStyle {
        public string Id="";
        public bool Open,Plain,DarkText,Top=true;
        public int X=-32000,Y=-32000;
    }
    internal sealed class WindowLayout {
        internal readonly Dictionary<string,FloatStyle> Entries=new Dictionary<string,FloatStyle>();
        internal FloatStyle Main=new FloatStyle();
        internal static WindowLayout Read(string dataFile,Book book) {
            var value=new WindowLayout();
            var ids=new HashSet<string>(book.Items.Select(d=>d.Id));
            string path=dataFile+".windows";
            try{
                if(!File.Exists(path)||new FileInfo(path).Length>1024*1024)return value;
                foreach(var line in File.ReadAllLines(path)){
                    var fields=line.Split('|');
                    int x,y;
                    if(fields.Length!=7||!int.TryParse(fields[1],out x)||!int.TryParse(fields[2],out y))continue;
                    var option=new FloatStyle{Id=fields[0],X=x,Y=y,Plain=fields[3]=="1",DarkText=fields[4]=="1",Top=fields[5]=="1",Open=fields[6]=="1"};
                    if(option.Id=="")value.Main=option;
                    else if(ids.Contains(option.Id)||MainWindow.VisitIndex(option.Id)>=0)value.Entries[option.Id]=option;
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return value;
        }
        internal void Save(string dataFile){
            var all=new[]{Main}.Concat(Entries.Values);
            string text=String.Join("\n",all.Select(x=>String.Join("|",new[]{x.Id,x.X.ToString(),x.Y.ToString(),x.Plain?"1":"0",x.DarkText?"1":"0",x.Top?"1":"0",x.Open?"1":"0"})));
            var bytes=Encoding.UTF8.GetBytes(text);
            CoverStore.SafeWrite(dataFile+".windows",s=>s.Write(bytes,0,bytes.Length));
        }
    }
    public partial class MainWindow {
        internal readonly Dictionary<string,Mini> detached=new Dictionary<string,Mini>();
        internal WindowLayout layoutState;
        internal void SaveLayout(){
            try{layoutState.Save(dataFile);}
            catch(Exception e){if(!testing&&!exiting)Notice.Warn(this,"未能保存悬浮窗布局","下次启动时，小窗可能会恢复到之前的位置。",e.Message);}
        }
        internal void UpdateWindows(){
            if(mini!=null)mini.UpdateCard();
            foreach(var win in detached.Values.ToList())win.UpdateCard();
        }
        internal void RestoreDetached(){
            foreach(var pref in layoutState.Entries.Values.Where(p=>p.Open).ToList()){
                int who=VisitIndex(pref.Id);
                if(who>=0&&FindVisit(who)==null)continue;
                if(!detached.ContainsKey(pref.Id))StartDetached(pref);
            }
        }
        internal void CloseDetached(){
            foreach(var window in detached.Values.ToArray())window.Close();
        }
        internal void ReconcileWindows(){
            var ids=new HashSet<string>(book.Items.Select(d=>d.Id));
            bool save=false;
            foreach(var key in layoutState.Entries.Keys.Where(k=>!ids.Contains(k)&&VisitIndex(k)<0).ToArray()){
                Mini win;if(detached.TryGetValue(key,out win))win.Close();
                layoutState.Entries.Remove(key);save=true;
            }
            if(save)SaveLayout();
        }
        internal void ToggleFloating(DayItem d){
            if(!book.Items.Any(x=>x.Id==d.Id))return;
            ToggleDetached(d.Id);
        }
        internal void ToggleDetached(string id){
            Mini active;
            if(detached.TryGetValue(id,out active)){active.Close();return;}
            FloatStyle state;
            if(!layoutState.Entries.TryGetValue(id,out state)){
                state=new FloatStyle{Id=id};
                layoutState.Entries.Add(id,state);
            }
            StartDetached(state);SaveLayout();
            if(showVisits&&VisitIndex(id)>=0)Refresh();
        }
        void StartDetached(FloatStyle pref){
            var w=new Mini(this,pref);
            if(pref.X==-32000)PlaceAvailable(w);
            pref.Open=true;pref.X=(int)w.Left;pref.Y=(int)w.Top;
            detached.Add(pref.Id,w);
            w.Closed+=delegate{
                detached.Remove(pref.Id);
                if(!exiting){pref.Open=false;SaveLayout();if(showVisits&&VisitIndex(pref.Id)>=0)Refresh();}
            };
            if(testing){w.ShowActivated=false;w.Topmost=false;w.Opacity=0;}
            w.Show();
        }
        IEnumerable<Mini> WindowsNow(){
            if(mini!=null)yield return mini;
            foreach(var d in detached.Values)yield return d;
        }
        internal void PlaceAvailable(Mini target){
            var others=WindowsNow().Where(x=>x!=target).Select(x=>new Rect(x.Left,x.Top,x.Width,x.Height)).ToList();
            var area=SystemParameters.WorkArea;
            for(double col=area.Right-target.Width-22;col>=area.Left;col-=target.Width+7)
                for(double row=area.Top+24;row+target.Height<=area.Bottom;row+=target.Height+5){
                    var rect=new Rect(col,row,target.Width,target.Height);
                    if(others.Any(o=>o.IntersectsWith(rect)))continue;
                    target.Left=col;target.Top=row;return;
                }
            SetSlot(target,others.Count);
        }
        void SetSlot(Mini win,int index){
            var area=SystemParameters.WorkArea;
            double dx=win.Width+8,dy=(mini!=null&&choices.Multi?245:158)+6;
            int cols=Math.Max(1,(int)((area.Width-32)/dx)),rows=Math.Max(1,(int)((area.Height-32)/dy));
            double n=(index/(rows*cols)%5)*23;
            var p=Mini.Fitted(new Point(area.Right-win.Width-22-(index/rows%cols)*dx-n,area.Top+24+(index%rows)*dy+n),new Size(win.Width,win.Height),area,false);
            win.Left=p.X;win.Top=p.Y;
        }
        internal void FindWindows(){
            if(detached.Count==0&&mini==null){ResetMini();return;}
            int i=0;
            foreach(var w in WindowsNow().ToList()){
                SetSlot(w,i++);w.RememberLocation();
                if(!w.Topmost&&!testing){w.Topmost=true;w.Topmost=false;}
            }
        }
    }
    public partial class Mini {
        internal readonly FloatStyle style;
        bool Independent{get{return !String.IsNullOrEmpty(style.Id);}}
        internal void ToggleTop(){
            if(Independent){style.Top=!style.Top;Topmost=style.Top;host.SaveLayout();}
            else{host.book.WidgetTop=!host.book.WidgetTop;Topmost=host.book.WidgetTop;host.Persist();}
            UpdateCard();
        }
        internal void ToggleInk(){style.DarkText=!style.DarkText;host.SaveLayout();UpdateCard();}
        internal void TogglePlain(){style.Plain=!style.Plain;host.SaveLayout();UpdateCard();}
    }
}
