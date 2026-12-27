using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Shiri
{
    public partial class MainWindow
    {
        internal bool showVisits;
        internal int selectedPerson = -1;
        private Border visitLink, visitActions;
        private StackPanel standardActions;

        // Book IDs are GUIDs. A separate prefix keeps family widgets out of the date book.
        internal static int VisitIndex(string id)
        {
            return id!=null && id.Length==7 && id.StartsWith("visit:",StringComparison.Ordinal)
                && id[6]>='0' && id[6]<='5' ? id[6]-'0' : -1;
        }

        internal VisitPlan FindVisit(int person)
        {
            try { return VisitStore.Load(dataFile)[person]; }
            catch (IOException) {return null;}
            catch (InvalidDataException) {return null;}
            catch (UnauthorizedAccessException) {return null;}
        }

        internal void ToggleVisits()
        {
            showVisits = !showVisits;
            inMonth = showProgress = false;
            Refresh();
        }

        private void SaveVisit(int person, VisitPlan plan)
        {
            try
            {
                var plans = VisitStore.Load(dataFile);
                plans[person] = plan;
                VisitStore.Save(dataFile, plans);
                selectedPerson = plan == null ? -1 : person;
            }
            catch (Exception ex)
            {
                Notice.Warn(this, "见面计划未保存", "请检查文件和写入权限，原有计划仍然保留。", ex.Message);
                return;
            }
            if(plan==null)
            {
                string id="visit:"+person;
                Mini floating;
                if(detached.TryGetValue(id,out floating))floating.Close();
                if(layoutState.Entries.Remove(id))SaveLayout();
            }
            Refresh();
        }

        private void EditVisit(int person, VisitPlan plan)
        {
            var editor = new VisitEditor(person, plan, DateTime.Today) { Owner = this };
            if (testing) editor.Opacity=0;
            if (editor.ShowDialog() == true) SaveVisit(person, editor.Result);
        }

        private void ClearVisit(VisitPlan plan)
        {
            string who = VisitPlan.Names[plan.Person];
            if (Notice.Create(this, NoticeKind.Delete, "清除和" + who + "的见面计划？",
                "将移除为" + who + "设置的年龄和见面频率。其他家人的计划和已约好的日子都会保留。",
                "清除计划", "取消").Present()) SaveVisit(plan.Person, null);
        }

        // Plan a real date using the normal day editor. Never silently add a reminder.
        internal static DayItem VisitDraft(int person, DateTime now)
        {
            int days = ((int)DayOfWeek.Saturday - (int)now.DayOfWeek + 7) % 7;
            return new DayItem {
                Title = "和" + VisitPlan.Names[person] + "见面", Category = "生活",
                Date = now.Date.AddDays(days == 0 ? 7 : days), Alert = 1, Cover = "dusk"
            };
        }
        private void ArrangeVisit(int person)
        {
            var draft = VisitDraft(person, DateTime.Today);
            var editor = new Editor(draft) { Owner = this, Icon = Icon };
            if (testing) editor.Opacity=0;
            if (editor.ShowDialog() == true) Commit(null, draft);
        }

        private static Button VisitButton(string name, string glyph, string text, Action click, bool primary)
        {
            string ink = primary ? "BrandOn" : "Ink";
            var button = Ui.Btn(Ui.Row(Ui.Icon(glyph, 16, ink), Ui.T("  " + text, 14, ink, primary)),
                click, primary ? "Primary" : "Secondary", text);
            button.Name = name;
            button.Padding = new Thickness(14, 0, 14, 0);
            button.Height = 38;
            return button;
        }

        private FrameworkElement VisitsPanel()
        {
            VisitPlan[] plans;
            try { plans = VisitStore.Load(dataFile); }
            catch (Exception ex)
            {
                var warning = new StackPanel();
                warning.Children.Add(Ui.T("无法打开见面计划", 19, "Ink", true));
                warning.Children.Add(Words("原有文件已保留。请检查文件内容或读取权限后再试。"));
                warning.Children.Add(Words(dataFile + ".visits\n" + ex.Message));
                var retry = Ui.Btn("重新读取", Refresh, "Secondary");
                retry.HorizontalAlignment = HorizontalAlignment.Left;
                warning.Children.Add(retry);
                return Ui.Scroller(warning);
            }

            if (selectedPerson < 0 || plans[selectedPerson] == null)
                selectedPerson = Array.FindIndex(plans, p => p != null);
            bool demo = selectedPerson < 0;
            var plan = demo ? new VisitPlan { Person=0, Age=60, Until=85, Period=0, Times=2, Start=today } : plans[selectedPerson];
            string who = VisitPlan.Names[plan.Person];
            var share = VisitButton("ExportVisits", "image", "存图", () => ShowVisitArt(plan), false);
            share.ToolTip = "导出见面倒计时海报或图标";
            var primary = demo ? VisitButton("FirstVisit", "plus", "设置妈妈的计划", () => EditVisit(0, null), true)
                : VisitButton("ArrangeVisit", "calendar", "约下一面", () => ArrangeVisit(plan.Person), true);
            primary.ToolTip = demo ? "先为妈妈设置计划，也可点击下方其他家人" : "新建和" + who + "见面的日子，选择日期和提醒";
            var actions = Ui.Row();
            if (!demo)
            {
                string id="visit:"+plan.Person;
                var pin=VisitButton("FloatVisit","widget",detached.ContainsKey(id)?"收起":"悬浮",()=>ToggleDetached(id),false);
                pin.ToolTip=detached.ContainsKey(id)?"收起这张见面卡":"把和"+who+"的见面倒计时放到桌面";
                pin.Margin=Ui.M(0,0,8);actions.Children.Add(pin);
                share.Margin = Ui.M(0, 0, 10); actions.Children.Add(share);
            }
            actions.Children.Add(primary);
            visitActions.Child = actions;

            var content = new StackPanel();
            var people = Ui.GridOf("*,*,*,*,*,*", "62");
            people.Margin = Ui.M(0, 0, 0, 13);
            for (int i=0; i<plans.Length; i++)
            {
                int person = i;
                var p = plans[person];
                string name = VisitPlan.Names[i];
                bool current = selectedPerson == i;
                string count = p == null ? "＋ 设置" : p.Remaining(today) == 0 ? "已到期" : VisitArt.Number(p.Remaining(today)) + " 面";
                var column = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                var title = Ui.T(name, 15, current ? "Brand" : "Ink", true);
                title.HorizontalAlignment=HorizontalAlignment.Center;
                var sub = Ui.T(count, 12, current ? "Brand" : p == null ? "Hint" : "Subtext", current);
                sub.HorizontalAlignment=HorizontalAlignment.Center;sub.Margin=Ui.M(0,3);
                column.Children.Add(title);column.Children.Add(sub);
                var tab = Ui.Btn(column, delegate {
                    if (p == null || current) EditVisit(person, p);
                    else { selectedPerson = person; Refresh(); }
                }, "Plain", p == null ? "设置和" + name + "的见面计划" : (current ? "编辑" : "查看") + "和" + name + "的见面计划");
                tab.Name = "VisitPerson" + i;
                tab.Padding = new Thickness(1);tab.Height = 61;
                tab.Margin = Ui.M(i==0?0:4,0,i==5?0:4);
                tab.BorderThickness = new Thickness(1);
                tab.BorderBrush = Ui.B(current ? "Brand" : "Hair");
                tab.Background = Ui.B(current ? "Tint" : "Panel");
                AutomationProperties.SetName(tab, name + "，" + count);
                Ui.Put(people,tab,i);
            }
            content.Children.Add(people);
            content.Children.Add(VisitArt.Banner(plan,today,demo));
            var chart = VisitArt.Chart(plan,today);
            chart.Margin = Ui.M(0,13);
            content.Children.Add(chart);

            var under = Ui.GridOf("*,a", "a");
            under.Margin = Ui.M(2,9,0);
            string caption = demo ? "以上为示例。选一位家人，填入年龄和见面频率。" :
                "按自设年龄和频率估算，截止 " + plan.End.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture) + "。";
            var note = Ui.T(caption,12,"Hint");
            note.TextWrapping = TextWrapping.Wrap;
            note.ToolTip = "规划日期按设置时的年龄推算，未满一次向上取整。这里不预测寿命。";
            Ui.Put(under,note);
            if (!demo)
            {
                var remove = Ui.IconBtn("bin", () => ClearVisit(plan), "清除和" + who + "的见面计划", 32);
                remove.Name="ClearVisit";
                var edit = Ui.Btn(Ui.Row(Ui.Icon("pen",15,"Brand"),Ui.T("  调整计划",13,"Brand",true)), () => EditVisit(plan.Person,plan));
                edit.Name="EditVisit";edit.Height=34;edit.Padding=Ui.M(10,0,10);
                Ui.Put(under,Ui.Row(edit,remove),1);
            }
            else
            {
                var tryIt=Ui.Btn("用我的数据试试",()=>EditVisit(0,null));
                tryIt.Name="TryVisit";tryIt.Foreground=Ui.B("Brand");tryIt.Height=34;
                Ui.Put(under,tryIt,1);
            }
            content.Children.Add(under);
            var scroll=Ui.Scroller(content);
            scroll.Name="VisitScroll";
            scroll.ScrollChanged += delegate {
                var gap=Ui.M(0,0,scroll.ComputedVerticalScrollBarVisibility==Visibility.Visible?8:0);
                if (content.Margin!=gap) content.Margin=gap;
            };
            return scroll;
        }

        internal Window VisitExportWindow(VisitPlan plan)
        {
            var day=DateTime.Today;
            string who=VisitPlan.Names[plan.Person];
            var body=new StackPanel();
            var dialog=Dialog("保存见面倒计时",514,body);
            var poster=VisitArt.Poster(plan,day);
            var preview=new Image {Source=poster,Stretch=Stretch.Uniform,MaxHeight=365};
            RenderOptions.SetBitmapScalingMode(preview,BitmapScalingMode.HighQuality);
            body.Children.Add(preview);
            var row=Ui.GridOf("66,*,a","60");row.Margin=Ui.M(0,15);
            Ui.Put(row,new Image {Source=VisitArt.Icon(plan,day,128),Height=56,Width=56,HorizontalAlignment=HorizontalAlignment.Left});
            var desc=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
            desc.Children.Add(Ui.T("见面倒计时图标",14,"Ink",true));
            var detail=Ui.T("可用作 Windows 快捷方式图标",12,"Hint");detail.Margin=Ui.M(0,4);
            desc.Children.Add(detail);Ui.Put(row,desc,1);
            var ico=Ui.Btn("存图标 .ico",()=>SaveVisitImage(dialog,plan,day,null),"Secondary");
            ico.Name="SaveVisitIcon";Ui.Put(row,ico,2);body.Children.Add(row);
            var line=Words("图片含家人称呼和估算次数，海报还会显示年龄与频率。导出后数字固定，应用内会按日期更新。",12);
            line.Margin=Ui.M(0,12,0,16);body.Children.Add(line);
            var png=Ui.Btn("保存与"+who+"的海报  ·  PNG",()=>SaveVisitImage(dialog,plan,day,poster),"Primary");
            png.Name="SaveVisitPoster";body.Children.Add(png);
            return dialog;
        }

        private void ShowVisitArt(VisitPlan plan)
        {
            VisitExportWindow(plan).ShowDialog();
        }
        private void SaveVisitImage(Window owner, VisitPlan plan, DateTime day, BitmapSource poster)
        {
            bool icon=poster==null;
            string ext=icon?".ico":".png";
            try
            {
                var picker=new SaveFileDialog {
                    Title=icon?"保存见面图标":"保存见面海报", DefaultExt=ext, AddExtension=true, OverwritePrompt=false,
                    Filter=icon?"Windows 图标 (*.ico)|*.ico":"PNG 图片 (*.png)|*.png",
                    FileName="和"+VisitPlan.Names[plan.Person]+"还能见几面-"+day.ToString("yyyyMMdd",CultureInfo.InvariantCulture)+ext
                };
                if(picker.ShowDialog(owner)!=true)return;
                if(!String.Equals(Path.GetExtension(picker.FileName),ext,StringComparison.OrdinalIgnoreCase))
                { Notice.Info(owner,"请检查文件名","请使用 "+ext+" 扩展名。");return; }
                if(!Notice.AllowReplace(owner,picker.FileName))return;
                CoverStore.SafeWrite(picker.FileName, stream=>{
                    if(icon)VisitArt.WriteIcon(stream,plan,day);
                    else VisitArt.WritePng(stream,poster);
                });
                Notice.Saved(owner,"已保存"+(icon?"图标":"海报"),"分享前请确认图片中的个人信息。",picker.FileName);
            }
            catch(Exception ex)
            { Notice.Warn(owner,"未能保存图片","请检查文件夹的写入权限和可用空间。",ex.Message); }
        }
    }
}
