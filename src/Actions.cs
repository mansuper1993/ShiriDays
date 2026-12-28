using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace Shiri {
public partial class MainWindow {
    internal bool Persist(bool silent=false){
        try{Store.Save(dataFile,book);return true;}
        catch(Exception ex){
            if(!silent&&!testing)Notice.Warn(this,"未能保存更改","请检查数据文件的写入权限和磁盘空间。",dataFile+"\n"+ex.Message);
            return false;
        }
    }
    internal bool Change(Action change){
        var copy=book.Items.Select(x=>x.Copy()).ToList();
        var oldFocus=book.FocusId;
        change();
        try {CoverStore.Commit(dataFile,copy,book);}
        catch(Exception ex){
            book.Items=copy;book.FocusId=oldFocus;Refresh();
            if(!testing)Notice.Warn(this,"未能保存日子","已保留之前的内容，请检查后重试。",ex.Message);
            return false;
        }
        Refresh();return true;
    }
    internal void Pin(DayItem item){
        Change(delegate{
            item.Pinned=!item.Pinned;
            if(item.Pinned)book.FocusId=item.Id;
            else if(book.FocusId==item.Id)book.FocusId="";
        });scroller.ScrollToTop();
    }
    internal void Commit(DayItem old,DayItem updated){
        if(Change(delegate{
            if(old==null)book.Items.Add(updated);
            else book.Items[book.Items.IndexOf(old)]=updated;
            if(updated.Pinned&&(old==null||!old.Pinned))book.FocusId=updated.Id;
            if(!updated.Pinned&&old!=null&&old.Pinned&&book.FocusId==updated.Id)book.FocusId="";
        })){
            if(showProgress||showVisits){showProgress=showVisits=false;Refresh();}
            if(inMonth){
                if(old==null||updated.Date!=old.Date)monthPick=updated.Date;
                Refresh();
            }
            if(!Matches(updated,filter)||search.Text.Length>0)Switch(views[0]);
            scroller.ScrollToTop();
            foreach(UIElement child in list.Children){
                var row=child as Grid;
                if(row!=null&&row.Tag==updated){
                    scroller.UpdateLayout();row.BringIntoView();break;
                }
            }
            if(!testing)NotifyDue(DateTime.Now);
        }
    }
    internal void NewOn(DateTime date){Edit(null,date);}
    internal void Edit(DayItem item,DateTime? start=null){
        var draft=item==null?DayItem.NewDay(start??(inMonth?monthPick:DateTime.Today.AddDays(1)),
            Ui.Categories.Contains(filter)?filter:"生活"):item.Copy();
        if(item==null)draft.Pinned=filter==views[1];
        var editor=new Editor(draft){Owner=this,Icon=Icon};
        if(editor.ShowDialog()==true)Commit(item,draft);
    }
    Window Dialog(string title,int width,StackPanel body) {
        var w=new Window{Title=title,Owner=this,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,SizeToContent=SizeToContent.Height,
            Width=Math.Min(width,SystemParameters.WorkArea.Width-12),MaxHeight=SystemParameters.WorkArea.Height-16};
        Ui.WindowStyleFor(w);
        body.Margin=new Thickness(24,22,24,22);w.Content=Ui.Scroller(body);
        Sheet.Apply(w);
        return w;
    }
    TextBlock Words(string text,int size=13,string tone="Hint"){
        var t=Ui.T(text,size,tone);t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;
        t.LineHeight=size+8;t.Margin=Ui.M(0,4,0,5);return t;
    }
    void Field(StackPanel p,string label,string value){
        var line=Ui.GridOf("85,*","a");
        var t=Ui.T(label,13,"Hint");t.VerticalAlignment=VerticalAlignment.Top;t.Margin=Ui.M(0,6);Ui.Put(line,t);
        Ui.Put(line,Words(value,14,"Ink"),1);p.Children.Add(line);
    }
    internal Window MakeDetails(DayItem d){
        var body=new StackPanel();
        var w=Dialog("日子详情",602,body);
        var draft=d.Copy();
        var banner=new Border{Height=155,Margin=Ui.M(0,0,0,14)};body.Children.Add(banner);
        if(d.Title.Length>11)Field(body,"名称",d.Title);
        var field=new DayDateField(d);
        field.View.Margin=Ui.M(0,0,0,10);
        body.Children.Add(field.View);
        Field(body,"分类",d.Category);
        if(!String.IsNullOrWhiteSpace(d.Note)){
            var notes=Ui.Scroller(Words(d.Note,14,"Ink"));notes.MaxHeight=112;
            var panel=Ui.Block("Page",10,notes);panel.Margin=Ui.M(0,8,0,0);panel.Padding=new Thickness(12,5,12,5);
            body.Children.Add(panel);
        }
        var focus=WidgetButton("FocusDay",delegate{w.Close();SelectWidgetCard(d.Id);});
        var star=Ui.Btn(d.Pinned?"取消置顶":"置顶此日",delegate{w.Close();Pin(d);},"Secondary");
        var del=Ui.Btn("删除",delegate{
            if(Notice.Deletion(w,d).Present()){
                w.Close();Change(delegate{book.Items.Remove(d);if(book.FocusId==d.Id)book.FocusId="";});
            }
        });del.Foreground=Ui.B("Danger");
        var edit=Ui.Btn("编辑",delegate{w.Close();Edit(d);},"Primary");edit.Width=83;
        var share=Ui.Btn(Ui.Row(Ui.Icon("image",16,"Brand"),Ui.T(" 存图",14,"Brand",true)),()=>ExportCard(w,d),"Secondary","导出纪念卡 PNG");
        share.Margin=Ui.M(0,0,8);
        var actions=Ui.GridOf("a,*,a,a,a,a","a");actions.Margin=Ui.M(0,21);
        star.Margin=Ui.M(0,0,8);focus.Margin=Ui.M(0,0,8);
        Ui.Put(actions,del);Ui.Put(actions,share,2);Ui.Put(actions,star,3);Ui.Put(actions,focus,4);Ui.Put(actions,edit,5);
        body.Children.Add(actions);

        // Preview changes locally until the user confirms them.
        var save=Ui.Btn("保存",delegate{
            if(!field.ApplyTo(draft))return;
            if(Change(()=>book.Items[book.Items.IndexOf(d)]=draft)){
                w.Close();if(!testing)NotifyDue(DateTime.Now);
            }else d=book.Items.Single(x=>x.Id==d.Id);
        },"Primary");
        save.Name="SaveCalendar";save.Width=83;save.Margin=Ui.M(10);
        var cancel=Ui.Btn("取消",()=>field.Reset(d),"Secondary");
        var pending=Ui.Row(cancel,save);pending.Margin=actions.Margin;
        pending.HorizontalAlignment=HorizontalAlignment.Right;
        body.Children.Add(pending);
        Action preview=delegate{
            draft=d.Copy();
            bool valid=field.ApplyTo(draft);
            bool changed=!valid||draft.Date!=d.Date.Date||draft.Repeat!=d.Repeat||draft.Alert!=d.Alert;
            actions.Visibility=changed?Visibility.Collapsed:Visibility.Visible;
            pending.Visibility=changed?Visibility.Visible:Visibility.Collapsed;
            save.IsEnabled=valid;
            if(!valid)return;
            banner.Child=Banner(draft,1);
        };
        field.Changed+=preview;
        preview();
        return w;
    }
    internal void Detail(DayItem d){MakeDetails(d).ShowDialog();}
    CheckBox Check(string label,bool value,bool asSwitch=false){
        var box=new CheckBox{Content=label,FontSize=14,IsChecked=value,Foreground=Ui.B("Ink"),
            Padding=Ui.M(8,0,0),Margin=Ui.M(0,9,0,9),VerticalContentAlignment=VerticalAlignment.Center};
        if(asSwitch){
            box.Style=(Style)Application.Current.FindResource("SettingSwitch");
            box.Margin=box.Padding=new Thickness(0);
        }
        return box;
    }
    internal Window MakeSettings(){
        var p=new StackPanel();var w=Dialog("偏好设置",494,p);
        w.MaxHeight=Math.Min(w.MaxHeight,648);
        var scroll=(ScrollViewer)w.Content;
        var shell=Ui.GridOf("*","*,a");
        shell.Background=Ui.B("Panel");
        w.Content=shell;
        Ui.Put(shell,scroll);
        p.Margin=new Thickness(24,17,24,12);
        var startupTitle=Ui.T("启动",17,"Ink",true);
        startupTitle.Margin=Ui.M(0,0,0,5);
        p.Children.Add(startupTitle);
        var autoStart=Check("开机自启",startup.Enabled,true);
        var startToTray=Check("自启时收起主窗口",startup.ToTray,true);
        autoStart.Name="AutoStart";startToTray.Name="StartToTray";
        if(NameScope.GetNameScope(w)==null)NameScope.SetNameScope(w,new NameScope());
        w.RegisterName(autoStart.Name,autoStart);w.RegisterName(startToTray.Name,startToTray);
        p.Children.Add(autoStart);p.Children.Add(startToTray);
        Action updateDependency=delegate{
            startToTray.IsEnabled=autoStart.IsChecked==true;
        };
        autoStart.Checked+=delegate{updateDependency();};
        autoStart.Unchecked+=delegate{updateDependency();};
        updateDependency();
        var startupError=Words("",12,"Amber");
        Action showError=delegate{
            startupError.Text=startup.Error??"";
            startupError.Visibility=String.IsNullOrWhiteSpace(startupError.Text)?Visibility.Collapsed:Visibility.Visible;
        };
        showError();p.Children.Add(startupError);
        p.Children.Add(new Border{Height=1,Background=Ui.B("Hair"),Margin=Ui.M(0,12,0,13)});
        var display=Ui.T("显示与提醒",17,"Ink",true);display.Margin=Ui.M(0,0,0,5);p.Children.Add(display);
        var dark=Check("深色模式",book.Dark,true);var stay=Check("主窗口始终置顶",book.TopMost,true);
        var tray=Check("关闭主窗口时，收起到系统托盘",book.Tray,true);
        p.Children.Add(dark);p.Children.Add(stay);p.Children.Add(tray);
        var timeField=TimeEntry(choices.TimeText);
        var clockRow=Ui.Row(Ui.T("每日提醒时间",14),timeField,Ui.T("本机时间 · 24 小时制",12,"Hint"));clockRow.Margin=Ui.M(0,5,0,4);p.Children.Add(clockRow);
        var timeNote=Words("请填写有效时间，例如 08:30 或 21:00。",13,"Danger");
        timeNote.Visibility=Visibility.Collapsed;p.Children.Add(timeNote);
        timeField.TextChanged+=delegate{timeNote.Visibility=Visibility.Collapsed;};
        var multi=Check("小窗多卡模式（开启最多 3 张，关闭仅 1 张）",choices.Multi,true);
        multi.ToolTip="开启后，主卡下方最多显示两条摘要。关闭后只显示主卡。";
        p.Children.Add(multi);
        var plain=Check("小窗透明无底色，仅显示文字",choices.Plain,true);p.Children.Add(plain);
        plain.ToolTip="悬停小窗后，点水滴切换透明模式，点半圆切换字色。";
        var home=Ui.Btn("找回小窗",ResetMini,"Secondary","将小窗移回主屏幕右上角");
        var slider=new Slider{Minimum=50,Maximum=100,TickFrequency=5,SmallChange=5,LargeChange=10,IsSnapToTickEnabled=true,Value=choices.Opacity,Width=132,VerticalAlignment=VerticalAlignment.Center,Margin=Ui.M(11,0,7,0)};
        var valueText=Ui.T(choices.Opacity+"%",13,"Hint");valueText.Width=49;
        slider.ValueChanged+=delegate{valueText.Text=((int)slider.Value)+"%";};
        p.Children.Add(Ui.Row(Ui.T("小窗不透明度",14),slider,valueText,home));
        var mid=Ui.T("本地数据",17,"Ink",true);mid.Margin=Ui.M(0,19,0,6);p.Children.Add(mid);
        p.Children.Add(Words("封面备份包含所选照片的本机副本。导入只新增日子，不覆盖已有记录。人生进度和小窗样式仅保存在本机。"));
        var folder=new TextBox{IsReadOnly=true,Background=Ui.B("Page"),Foreground=Ui.B("Hint"),FontSize=12,TextWrapping=TextWrapping.Wrap,BorderThickness=new Thickness(0),Padding=new Thickness(8),Text=dataFile,Margin=Ui.M(0,4,0,12)};
        p.Children.Add(folder);
        var export=Ui.Btn("导出备份",()=>ExportFile(w),"Secondary");
        var import=Ui.Btn("导入备份",()=>ImportFile(w),"Secondary");export.Margin=Ui.M(0,0,10);
        p.Children.Add(Ui.Row(export,import));
        var help=Words("Ctrl + N  新建      Ctrl + F  搜索      Ctrl + M  桌面小窗",12);help.Margin=Ui.M(0,14,0,2);p.Children.Add(help);
        var row=Ui.GridOf("a,*,a,a","a");
        var quit=Ui.Btn("退出拾日",delegate{w.Close();Quit();});
        var cancel=Ui.Btn("取消",w.Close);cancel.Margin=Ui.M(0,0,8);
        var ok=Ui.Btn("保存设置",delegate{
            int minutes;
            if(!LocalChoices.TryMinutes(timeField.Text,out minutes)){
                timeNote.Visibility=Visibility.Visible;timeField.Focus();timeNote.BringIntoView();return;
            }
            bool a=book.Dark,b=book.TopMost,c=book.Tray;
            book.Dark=dark.IsChecked==true;book.TopMost=stay.IsChecked==true;book.Tray=tray.IsChecked==true;
            if(Persist()){
                if(!SaveStartup(w,autoStart.IsChecked==true,startToTray.IsChecked==true)){
                    bool changed=book.Dark!=a||book.TopMost!=b||book.Tray!=c;
                    book.Dark=a;book.TopMost=b;book.Tray=c;
                    if(changed)Persist();
                    showError();scroll.ScrollToTop();autoStart.Focus();return;
                }
                choices.Multi=multi.IsChecked==true;choices.Opacity=(int)slider.Value;choices.Minutes=minutes;
                choices.Plain=plain.IsChecked==true;
                SaveChoices();w.Close();Build(search.Text);if(!testing)NotifyDue(DateTime.Now);
            }
            else {book.Dark=a;book.TopMost=b;book.Tray=c;}
        },"Primary");
        Ui.Put(row,quit);Ui.Put(row,cancel,2);Ui.Put(row,ok,3);
        var footer=new Border{BorderThickness=new Thickness(0,1,0,0),BorderBrush=Ui.B("Hair"),
            Padding=new Thickness(16,13,24,14),Child=row};
        Ui.Put(shell,footer,0,1);return w;
    }
    void Settings(){MakeSettings().ShowDialog();}
    void ExportFile(Window parent){
        var dlg=new SaveFileDialog{Title="导出拾日备份",FileName="拾日备份-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"),Filter="日子和封面（含照片） (*.shiri)|*.shiri|仅日期及备注 (*.json)|*.json",AddExtension=true,OverwritePrompt=false};
        if(dlg.ShowDialog(parent)!=true)return;
        try{
            if(String.Equals(Path.GetFullPath(dlg.FileName),Path.GetFullPath(dataFile),StringComparison.OrdinalIgnoreCase))
                throw new IOException("请选择其他备份位置。");
            string ext=Path.GetExtension(dlg.FileName).ToLowerInvariant();
            if(ext!=".shiri"&&ext!=".json")throw new IOException("请使用 .shiri 或 .json 文件名。");
            if(!Notice.AllowReplace(parent,dlg.FileName))return;
            if(ext==".shiri")CoverStore.Export(dlg.FileName,book);
            else Store.Save(dlg.FileName,book);
            Notice.Saved(parent,"备份已导出","共保存 "+book.Items.Count+" 个日子"+(ext==".shiri"?"，包含个性化封面。":"，不含个人照片和新主题。"),dlg.FileName);
        }catch(Exception ex){Notice.Warn(parent,"无法导出备份",ex.Message);}
    }
    void ImportFile(Window parent){
        var dlg=new OpenFileDialog{Title="导入拾日备份",Filter="拾日备份 (*.shiri;*.json;*.bak)|*.shiri;*.json;*.bak"};
        if(dlg.ShowDialog(parent)!=true)return;
        try{
            var input=Path.GetExtension(dlg.FileName).Equals(".shiri",StringComparison.OrdinalIgnoreCase)?CoverStore.Import(dlg.FileName):Store.Read(dlg.FileName);
            var incoming=input.Items.Where(x=>!book.Items.Any(d=>String.Equals(x.Id,d.Id,StringComparison.OrdinalIgnoreCase))).ToList();
            if(!incoming.Any()){Notice.Info(parent,"没有新日子","这份备份中没有需要添加的记录。现有日子保持不变。");return;}
            if(!Notice.Create(parent,NoticeKind.Import,"导入 "+incoming.Count+" 个日子？",
                "只添加备份中的新日子，已有日子和偏好设置保持不变。","导入","取消",Path.GetFileName(dlg.FileName)).Present())return;
            if(Change(()=>book.Items.AddRange(incoming))){Switch(views[0]);Notice.Saved(parent,"导入完成","已在「全部日子」中添加 "+incoming.Count+" 个日子。");}
        }catch(Exception ex){Notice.Warn(parent,"无法导入备份",ex.Message);}
    }
}
}
