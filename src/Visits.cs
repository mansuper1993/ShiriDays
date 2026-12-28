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
        private double visitListOffset;
        private int addedPerson = -1;
        private Border visitLink, visitActions;
        private StackPanel standardActions;

        // Book IDs are GUIDs. A separate prefix keeps visit widgets out of the date book.
        internal static int VisitIndex(string id)
        {
            int index;
            return id != null && id.StartsWith("visit:", StringComparison.Ordinal) &&
                Int32.TryParse(id.Substring(6), NumberStyles.None, CultureInfo.InvariantCulture, out index) &&
                id == "visit:" + index ? index : -1;
        }

        internal void ToggleVisits()
        {
            if (!showVisits || selectedPerson >= 0) { ShowVisits(); return; }
            showVisits = false;
            Refresh();
        }

        internal void ShowVisits(int person = -1)
        {
            if (!showVisits) visitListOffset = 0;
            showVisits = true;
            selectedPerson = person;
            inMonth = showProgress = false;
            Refresh();
        }

        private void SaveVisit(VisitPlan previous, VisitPlan plan)
        {
            int person;
            try
            {
                var plans = VisitStore.Load(dataFile);
                if (previous == null)
                {
                    person = plan.Person = VisitStore.NewPerson(plans, plan.Name);
                    if (person == plans.Length) Array.Resize(ref plans, person + 1);
                }
                else
                {
                    person = previous.Person;
                    if (person >= plans.Length || plans[person] == null || plans[person].Name != previous.Name)
                        throw new InvalidDataException("这份计划已变更，请重新打开后再试。");
                }
                plans[person] = plan;
                VisitStore.Save(dataFile, plans);
                selectedPerson = previous == null || plan == null ? -1 : person;
                if (previous == null) addedPerson = person;
            }
            catch (Exception ex)
            {
                Notice.Warn(this, "见面计划未保存", "请检查文件和写入权限，原有计划仍然保留。", ex.Message);
                return;
            }
            if (plan == null && choices.MainVisit == "visit:" + person)
            {
                choices.MainVisit = "";
                SaveChoices();
            }
            Refresh();
        }

        private void EditVisit(VisitPlan[] plans, VisitPlan plan)
        {
            var editor = new VisitEditor(plans, plan, DateTime.Today) { Owner = this };
            if (testing) editor.Opacity=0;
            if (editor.ShowDialog() == true) SaveVisit(plan, editor.Result);
        }

        private void ClearVisit(VisitPlan plan)
        {
            var notice = Notice.Create(this, NoticeKind.Delete, "移除「" + plan.Name + "」？",
                "将一并清除这份见面计划。其他人的计划和已经约好的日子都会保留。",
                "移除人物", "取消");
            if (testing) notice.Opacity = 0;
            if (notice.Present()) SaveVisit(plan, null);
        }

        // Plan a real date using the normal day editor. Never silently add a reminder.
        internal static DayItem VisitDraft(VisitPlan plan, DateTime now)
        {
            int days = ((int)DayOfWeek.Saturday - (int)now.DayOfWeek + 7) % 7;
            var draft = DayItem.NewDay(now.AddDays(days == 0 ? 7 : days), "生活");
            draft.Title = "和" + plan.Name + "见面";
            draft.Alert = 1;
            draft.Cover = "dusk";
            return draft;
        }
        private void ArrangeVisit(VisitPlan plan)
        {
            var draft = VisitDraft(plan, DateTime.Today);
            var editor = new Editor(draft, true) { Owner = this, Icon = Icon };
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

        private static Grid VisitColumns()
        {
            var row = Ui.GridOf("*,*,66,138,30", "*");
            row.ColumnDefinitions[1].Width = new GridLength(1.6, GridUnitType.Star);
            return row;
        }

        private Button VisitSummary(VisitPlan plan, int left)
        {
            int person = plan.Person;
            var row = VisitColumns();
            var title = new StackPanel { VerticalAlignment=VerticalAlignment.Center, Margin=Ui.M(0,0,16) };
            title.Children.Add(Ui.T(plan.Name,16,"Ink",true));
            var cadence = Ui.T(plan.Cadence,12,"Hint");
            cadence.Margin=Ui.M(0,3);
            title.Children.Add(cadence);
            Ui.Put(row,title);

            int passed = plan.ElapsedDays(today), total = plan.TotalDays;
            var meter = Ui.Meter(passed,total,7,Ui.Dark?"#324742":"#DAEAE5");
            meter.Name = "VisitMeter"+person;
            Ui.Put(row,meter,1);
            var percent = Ui.T(Ui.Percent(passed,total),14,"Brand",true);
            percent.Name = "VisitSummaryPercent"+person;
            percent.HorizontalAlignment=HorizontalAlignment.Right;
            Ui.Put(row,percent,2);

            var count = Ui.T(left==0?"已到期":VisitArt.Number(left),left==0?14:23,left==0?"Hint":"Ink",true);
            count.Name = "VisitSummaryCount"+person;
            var amount = Ui.Row(count);
            if (left>0)
            {
                count.FontFamily=new FontFamily("Segoe UI Semibold");
                var unit = Ui.T("面",13,"Subtext");
                unit.Margin=Ui.M(6,5);
                amount.Children.Add(unit);
            }
            amount.HorizontalAlignment=HorizontalAlignment.Right;
            Ui.Put(row,amount,3);
            var arrow=Ui.Icon("right",15,"Hint");
            arrow.HorizontalAlignment=HorizontalAlignment.Right;
            Ui.Put(row,arrow,4);

            var open=Ui.Btn(row,()=>ShowVisits(person),"Plain","查看「"+plan.Name+"」的见面计划");
            open.Name="VisitPerson"+person;
            open.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            open.Height=61;
            open.Padding=Ui.M(16,0,12);
            AutomationProperties.SetName(open,plan.Name+"，"+plan.Cadence+"，规划时间已过 "+percent.Text+"，"+
                (left==0?count.Text:"约剩 "+count.Text+" 面")+"，查看详情");
            return open;
        }

        private FrameworkElement VisitOverview(VisitPlan[] plans)
        {
            var rows = new StackPanel();
            int people=0, yearVisits=0;
            DateTime nextYear=today.AddYears(1);
            foreach (var plan in plans)
            {
                if (plan==null) continue;
                int left=plan.Remaining(today);
                yearVisits+=left-plan.Remaining(nextYear);
                if (people>0) rows.Children.Add(new Border { Background=Ui.B("Hair"), Height=1, Margin=Ui.M(16,0,16) });
                var row=VisitSummary(plan,left);
                if (plan.Person==addedPerson) row.Loaded+=delegate { row.BringIntoView(); };
                rows.Children.Add(row);
                people++;
            }
            addedPerson=-1;
            var page=Ui.GridOf("*","a,*");
            var banner=VisitArt.Overview(people,yearVisits);
            banner.Margin=Ui.M(0,0,0,14);
            Ui.Put(page,banner);

            var list=Ui.GridOf("*","40,*");
            var heading=VisitColumns();
            heading.Margin=Ui.M(16,0,12);
            var names=Ui.T("见面的人",13,"Subtext");
            Ui.Put(heading,names);
            Ui.Put(heading,Ui.T("规划时间已过",13,"Subtext"),1);
            var remaining=Ui.T("预计剩余",13,"Subtext");
            remaining.HorizontalAlignment=HorizontalAlignment.Right;
            Ui.Put(heading,remaining,3);
            Ui.Put(list,heading);
            var scroll=Ui.Scroller(rows);
            scroll.Name="VisitScroll";
            scroll.ScrollChanged+=delegate {
                visitListOffset=scroll.VerticalOffset;
                heading.Margin=Ui.M(16,0,12+Math.Max(0,scroll.ActualWidth-scroll.ViewportWidth));
            };
            if (visitListOffset>0) scroll.ScrollToVerticalOffset(visitListOffset);
            Ui.Put(list,scroll,0,1);
            var panel=Ui.Block("Panel",15,list);
            panel.BorderBrush=Ui.B("Hair");
            panel.BorderThickness=new Thickness(1);
            panel.Padding=Ui.M(4,0,4,5);
            panel.VerticalAlignment=VerticalAlignment.Top;
            Ui.Put(page,panel,0,1);
            // Give the rows priority when the illustration would force scrolling.
            page.SizeChanged+=delegate {
                double tableHeight=panel.ActualHeight-scroll.ActualHeight+rows.DesiredSize.Height;
                bool compact=page.ActualHeight<tableHeight+banner.Height+banner.Margin.Bottom;
                banner.Visibility=compact?Visibility.Collapsed:Visibility.Visible;
                names.Text=compact?"见面的人 · "+people:"见面的人";
            };
            return page;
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

            if (selectedPerson >= plans.Length || (selectedPerson >= 0 && plans[selectedPerson] == null))
                selectedPerson = -1;
            var add = VisitButton("AddVisit", "plus", "添加人物", () => EditVisit(plans, null), selectedPerson<0);
            if (selectedPerson < 0 && Array.Exists(plans,p=>p!=null))
            {
                visitActions.Child=Ui.Row(add);
                return VisitOverview(plans);
            }
            bool demo = selectedPerson < 0;
            var plan = demo ? new VisitPlan { Person=0, Age=60, Until=85, Period=0, Times=2, Start=today } : plans[selectedPerson];
            string who = plan.Name;
            var actions = Ui.Row();
            var content = new StackPanel();
            if (demo) actions.Children.Add(add);
            else
            {
                var focus = WidgetButton("FocusVisit", () => SelectWidgetCard("visit:" + plan.Person));
                focus.Margin = Ui.M(0,0,8); actions.Children.Add(focus);
                var share = VisitButton("ExportVisits", "image", "存图", () => ShowVisitArt(plan), false);
                share.ToolTip = "导出相逢有期海报或图标";
                share.Margin = Ui.M(0, 0, 10); actions.Children.Add(share);
                var primary = VisitButton("ArrangeVisit", "calendar", "约下一面", () => ArrangeVisit(plan), true);
                primary.ToolTip = "新建和" + who + "见面的日子，选择日期和提醒";
                actions.Children.Add(primary);
                var navigation=Ui.GridOf("a,*,a","42");
                navigation.Margin=Ui.M(0,0,0,13);
                var back=VisitButton("BackToVisits","left","全部计划",()=>ShowVisits(),false);
                back.ToolTip="返回全部计划  Esc";
                Ui.Put(navigation,back);
                Ui.Put(navigation,add,2);
                content.Children.Add(navigation);
            }
            visitActions.Child = actions;
            content.Children.Add(VisitArt.Banner(plan,today,demo));
            var chart = VisitArt.Chart(plan,today);
            chart.Margin = Ui.M(0,13);
            content.Children.Add(chart);

            var under = Ui.GridOf("*,a", "a");
            under.Margin = Ui.M(2,9,0);
            string caption = demo ? "以上为示例。添加一位想见的人，写下你们的相聚计划。" :
                "按自设年龄和频率估算，截止 " + plan.End.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture) + "。";
            var note = Ui.T(caption,12,"Hint");
            note.TextWrapping = TextWrapping.Wrap;
            note.ToolTip = "规划日期按设置时的年龄推算，未满一次向上取整。这里不预测寿命。";
            Ui.Put(under,note);
            if (!demo)
            {
                var remove = Ui.IconBtn("bin", () => ClearVisit(plan), "移除「" + who + "」和见面计划", 32);
                remove.Name="ClearVisit";
                var edit = Ui.Btn(Ui.Row(Ui.Icon("pen",15,"Brand"),Ui.T("  调整计划",13,"Brand",true)), () => EditVisit(plans,plan));
                edit.Name="EditVisit";edit.Height=34;edit.Padding=Ui.M(10,0,10);
                Ui.Put(under,Ui.Row(edit,remove),1);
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
            var body=new StackPanel();
            var dialog=Dialog("保存相逢有期",514,body);
            var poster=VisitArt.Poster(plan,day);
            var preview=new Image {Source=poster,Stretch=Stretch.Uniform,MaxHeight=365};
            RenderOptions.SetBitmapScalingMode(preview,BitmapScalingMode.HighQuality);
            body.Children.Add(preview);
            var row=Ui.GridOf("66,*,a","60");row.Margin=Ui.M(0,15);
            Ui.Put(row,new Image {Source=VisitArt.Icon(plan,day,128),Height=56,Width=56,HorizontalAlignment=HorizontalAlignment.Left});
            var desc=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
            desc.Children.Add(Ui.T("相逢有期图标",14,"Ink",true));
            var detail=Ui.T("可用作 Windows 快捷方式图标",12,"Hint");detail.Margin=Ui.M(0,4);
            desc.Children.Add(detail);Ui.Put(row,desc,1);
            var ico=Ui.Btn("存图标 .ico",()=>SaveVisitImage(dialog,plan,day,null),"Secondary");
            ico.Name="SaveVisitIcon";Ui.Put(row,ico,2);body.Children.Add(row);
            var line=Words("图片含人物称呼和估算次数，海报还会显示年龄与频率。导出后数字固定，应用内会按日期更新。",12);
            line.Margin=Ui.M(0,12,0,16);body.Children.Add(line);
            var png=Ui.Btn("保存海报  ·  PNG",()=>SaveVisitImage(dialog,plan,day,poster),"Primary");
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
                string safeName=plan.Name;
                foreach (char c in Path.GetInvalidFileNameChars()) safeName=safeName.Replace(c,'_');
                var picker=new SaveFileDialog {
                    Title=icon?"保存见面图标":"保存见面海报", DefaultExt=ext, AddExtension=true, OverwritePrompt=false,
                    Filter=icon?"Windows 图标 (*.ico)|*.ico":"PNG 图片 (*.png)|*.png",
                    FileName="相逢有期-"+safeName+"-"+day.ToString("yyyyMMdd",CultureInfo.InvariantCulture)+ext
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
