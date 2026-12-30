using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Net;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;
using static StenBrowser.UI;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
using Vis=System.Windows.Visibility;

namespace StenBrowser {
 partial class Browser {
    sealed class Transfer {
        public Tab Owner;
        public CoreWebView2DownloadOperation Operation;
        public string Name="",Url="",State="Загрузка…",Err="";
        public long Received,Total;
        public DateTime Started=DateTime.UtcNow;
        public bool Interrupted,Paused;
        // Live UI refs for flicker-free in-place updates
        public TextBlock UiStatus;
        public Border UiFill;
        public Border UiTrack;
    }
    readonly List<Transfer> transfers=new List<Transfer>();
    StackPanel list;
    TextBox filter;
    string settingsTab="general";
    string settingsQuery="";

    string PanelLabel(string kind) => Loc.T(kind);

    void Favorite() {
        if(current==null || current.IsSettings || Addresses.Web(current.Url)==null)return;
        var found=prefs.Marks.FirstOrDefault(l=>l.Url==current.Url);
        if(found!=null)prefs.Marks.Remove(found);
        else prefs.Marks.Insert(0,new Link(current.Title,current.Url));
        BuildBookmarksBar();
        if(screen=="marks")RefreshList();
        Dirty();Sync();
    }

    void PanelFor(string kind,bool force=false) {
        if(kind=="settings") { OpenSettingsTab(); return; }
        if(!force && screen==kind)kind="";
        bool opening=screen=="" && kind!="";
        bool wasDevTools=screen=="devtools";
        screen=kind;
        if(wasDevTools && kind!="devtools") {
            devToolsWatch.Stop();
            devToolsHost?.ClearActive();
        }
        if(devToolsHost?.Parent is Panel oldHostParent) oldHostParent.Children.Remove(devToolsHost);
        filter=null;list=null;sidebar.Child=null;
        sidebar.Visibility=kind==""?Vis.Collapsed:Vis.Visible;
        ResizeSidebar();
        bookmark.Background=kind=="marks"?Gold:Clear;bookmark.Content=Ico("mark",20,kind=="marks"?AccentInk:Ink);
        history.Background=kind=="history"?Gold:Clear;history.Content=Ico("history",20,kind=="history"?AccentInk:Ink);
        downloads.Background=kind=="downloads"?Gold:Clear;downloads.Content=Ico("download",20,kind=="downloads"?AccentInk:Ink);
        if(pluginsBtn!=null) { pluginsBtn.Background=kind=="plugins"?Gold:Clear; pluginsBtn.Content=Ico("puzzle",19,kind=="plugins"?AccentInk:Ink); }
        if(right!=null)ShowPages();
        if(kind=="")return;

        if(kind=="devtools") { BuildDevToolsPanel(); return; }
        if(opening) UI.SlideInX(sidebar,36,200);

        var root=new DockPanel {Margin=new Thickness(16,14,14,12)};sidebar.Child=root;
        var header=Columns(-1,0,0);DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        header.Margin=new Thickness(3,0,0,12);Place(header,Txt(PanelLabel(kind),22,Ink,700));
        Place(header,Tool("close",Loc.T("close")+"  ·  Esc",()=>PanelFor("")),2);

        if(kind=="marks" || kind=="history" || kind=="tabs") {
            var search=InputBox(Loc.T("search"),out filter);DockPanel.SetDock(search,Dock.Top);root.Children.Add(search);
            search.Margin=new Thickness(0,0,0,10);filter.TextChanged+=(s,e)=>RefreshList();
            filter.KeyDown+=(s,e)=>{
                if(e.Key==Key.Enter && list?.Children.Count>0 && list.Children[0] is Grid item && item.Children[0] is Button result)
                    result.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            };
        }

        if(kind=="tabs") {
            var actions=new WrapPanel{Margin=new Thickness(0,0,0,8)};
            DockPanel.SetDock(actions,Dock.Top);
            var nb=Pill(Loc.T("new_tab_short"),()=>NewTab(),true);nb.Margin=new Thickness(0,0,6,6);actions.Children.Add(nb);
            var nw=Pill(Loc.T("window_word"),()=>NewWindow());nw.Margin=new Thickness(0,0,6,6);actions.Children.Add(nw);
            var of=Pill(Loc.T("file_word"),PickAndOpenFiles);of.Margin=new Thickness(0,0,6,6);actions.Children.Add(of);
            if(tabs.Any(x=>x.Pending!=null)) {
                var la=Pill(Loc.T("launch_all"),LaunchAllDeferred);la.Margin=new Thickness(0,0,6,6);actions.Children.Add(la);
            }
            root.Children.Add(actions);
        }

        if(kind=="marks") {
            var foot=new WrapPanel{Margin=new Thickness(0,8,0,0)};
            DockPanel.SetDock(foot,Dock.Bottom);
            var barBtn=Pill(prefs.ShowBookmarksBar?Loc.T("hide_panel"):Loc.T("show_panel"),()=>{prefs.ShowBookmarksBar=!prefs.ShowBookmarksBar;BuildBookmarksBar();Dirty();PanelFor("marks",true);});
            barBtn.Margin=new Thickness(0,0,6,4);foot.Children.Add(barBtn);
            var exp=Pill(Loc.T("export"),ExportBookmarks);exp.Margin=new Thickness(0,0,6,4);foot.Children.Add(exp);
            var imp=Pill(Loc.T("import"),ImportBookmarks);imp.Margin=new Thickness(0,0,0,4);foot.Children.Add(imp);
            root.Children.Add(foot);
        }

        if(kind=="history" || kind=="downloads") {
            var foot=new StackPanel{Margin=new Thickness(0,8,0,0)};
            DockPanel.SetDock(foot,Dock.Bottom);
            if(kind=="downloads") {
                var openF=Pill(Loc.T("open_computer_file"),PickAndOpenFiles,true);
                openF.Margin=new Thickness(0,0,0,6);foot.Children.Add(openF);
            }
            var clear=Pill(kind=="history"?Loc.T("clear_history"):Loc.T("clear_done"),()=>{
                if(kind=="history") {
                    if(MessageBox.Show(this,Loc.T("clear_history_confirm"),Loc.T("history"),MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
                    prefs.History.Clear();closed.Clear();closedList.Clear();Dirty();
                } else transfers.RemoveAll(x=>x.Operation==null);
                RefreshList();
            });
            foot.Children.Add(clear);
            root.Children.Add(foot);
        }

        list=new StackPanel{Margin=new Thickness(0,0,3,0)};
        root.Children.Add(new ScrollViewer {Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        if(kind=="about") About();
        else if(kind=="plugins") BuildPluginsPanel();
        else if(kind=="translator") BuildTranslatorPanel();
        else RefreshList();
        if(filter!=null)filter.Focus();
    }

    void Heading(string label,StackPanel target=null) {
        var title=Txt(label,14,Ink,700);title.Margin=new Thickness(4,16,0,8);(target??list).Children.Add(title);
    }
    void Hint(string text,StackPanel target=null) {
        var hint=Txt(text,12.5,Gray);hint.TextWrapping=TextWrapping.Wrap;hint.Margin=new Thickness(4,4,4,8);(target??list).Children.Add(hint);
    }
    Border Card(StackPanel target=null) {
        var inner=new StackPanel();
        var card=Box(inner,CardBg,16,16);
        card.BorderBrush=Quiet;card.BorderThickness=new Thickness(1);
        card.Margin=new Thickness(0,2,0,12);
        (target??list).Children.Add(card);
        return card;
    }

    void Item(string title,string note,string glyph,Action open,Action remove=null,bool selected=false,Link dragLink=null) {
        var grid=Columns(-1,0);grid.Margin=new Thickness(0,1,0,1);
        var inside=Columns(32,-1);
        Place(inside,Ico(glyph,17,Gray));
        var info=Place(inside,new StackPanel{Margin=new Thickness(3,0,4,0)},1);
        info.Children.Add(Txt(title,13.5,Ink,600));info.Children.Add(Txt(note,12,Gray));
        var button=Place(grid,Btn(inside,title+"\n"+note,open,double.NaN,54,11,selected?Light:Clear));
        button.HorizontalContentAlignment=H.Stretch;
        if(dragLink!=null) {
            Point dStart=default(Point);bool dArmed=false;
            button.PreviewMouseLeftButtonDown+=(s,e)=>{dStart=e.GetPosition(button);dArmed=true;};
            button.PreviewMouseMove+=(s,e)=>{
                if(!dArmed || e.LeftButton!=MouseButtonState.Pressed)return;
                var cur=e.GetPosition(button);
                if(Math.Abs(cur.X-dStart.X)>8 || Math.Abs(cur.Y-dStart.Y)>8) {
                    dArmed=false;
                    var data=new DataObject();
                    data.SetData("StenBrowser.Link",dragLink);
                    data.SetData(DataFormats.UnicodeText,dragLink.Url);
                    data.SetData(DataFormats.Text,dragLink.Url);
                    DragDrop.DoDragDrop(button,data,DragDropEffects.Copy|DragDropEffects.Link);
                }
            };
            button.PreviewMouseLeftButtonUp+=(s,e)=>dArmed=false;
        }
        if(remove!=null)Place(grid,Btn(Ico("close",15,Gray),Loc.T("remove"),remove,26,26),1);
        list.Children.Add(grid);
    }

    void TabItemRow(Tab t) {
        var grid=Columns(-1,0);grid.Margin=new Thickness(0,1,0,1);
        var inside=Columns(30,-1);
        Place(inside,Ico(t.Private?"private":t.IsSettings?"tune":t.AllowLocal?"file":t.Pinned?"pin":t.Sleeping?"moon":t.Pending!=null?"play":"globe",16,t.Pending!=null?Gold:Gray));
        var info=Place(inside,new StackPanel{Margin=new Thickness(3,0,4,0)},1);
        string titleShow=t.IsHome?(t.Private?Loc.T("private_tab"):Loc.T("new_tab")):t.IsSettings?Loc.T("settings"):t.Title;
        info.Children.Add(Txt(titleShow,13.5,Ink,600));
        string sub=t.Private?Loc.T("private_tab"):t.IsSettings?Loc.T("settings"):t.IsHome?"StenBrowser":(t.Sleeping?Loc.T("tab_sleeping"):t.Pending!=null?Loc.T("tab_deferred"):DisplayUrl(t));
        info.Children.Add(Txt(sub,11.5,Gray));
        var button=Place(grid,Btn(inside,titleShow+"\n"+sub,()=>Select(t),double.NaN,54,11,current==t?Light:Clear));
        button.HorizontalContentAlignment=H.Stretch;

        var controls=Place(grid,Row(),1);
        controls.Children.Add(Btn(Ico("up",13,Gray),Loc.T("move_up"),()=>MoveTabBy(t,-1),22,26,6));
        controls.Children.Add(Btn(Ico("down",13,Gray),Loc.T("move_down"),()=>MoveTabBy(t,1),22,26,6));
        if(tabs.Count>1) controls.Children.Add(Btn(Ico("window",13,Gray),Loc.T("detach_window"),()=>DetachTab(t),22,26,6));
        controls.Children.Add(Btn(Ico("close",14,Gray),Loc.T("close"),()=>CloseTab(t),24,26,6));
        list.Children.Add(grid);
    }

    void RefreshList() {
        if(list==null||screen==""||screen=="settings"||screen=="about"||screen=="pin")return;
        list.Children.Clear();
        string q=filter?.Text.Trim()??"";
        bool Matches(string text)=>text!=null && text.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;
        if(screen=="tabs") {
            foreach(var t in tabs) {
                if(t.SpaceId!=prefs.CurrentSpaceId) continue;
                if(Matches(t.Title+" "+t.Url)) {
                    if(q!="") Item(t.Title,t.Private?Loc.T("private_tab"):t.IsSettings?Loc.T("settings"):t.IsHome?"StenBrowser":DisplayUrl(t),t.Private?"private":t.IsSettings?"tune":t.AllowLocal?"file":"globe",()=>Select(t),()=>CloseTab(t),current==t);
                    else TabItemRow(t);
                }
            }
            if(q=="" && closedList.Count>0) {
                Heading(Loc.T("recently_closed"));
                foreach(var c in closedList.Take(10).ToArray()) {
                    var rec=c;
                    var dt=new DateTime(rec.When).ToString("HH:mm");
                    Item(rec.Title,dt+"  ·  "+(Addresses.LocalPath(rec.Url)??rec.Url),rec.AllowLocal?"file":"history",()=>{
                        closedList.Remove(rec);
                        if(rec.AllowLocal && Addresses.LocalPath(rec.Url)!=null) OpenLocalFile(Addresses.LocalPath(rec.Url),true);
                        else NewTab(rec.Url);
                        RefreshList();
                    },()=>{closedList.Remove(rec);RefreshList();},false,new Link(rec.Title,rec.Url));
                }
            }
        } else if(screen=="downloads") {
            foreach(var transfer in transfers) {
                if(transfer.Owner!=null && transfer.Owner.Closed)continue;
                RenderDownloadCard(transfer);
            }
            if(prefs.DownloadHistory!=null && prefs.DownloadHistory.Count>0) {
                if(transfers.Count>0) Heading(Loc.T("dl_history"));
                foreach(var rec in prefs.DownloadHistory.Take(30).ToArray()) {
                    var r=rec;
                    string fname=!string.IsNullOrEmpty(r.Name)?r.Name:(!string.IsNullOrEmpty(r.Path)?Path.GetFileName(r.Path):r.Url);
                    string meta=(r.Size>0?Addresses.FormatSize(r.Size)+"  ·  ":"")+new DateTime(r.When).ToString("dd.MM HH:mm")+"  ·  "+(r.Completed?Loc.T("dl_done"):Loc.T("dl_interrupted"));
                    Item(fname,meta,"file",()=>{
                        if(!string.IsNullOrEmpty(r.Path) && File.Exists(r.Path) && !r.Path.Contains("\""))
                            Process.Start(new ProcessStartInfo("explorer.exe","/select,\""+r.Path+"\""){UseShellExecute=false});
                        else if(!string.IsNullOrEmpty(r.Url)) NewTab(r.Url);
                    },()=>{prefs.DownloadHistory.Remove(r);Dirty();RefreshList();});
                }
            }
        } else {
            var source=screen=="marks"?prefs.Marks:prefs.History;
            foreach(var link in source.Where(i=>Matches(i.Name+" "+i.Url)).Take(150)) {
                var l=link;
                var date=screen=="history"?new DateTime(l.When).ToString("dd.MM  HH:mm")+"   ":"";
                Item(l.Name,date+l.Url,screen=="marks"?"mark":"history",()=>{
                    string url=l.Url;PanelFor("");GoUser(current,url);
                },()=>{source.Remove(l);BuildBookmarksBar();Dirty();RefreshList();Sync();},false,l);
            }
        }
        if(list.Children.Count==0) {
            if(q!="")Hint(Loc.T("no_matches"));
            else if(screen=="history")Hint(Loc.T("history_empty"));
            else if(screen=="marks")Hint(Loc.T("marks_empty"));
            else if(screen=="downloads")Hint(Loc.T("downloads_empty"));
        }
        if(screen=="downloads" && q=="")Hint(Loc.T("dl_hint"));
    }

    string FormatDownloadStatus(Transfer tr) {
        if(tr.Operation==null) {
            if(tr.Interrupted) return Loc.T("dl_interrupted")+(string.IsNullOrEmpty(tr.Err)?"":" · "+tr.Err);
            return Loc.T("dl_done")+(tr.Total>0?"  ·  "+Addresses.FormatSize(tr.Total):(tr.Received>0?"  ·  "+Addresses.FormatSize(tr.Received):""));
        }
        if(tr.Paused) return Loc.T("dl_paused")+(tr.Total>0?"  ·  "+Addresses.FormatSize(tr.Received)+" / "+Addresses.FormatSize(tr.Total):"");
        double elapsed=Math.Max(0.5,(DateTime.UtcNow-tr.Started).TotalSeconds);
        double speed=tr.Received/elapsed;
        string pct=tr.Total>0?Math.Min(100,(int)Math.Round(tr.Received*100.0/tr.Total))+"%  ·  ":"";
        string size=tr.Total>0?Addresses.FormatSize(tr.Received)+" / "+Addresses.FormatSize(tr.Total):Addresses.FormatSize(tr.Received);
        string spd=speed>1024?Addresses.FormatSize((long)speed)+"/с":"";
        return pct+size+(spd.Length>0?"  ·  "+spd:"");
    }

    void UpdateDownloadCardLive(Transfer tr) {
        if(tr.UiStatus!=null) tr.UiStatus.Text=FormatDownloadStatus(tr);
        if(tr.UiFill!=null && tr.UiTrack!=null) {
            double trackW=tr.UiTrack.ActualWidth>0?tr.UiTrack.ActualWidth:250;
            if(tr.Operation==null) tr.UiFill.Width=tr.Interrupted?0:trackW;
            else if(tr.Total>0) tr.UiFill.Width=Math.Max(6,Math.Min(trackW,trackW*tr.Received/tr.Total));
            else tr.UiFill.Width=trackW*0.35;
        }
    }

    void RenderDownloadCard(Transfer tr) {
        var card=(StackPanel)Card().Child;
        card.Margin=new Thickness(-2);
        string fileName=string.IsNullOrEmpty(tr.Name)?Loc.T("dl_file"):Path.GetFileName(tr.Name);
        var topRow=Columns(28,-1,0);
        Place(topRow,Ico(tr.Interrupted?"info":tr.Operation==null?"check":"download",17,tr.Interrupted?Danger:tr.Operation==null?Gold:Ink),0);
        var titleTxt=Txt(fileName,13.5,Ink,600);titleTxt.TextTrimming=TextTrimming.CharacterEllipsis;
        Place(topRow,titleTxt,1);
        Place(topRow,Btn(Ico("close",13,Gray),Loc.T("remove"),()=>{
            if(tr.Operation!=null) {
                if(MessageBox.Show(this,Loc.T("dl_cancel_confirm"),"StenBrowser",MessageBoxButton.YesNo)==MessageBoxResult.Yes) { try { tr.Operation.Cancel(); } catch {} }
            } else { transfers.Remove(tr); RefreshList(); }
        },24,24),2);
        card.Children.Add(topRow);

        var st=tr.UiStatus=Txt(FormatDownloadStatus(tr),11.5,Gray);
        st.Margin=new Thickness(28,3,0,6);card.Children.Add(st);

        if(tr.Operation!=null) {
            var fill=tr.UiFill=new Border{Height=4,CornerRadius=new CornerRadius(2),Background=Gold,HorizontalAlignment=H.Left,Width=30};
            var track=tr.UiTrack=new Border{Height=4,CornerRadius=new CornerRadius(2),Background=Quiet,Child=fill,Margin=new Thickness(28,0,0,8),ClipToBounds=true};
            track.SizeChanged+=(s,e)=>UpdateDownloadCardLive(tr);
            card.Children.Add(track);
        }

        var acts=new WrapPanel{Margin=new Thickness(26,2,0,0)};
        if(tr.Operation!=null) {
            if(tr.Paused) {
                var res=Pill(Loc.T("dl_resume"),()=>{ try { tr.Operation.Resume(); tr.Paused=false; RefreshList(); } catch {} },true);
                res.Height=26;res.Padding=new Thickness(10,0,10,0);res.Margin=new Thickness(0,0,6,2);acts.Children.Add(res);
            } else {
                var pBtn=Pill(Loc.T("dl_pause"),()=>{ try { tr.Operation.Pause(); tr.Paused=true; RefreshList(); } catch {} });
                pBtn.Height=26;pBtn.Padding=new Thickness(10,0,10,0);pBtn.Margin=new Thickness(0,0,6,2);acts.Children.Add(pBtn);
            }
            var cBtn=Pill(Loc.T("cancel"),()=>{ try { tr.Operation.Cancel(); } catch {} });
            cBtn.Height=26;cBtn.Padding=new Thickness(10,0,10,0);acts.Children.Add(cBtn);
        } else if(!tr.Interrupted && !string.IsNullOrEmpty(tr.Name) && File.Exists(tr.Name)) {
            var openBtn=Pill(Loc.T("open"),()=>{ try { Process.Start(new ProcessStartInfo(tr.Name){UseShellExecute=true}); } catch {} },true);
            openBtn.Height=26;openBtn.Padding=new Thickness(10,0,10,0);openBtn.Margin=new Thickness(0,0,6,2);acts.Children.Add(openBtn);
            var folderBtn=Pill(Loc.T("dl_folder"),()=>{
                if(!tr.Name.Contains("\"")) Process.Start(new ProcessStartInfo("explorer.exe","/select,\""+tr.Name+"\""){UseShellExecute=false});
            });
            folderBtn.Height=26;folderBtn.Padding=new Thickness(10,0,10,0);folderBtn.Margin=new Thickness(0,0,6,2);acts.Children.Add(folderBtn);
            if(Addresses.IsBrowserFile(tr.Name)) {
                var tabBtn=Pill(Loc.T("dl_open_tab"),()=>OpenLocalFile(tr.Name,true));
                tabBtn.Height=26;tabBtn.Padding=new Thickness(10,0,10,0);acts.Children.Add(tabBtn);
            }
        }
        card.Children.Add(acts);
        UpdateDownloadCardLive(tr);
    }

    void Track(CoreWebView2DownloadOperation op,Tab t) {
        var transfer=new Transfer {
            Operation=op,
            Owner=t.Private?t:null,
            Name=op.ResultFilePath??"",
            Url=op.Uri??"",
            State="Загрузка…",
            Started=DateTime.UtcNow,
            Received=(long)op.BytesReceived,
            Total=op.TotalBytesToReceive.HasValue?(long)op.TotalBytesToReceive.Value:0
        };
        transfers.Insert(0,transfer);
        UpdateDownloadBadge();
        void RefreshProgress() {
            BeginInvoke(()=>{
                if(closing)return;
                transfer.Name=op.ResultFilePath??transfer.Name;
                transfer.Received=(long)op.BytesReceived;
                transfer.Total=op.TotalBytesToReceive.HasValue?(long)op.TotalBytesToReceive.Value:0;
                if(screen=="downloads") {
                    if(transfer.UiStatus!=null) UpdateDownloadCardLive(transfer);
                    else RefreshList();
                }
            });
        }
        void Changed() {
            BeginInvoke(()=>{
                if(closing)return;
                transfer.Name=op.ResultFilePath??transfer.Name;
                transfer.Received=(long)op.BytesReceived;
                transfer.Total=op.TotalBytesToReceive.HasValue?(long)op.TotalBytesToReceive.Value:0;
                if(op.State==CoreWebView2DownloadState.Completed) {
                    transfer.State=Loc.T("dl_done");
                    transfer.Interrupted=false;
                    transfer.Operation=null;
                    if(!t.Private) {
                        prefs.DownloadHistory.Insert(0,new DownloadRecord{Name=Path.GetFileName(transfer.Name),Path=transfer.Name,Url=transfer.Url,Size=Math.Max(transfer.Total,transfer.Received),When=DateTime.Now.Ticks,Completed=true});
                        if(prefs.DownloadHistory.Count>120) prefs.DownloadHistory.RemoveRange(120,prefs.DownloadHistory.Count-120);
                        Dirty();
                    }
                } else if(op.State==CoreWebView2DownloadState.Interrupted) {
                    transfer.State=Loc.T("dl_interrupted");
                    transfer.Interrupted=true;
                    try { transfer.Err=op.InterruptReason.ToString(); } catch {}
                    transfer.Operation=null;
                    if(!t.Private) {
                        prefs.DownloadHistory.Insert(0,new DownloadRecord{Name=Path.GetFileName(transfer.Name),Path=transfer.Name,Url=transfer.Url,Size=transfer.Total,When=DateTime.Now.Ticks,Completed=false});
                        if(prefs.DownloadHistory.Count>120) prefs.DownloadHistory.RemoveRange(120,prefs.DownloadHistory.Count-120);
                        Dirty();
                    }
                } else {
                    transfer.State="Загрузка…";
                }
                UpdateDownloadBadge();
                if(screen=="downloads") RefreshList();
            });
        }
        op.BytesReceivedChanged+=(s,e)=>RefreshProgress();
        op.StateChanged+=(s,e)=>Changed();
        Changed();
    }

    void EditPin(Link pin) {
        PanelFor("pin",true);
        Heading(Loc.T("pin_name"));
        var nameBox=InputBox(Loc.T("pin_name_ph"),out var name);list.Children.Add(nameBox);name.MaxLength=28;
        Heading(Loc.T("pin_url"));
        var urlBox=InputBox("https://example.com",out var url);list.Children.Add(urlBox);
        if(pin!=null){name.Text=pin.Name;url.Text=pin.Url;}
        var error=Txt("",13,Danger);error.TextWrapping=TextWrapping.Wrap;error.Margin=new Thickness(3,7,0,12);list.Children.Add(error);
        void Commit() {
            var target=Addresses.Web(url.Text);
            if(target==null){error.Text=Loc.T("pin_url_err");url.Focus();return;}
            var label=name.Text.Trim();if(label=="")label=new Uri(target).Host;
            var link=new Link(label,target,pin?.Url==target?pin.Kind:"");
            if(pin==null)prefs.Pins.Add(link);else prefs.Pins[prefs.Pins.IndexOf(pin)]=link;
            RefreshHomes();PanelFor("");
        }
        list.Children.Add(Pill(Loc.T("save"),Commit,true));
        name.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)url.Focus();};
        url.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)Commit();};name.Focus();name.SelectAll();
    }

    void Toggle(string label,bool value,Action<bool> changed,StackPanel target=null,string desc=null) {
        var row=Columns(-1,48);row.Margin=new Thickness(4,3,4,3);
        var txtStack=new StackPanel{VerticalAlignment=V.Center};
        var text=Txt(label,14,Ink,500);text.TextWrapping=TextWrapping.Wrap;txtStack.Children.Add(text);
        if(!string.IsNullOrEmpty(desc)) {
            var d=Txt(desc,12,Gray);d.TextWrapping=TextWrapping.Wrap;d.Margin=new Thickness(0,2,10,0);txtStack.Children.Add(d);
        }
        Place(row,txtStack);
        var knobTt=new TranslateTransform(value?16:0,0);
        var knob=Box(null,White,9);knob.Width=knob.Height=16;knob.HorizontalAlignment=H.Left;knob.Margin=new Thickness(3,0,0,0);knob.RenderTransform=knobTt;
        var trackBrush=new SolidColorBrush(value?GoldColor:TrackOffColor);
        var track=Place(row,new Border{Child=knob,Background=trackBrush,CornerRadius=new CornerRadius(12),Height=22,Width=38,HorizontalAlignment=H.Right,VerticalAlignment=V.Center},1);
        void Redraw(bool animate) {
            double toX=value?16:0;
            var toCol=value?GoldColor:TrackOffColor;
            if(animate && UI.AnimationsEnabled) {
                knobTt.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(toX,TimeSpan.FromMilliseconds(180)){EasingFunction=UI.EaseOut});
                trackBrush.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(toCol,TimeSpan.FromMilliseconds(180)){EasingFunction=UI.EaseOut});
            } else {
                knobTt.BeginAnimation(TranslateTransform.XProperty,null);knobTt.X=toX;
                trackBrush.BeginAnimation(SolidColorBrush.ColorProperty,null);trackBrush.Color=toCol;
            }
        }
        var b=Btn(row,label,()=>{value=!value;Redraw(true);changed(value);Dirty();},double.NaN,double.NaN,11);
        b.MinHeight=string.IsNullOrEmpty(desc)?44:58;
        b.HorizontalContentAlignment=H.Stretch;b.Padding=new Thickness(6,2,6,2);
        (target??list).Children.Add(b);
    }

    // === Full-Page Settings Tab (Chrome / Firefox style: sten://settings) ===
    void BuildSettingsPage(Tab t) {
        ResetWeb(t);
        t.IsHome=false;t.IsSettings=true;t.Url="sten://settings";t.Title=Loc.T("settings");
        var root=new Grid{Background=Paper};
        var shell=Columns(248,-1);
        root.Children.Add(shell);

        // Left navigation rail
        var railBorder=Box(null,CardBg);
        railBorder.BorderBrush=Quiet;railBorder.BorderThickness=new Thickness(0,0,1,0);
        Place(shell,railBorder,0);
        var rail=new DockPanel{Margin=new Thickness(18,24,14,18)};
        railBorder.Child=rail;

        var brandRow=Row();brandRow.Margin=new Thickness(4,0,0,18);
        brandRow.Children.Add(Brand(30));
        var bt=Txt(Loc.T("settings"),20,Ink,700);bt.Margin=new Thickness(11,0,0,0);brandRow.Children.Add(bt);
        DockPanel.SetDock(brandRow,Dock.Top);rail.Children.Add(brandRow);

        var cats=new (string id,string label,string icon)[] {
            ("general",Loc.T("general"),"search"),
            ("appearance",Loc.T("appearance"),"sun"),
            ("custom",Loc.T("customization"),"palette"),
            ("tabs",Loc.T("tabs_and_windows"),"tabs"),
            ("order",Loc.T("order_title"),"zap"),
            ("tor",Loc.T("tor_title"),"onion"),
            ("optimization",Loc.T("optimization"),"zap"),
            ("privacy",Loc.T("privacy"),"shield"),
            ("files",Loc.T("files"),"folder"),
            ("about",Loc.T("about"),"info")
        };

        var navStack=new StackPanel();
        rail.Children.Add(new ScrollViewer{Content=navStack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});

        // Right content area
        var rightDock=new DockPanel();
        Place(shell,rightDock,1);

        var topSearchWrap=new Border{Background=Paper,BorderBrush=NavBorder,BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(32,16,32,16)};
        var searchBox=InputBox(Loc.T("search_settings"),out var sInput);
        searchBox.MaxWidth=760;searchBox.HorizontalAlignment=H.Left;searchBox.Width=560;
        sInput.Text=settingsQuery;
        topSearchWrap.Child=searchBox;
        DockPanel.SetDock(topSearchWrap,Dock.Top);
        rightDock.Children.Add(topSearchWrap);

        var contentHost=new StackPanel{MaxWidth=760,HorizontalAlignment=H.Left,Margin=new Thickness(32,10,32,48)};
        var scroller=new ScrollViewer{Content=contentHost,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        rightDock.Children.Add(scroller);
        scroller.ScrollChanged+=(s,e)=>{
            if(e.OriginalSource!=scroller || e.ViewportWidthChange==0)return;
            double width=Math.Min(760,Math.Max(220,e.ViewportWidth-64));
            searchBox.Width=contentHost.Width=width;
        };

        void BuildNav() {
            navStack.Children.Clear();
            foreach(var c in cats) {
                var cat=c;
                bool active=string.IsNullOrWhiteSpace(settingsQuery) && settingsTab==cat.id;
                var r=Row();
                r.Children.Add(Ico(cat.icon,17,active?AccentInk:Gray,1.85));
                var lbl=Txt(cat.label,14,active?AccentInk:Ink,active?700:500);lbl.Margin=new Thickness(11,0,0,0);r.Children.Add(lbl);
                var btn=Btn(r,cat.label,()=>{
                    settingsTab=cat.id;settingsQuery="";sInput.Text="";
                    BuildNav();
                    RenderSettingsInto(contentHost,true);
                    scroller.ScrollToTop();
                },double.NaN,42,11,active?Gold:Clear,active?GoldHot:Hot);
                btn.HorizontalContentAlignment=H.Stretch;btn.Padding=new Thickness(12,0,12,0);btn.Margin=new Thickness(0,0,0,3);
                navStack.Children.Add(btn);
            }
        }
        BuildNav();
        sInput.TextChanged+=(s,e)=>{
            settingsQuery=sInput.Text;
            BuildNav();
            RenderSettingsInto(contentHost,false);
            scroller.ScrollToTop();
        };

        RenderSettingsInto(contentHost,true);
        t.Host.Children.Add(root);
        if(t==current) UI.FadeIn(root,180,8);
        Update(t);
    }

    void RerenderActiveSettings() {
        foreach(var t in tabs) if(t.IsSettings) BuildSettingsPage(t);
    }

    void WallpaperPicker(StackPanel card,bool tor,Action refresh) {
        var choices=new System.Windows.Controls.Primitives.UniformGrid{Columns=tor?4:3};
        choices.SizeChanged+=(s,e)=>choices.Columns=tor?(e.NewSize.Width<520?2:4):3;
        card.Children.Add(choices);
        foreach(int id in tor?new[]{-1,4,5,2}:new[]{0,4,5,1,2,3}) {
            int theme=id<0?prefs.Theme:id;
            bool active=(tor?prefs.TorWallpaper:prefs.Theme)==id;
            string name=Loc.T(id<0?"wall_same":WallpaperKeys[id]);
            var tile=new StackPanel();
            bool empty=theme==3 && string.IsNullOrEmpty(prefs.CustomWallpaper);
            var sample=Box(empty?Ico("image",22,Gray):null,empty?Quiet:Wallpaper(theme,prefs.CustomWallpaper),10);
            sample.Height=62;
            if(active) {
                var check=Box(Ico("check",14,AccentInk,2.5),Gold,12);
                check.Width=check.Height=22;check.Margin=new Thickness(6);
                check.HorizontalAlignment=H.Right;check.VerticalAlignment=V.Top;
                sample.Child=check;
            }
            tile.Children.Add(sample);
            var label=TxtCentered(name,12.5,Ink);
            label.Margin=new Thickness(0,5,0,0);
            tile.Children.Add(label);
            var button=Btn(tile,name,()=>{
                if(id==3 && empty) {PickCustomWallpaper();return;}
                if(tor){prefs.TorWallpaper=id;torWindow?.RefreshHome();Dirty();}
                else {prefs.Theme=id;RefreshHomes();}
                refresh();
            },double.NaN,98,13,active?Light:Clear,Hot);
            button.Margin=new Thickness(2);button.HorizontalContentAlignment=H.Stretch;button.Padding=new Thickness(6,0,6,0);
            button.MouseEnter+=(s,e)=>AnimateY(sample,-3);
            button.MouseLeave+=(s,e)=>AnimateY(sample,0);
            choices.Children.Add(button);
        }
    }

    void RenderSettingsInto(StackPanel target,bool animate) {
        target.Children.Clear();
        string q=(settingsQuery??"").Trim();
        bool searching=q.Length>0;
        bool Match(string keys)=>!searching || keys.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;

        bool sGen=searching || settingsTab=="general";
        bool sApp=searching || settingsTab=="appearance";
        bool sCus=searching || settingsTab=="custom";
        bool sTabs=searching || settingsTab=="tabs";
        bool sOrder=searching || settingsTab=="order";
        bool sTor=searching || settingsTab=="tor";
        bool sOpt=searching || settingsTab=="optimization";
        bool sPriv=searching || settingsTab=="privacy";
        bool sFiles=searching || settingsTab=="files";
        bool sAbout=searching || settingsTab=="about";

        // 1. ОСНОВНЫЕ — ЯЗЫК ИНТЕРФЕЙСА И ПЕРЕВОДЧИК
        if(sGen && Match("язык интерфейс русский english deutsch украинский қазақша переводчик плагины language translator")) {
            Heading(Loc.T("ui_language"),target);
            var langCard=(StackPanel)Card(target).Child;
            var langWrap=new WrapPanel{Margin=new Thickness(2,2,2,8)};
            foreach(var lp in Loc.Languages) {
                string code=lp.Code,label=lp.Name;
                bool cur=string.Equals(prefs.Language,code,StringComparison.OrdinalIgnoreCase);
                var b=Pill(label,()=>ApplyLanguageLive(code),cur);
                b.Margin=new Thickness(0,0,6,6);
                langWrap.Children.Add(b);
            }
            langCard.Children.Add(langWrap);
            Toggle(Loc.T("set_show_translator"),prefs.ShowTranslator,v=>{
                prefs.ShowTranslator=v;
                if(translateBtn!=null) translateBtn.Visibility=v?Vis.Visible:Vis.Collapsed;
            },langCard,Loc.T("set_show_translator_desc"));
            var plBtn=Pill(Loc.T("plugins")+" (Ctrl+Shift+E)",()=>PanelFor("plugins"));
            plBtn.Margin=new Thickness(4,6,0,2);langCard.Children.Add(plBtn);
        }

        // 1. ОСНОВНЫЕ
        if(sGen && Match("поиск поисковик google яндекс duckduckgo bing brave свой шаблон предложения подсказки search engine suggest")) {
            Heading(Loc.T("set_search_default"),target);
            var card=(StackPanel)Card(target).Child;
            for(int i=0;i<Addresses.Engines.Length;i++) {
                int n=i;
                var option=Columns(38,-1,32);
                Place(option,SiteIcon(Addresses.EngineIcons[n],19));
                Place(option,Txt(Addresses.Engines[n],14,Ink,prefs.Engine==n?600:400),1);
                if(prefs.Engine==n)Place(option,Ico("check",17,Ink),2);
                var b=Btn(option,Addresses.Engines[n],()=>{prefs.Engine=n;RefreshHomes();Dirty();RenderSettingsInto(target,false);},double.NaN,40,10,n==prefs.Engine?Light:Clear);
                b.HorizontalContentAlignment=H.Stretch;card.Children.Add(b);
            }
            var cl=Txt(Loc.T("set_search_custom"),13,Gray,500);cl.Margin=new Thickness(6,12,6,4);card.Children.Add(cl);
            var cb=InputBox(Loc.T("set_search_custom_ph"),out var cu);cu.Text=prefs.CustomSearchUrl;cb.Margin=new Thickness(4,0,4,8);
            cu.TextChanged+=(s,e)=>{prefs.CustomSearchUrl=cu.Text.Trim();Dirty();};card.Children.Add(cb);

            Toggle(Loc.T("set_sug_local"),prefs.ShowSuggestions,v=>prefs.ShowSuggestions=v,card,Loc.T("set_sug_local_desc"));
            Toggle(Loc.T("set_sug_online"),prefs.OnlineSuggestions,v=>prefs.OnlineSuggestions=v,card,Loc.T("set_sug_online_desc"));
        }

        if(sGen && Match("запуск старт сессия восстановить вкладки домашняя страница startup home")) {
            Heading(Loc.T("set_startup"),target);
            var card=(StackPanel)Card(target).Child;
            string[] modes={Loc.T("set_startup_new"),Loc.T("set_startup_restore"),Loc.T("set_startup_url")};
            for(int i=0;i<modes.Length;i++) {
                int m=i;
                var row=Columns(30,-1);
                Place(row,Ico(prefs.StartupMode==m?"check":"globe",16,prefs.StartupMode==m?Ink:Gray));
                Place(row,Txt(modes[m],14,Ink,prefs.StartupMode==m?600:400),1);
                var b=Btn(row,modes[m],()=>{
                    prefs.StartupMode=m;prefs.Restore=(m==1);Dirty();RenderSettingsInto(target,false);
                },double.NaN,38,10,prefs.StartupMode==m?Light:Clear);
                b.HorizontalContentAlignment=H.Stretch;card.Children.Add(b);
            }
            if(prefs.StartupMode==2) {
                var sb=InputBox("https://example.com",out var su);su.Text=prefs.StartupUrl;sb.Margin=new Thickness(4,8,4,4);
                su.TextChanged+=(s,e)=>{prefs.StartupUrl=su.Text.Trim();Dirty();};
                card.Children.Add(sb);
            }
            Hint("Приватные вкладки всегда закрываются при выходе.",card);

            var hl=Txt("Домашняя страница (для кнопки «Домой»)",13.5,Ink,500);hl.Margin=new Thickness(6,10,6,5);card.Children.Add(hl);
            var hb=InputBox("Оставьте пустым для новой вкладки StenBrowser",out var hu);hu.Text=prefs.HomeUrl;hb.Margin=new Thickness(4,0,4,2);
            hu.TextChanged+=(s,e)=>{prefs.HomeUrl=hu.Text.Trim();Dirty();};
            card.Children.Add(hb);
        }

        // 2. ВНЕШНИЙ ВИД
        if(sApp && Match("тема светлая тёмная темная системная оформление dark light")) {
            Heading(Loc.T("set_theme"),target);
            var card=(StackPanel)Card(target).Child;
            var themeRow=Columns(-1,-1,-1);
            var tInfo=new[] {
                (0,"Светлая","sun","#FFFCF2",UI.Accents[prefs.AccentIndex].Hex,"#20201D"),
                (1,"Тёмная","moon","#1D1E1B","#141512","#F3F1E8"),
                (2,"Системная","tune",UI.SystemPrefersDark()?"#1D1E1B":"#FFFCF2",UI.SystemPrefersDark()?"#141512":UI.Accents[prefs.AccentIndex].Hex,UI.SystemPrefersDark()?"#F3F1E8":"#20201D")
            };
            foreach(var info in tInfo) {
                var ti=info;
                bool active=prefs.AppTheme==ti.Item1;
                var sp=new StackPanel();
                var swatch=new Grid{Height=58};
                var swBase=Box(null,ColorOf(ti.Item4),9);swBase.BorderBrush=Quiet;swBase.BorderThickness=new Thickness(1);
                swatch.Children.Add(swBase);
                var bar=new Border{Background=ColorOf(ti.Item5),CornerRadius=new CornerRadius(R(9),R(9),0,0),Height=17,VerticalAlignment=V.Top,Margin=new Thickness(1,1,1,0)};
                swatch.Children.Add(bar);
                swatch.Children.Add(Ico(ti.Item3,21,ColorOf(ti.Item6),1.9));
                sp.Children.Add(swatch);
                var nm=TxtCentered(ti.Item2,13,active?AccentInk:Ink);nm.Margin=new Thickness(0,8,0,0);sp.Children.Add(nm);
                var b=Place(themeRow,Btn(sp,ti.Item2,()=>{prefs.AppTheme=ti.Item1;ApplyTheme();},double.NaN,104,12,active?Gold:Surface,active?GoldHot:Hot),ti.Item1);
                b.Margin=new Thickness(4);b.Padding=new Thickness(6);b.HorizontalContentAlignment=H.Stretch;
            }
            card.Children.Add(themeRow);
            Hint("По умолчанию при первом входе включена системная тема Windows (сейчас: "+(UI.SystemPrefersDark()?"тёмная":"светлая")+").",card);
        }

        if(sApp && Match("фон обои долина мёд графит сумерки север анимировать небо анимация своя картинка затемнение часы дата секунды приветствие ярлыки названия логотип главная wallpaper twilight north sky animate logo date shortcuts")) {
            Heading(Loc.T("set_wallpaper"),target);
            var card=(StackPanel)Card(target).Child;
            WallpaperPicker(card,false,()=>RenderSettingsInto(target,false));

            var wRow=new WrapPanel{Margin=new Thickness(4,10,4,6)};
            var pickW=Pill(Loc.T("set_wallpaper_pick"),PickCustomWallpaper);pickW.Margin=new Thickness(0,0,6,6);wRow.Children.Add(pickW);
            if(!string.IsNullOrEmpty(prefs.CustomWallpaper)) {
                var clrW=Pill(Loc.T("zoom_reset"),()=>{prefs.CustomWallpaper="";if(prefs.Theme==3)prefs.Theme=0;RefreshHomes();RenderSettingsInto(target,false);});
                clrW.Margin=new Thickness(0,0,6,6);wRow.Children.Add(clrW);
            }
            card.Children.Add(wRow);

            var dimLbl=Txt(Loc.T("set_wallpaper_dim")+" · "+prefs.WallpaperDim+"%",13.5,Ink,500);dimLbl.Margin=new Thickness(6,6,6,6);card.Children.Add(dimLbl);
            var dimRow=new WrapPanel{Margin=new Thickness(4,0,4,8)};
            foreach(var d in new[]{0,15,30,45,60}) {
                int val=d;bool active=prefs.WallpaperDim==val;
                var b=Btn(Txt(val+"%",12.5,active?AccentInk:Ink,active?700:500),val+"%",()=>{prefs.WallpaperDim=val;RefreshHomes();RenderSettingsInto(target,false);},double.NaN,30,8,active?Gold:Surface,active?GoldHot:Hot);
                b.Padding=new Thickness(11,0,11,0);b.Margin=new Thickness(0,0,6,4);dimRow.Children.Add(b);
            }
            card.Children.Add(dimRow);

            Toggle(Loc.T("set_home_motion"),prefs.HomeMotion,v=>{prefs.HomeMotion=v;RefreshHomes();},card,
                string.Join(" · ",Loc.T("wall_valley"),Loc.T("wall_dusk"),Loc.T("wall_north")));
            Heading(Loc.T("set_home_elements"),target);
            card=(StackPanel)Card(target).Child;
            Toggle(Loc.T("set_show_logo"),prefs.ShowHomeLogo,v=>{prefs.ShowHomeLogo=v;RefreshHomes();},card);
            Toggle(Loc.T("set_show_clock"),prefs.Clock,v=>{prefs.Clock=v;RefreshHomes();},card);
            Toggle(Loc.T("set_show_date"),prefs.ShowDate,v=>{prefs.ShowDate=v;RefreshHomes();},card);
            Toggle(Loc.T("set_clock_24"),prefs.Clock24,v=>{prefs.Clock24=v;UpdateClocks();},card);
            Toggle(Loc.T("set_show_sec"),prefs.ShowSeconds,v=>{prefs.ShowSeconds=v;UpdateClockInterval();UpdateClocks();},card);
            Toggle(Loc.T("set_show_greeting"),prefs.ShowGreeting,v=>{prefs.ShowGreeting=v;RefreshHomes();RenderSettingsInto(target,false);},card);
            if(prefs.ShowGreeting) {
                var gb=InputBox(Loc.T("set_custom_greeting"),out var gu);gu.Text=prefs.CustomGreeting;gb.Margin=new Thickness(6,2,6,8);
                gu.TextChanged+=(s,e)=>{prefs.CustomGreeting=gu.Text;UpdateClocks();Dirty();};
                card.Children.Add(gb);
            }
            Toggle(Loc.T("set_show_shortcuts"),prefs.Shortcuts,v=>{prefs.Shortcuts=v;RefreshHomes();},card,"Ярлыки можно перетаскивать для сортировки или прямо на панель вкладок");
            Toggle(Loc.T("set_shortcut_labels"),prefs.ShowShortcutLabels,v=>{prefs.ShowShortcutLabels=v;RefreshHomes();},card);
        }

        // 3. КАСТОМИЗАЦИЯ
        if(sCus && Match("акцент цвет скругление углы шрифт размер масштаб плотность панель закладок домой файл компактные ширина")) {
            Heading(Loc.T("set_accent"),target);
            var acCard=(StackPanel)Card(target).Child;
            var acRow=new WrapPanel{Margin=new Thickness(2,2,2,4)};
            for(int i=0;i<UI.Accents.Length;i++) {
                int idx=i;var ac=UI.Accents[idx];bool active=prefs.AccentIndex==idx;
                var sp=new StackPanel();
                var dot=Box(active?Ico("check",16,ColorOf(ac.InkHex),2.5):null,ColorOf(ac.Hex),18);
                dot.Width=dot.Height=34;dot.HorizontalAlignment=H.Center;
                dot.BorderBrush=active?Ink:Quiet;dot.BorderThickness=new Thickness(active?2:1);
                sp.Children.Add(dot);
                var nm=TxtCentered(ac.Name,11.5,Ink);nm.Margin=new Thickness(0,5,0,0);sp.Children.Add(nm);
                var b=Btn(sp,ac.Name,()=>{prefs.AccentIndex=idx;ApplyTheme();},76,68,11,active?Light:Clear,Hot);
                b.Margin=new Thickness(0,0,6,6);acRow.Children.Add(b);
            }
            acCard.Children.Add(acRow);

            Heading(Loc.T("set_corners")+" · "+Loc.T("set_font")+" · "+Loc.T("set_scale"),target);
            var stCard=(StackPanel)Card(target).Child;
            stCard.Children.Add(Txt("Скругление углов интерфейса",13.5,Ink,500));
            ((TextBlock)stCard.Children[stCard.Children.Count-1]).Margin=new Thickness(4,2,4,6);
            var crRow=new WrapPanel{Margin=new Thickness(2,0,2,10)};
            string[] crNames={"Чёткие","Стандартные","Мягкие"};
            for(int i=0;i<3;i++) {
                int ci=i;bool active=prefs.CornerStyle==ci;
                var b=Btn(Txt(crNames[ci],13,active?AccentInk:Ink,active?700:500),crNames[ci],()=>{prefs.CornerStyle=ci;ApplyTheme();},double.NaN,34,ci==0?4:ci==2?16:9,active?Gold:Surface,active?GoldHot:Hot);
                b.Padding=new Thickness(14,0,14,0);b.Margin=new Thickness(0,0,8,4);crRow.Children.Add(b);
            }
            stCard.Children.Add(crRow);

            var fLbl=Txt("Шрифт интерфейса",13.5,Ink,500);fLbl.Margin=new Thickness(4,4,4,6);stCard.Children.Add(fLbl);
            var fRow=new WrapPanel{Margin=new Thickness(2,0,2,10)};
            for(int i=0;i<UI.FontNames.Length;i++) {
                int fi=i;bool active=prefs.FontIndex==fi;
                var t=Txt(UI.FontNames[fi],13.5,active?AccentInk:Ink,active?700:400);t.FontFamily=new FontFamily(UI.FontNames[fi]);
                var b=Btn(t,UI.FontNames[fi],()=>{prefs.FontIndex=fi;ApplyTheme();},double.NaN,34,9,active?Gold:Surface,active?GoldHot:Hot);
                b.Padding=new Thickness(14,0,14,0);b.Margin=new Thickness(0,0,8,4);fRow.Children.Add(b);
            }
            stCard.Children.Add(fRow);

            var usLbl=Txt("Размер шрифта интерфейса",13.5,Ink,500);usLbl.Margin=new Thickness(4,4,4,6);stCard.Children.Add(usLbl);
            var usRow=new WrapPanel{Margin=new Thickness(2,0,2,10)};
            var scales=new[]{(0.92,"Компактный"),(1.0,"Обычный"),(1.08,"Крупный"),(1.15,"Очень крупный")};
            foreach(var sc in scales) {
                var sv=sc;bool active=Math.Abs(prefs.UiScale-sv.Item1)<0.02;
                var b=Btn(Txt(sv.Item2,12.5,active?AccentInk:Ink,active?700:500),sv.Item2,()=>{prefs.UiScale=sv.Item1;ApplyTheme();},double.NaN,32,9,active?Gold:Surface,active?GoldHot:Hot);
                b.Padding=new Thickness(12,0,12,0);b.Margin=new Thickness(0,0,6,4);usRow.Children.Add(b);
            }
            stCard.Children.Add(usRow);

            var twLbl=Txt("Ширина вкладок",13.5,Ink,500);twLbl.Margin=new Thickness(4,4,4,6);stCard.Children.Add(twLbl);
            var twRow=new WrapPanel{Margin=new Thickness(2,0,2,4)};
            string[] twNames={"Адаптивные","Широкие","Компактные"};
            for(int i=0;i<3;i++) {
                int ti=i;bool active=prefs.TabWidthMode==ti;
                var b=Btn(Txt(twNames[ti],12.5,active?AccentInk:Ink,active?700:500),twNames[ti],()=>{prefs.TabWidthMode=ti;FitTabs();Dirty();RenderSettingsInto(target,false);},double.NaN,32,9,active?Gold:Surface,active?GoldHot:Hot);
                b.Padding=new Thickness(12,0,12,0);b.Margin=new Thickness(0,0,6,4);twRow.Children.Add(b);
            }
            stCard.Children.Add(twRow);

            Heading(Loc.T("set_toolbar"),target);
            var barCard=(StackPanel)Card(target).Child;
            Toggle(Loc.T("set_show_bookmarks"),prefs.ShowBookmarksBar,v=>{prefs.ShowBookmarksBar=v;BuildBookmarksBar();},barCard,"Сюда можно перетаскивать ссылки прямо со страниц (Ctrl+Shift+O)");
            Toggle(Loc.T("set_show_home"),prefs.ShowHome,v=>{prefs.ShowHome=v;RefreshChromeTheme();},barCard);
            Toggle(Loc.T("set_show_openfile"),prefs.ShowOpenFile,v=>{prefs.ShowOpenFile=v;RefreshChromeTheme();},barCard);
            Toggle(Loc.T("set_show_loading"),prefs.ShowLoadingBar,v=>{prefs.ShowLoadingBar=v;UpdateLoadingBar(current.Busy);},barCard);
            Toggle(Loc.T("set_compact_tabs"),prefs.CompactTabs,v=>{prefs.CompactTabs=v;RefreshChromeTheme();},barCard);
            Toggle(Loc.T("set_always_close"),prefs.AlwaysShowClose,v=>{prefs.AlwaysShowClose=v;FitTabs();},barCard);

            var zl=Txt("Масштаб страниц по умолчанию",13.5,Ink,500);zl.Margin=new Thickness(6,10,6,6);barCard.Children.Add(zl);
            var zRow=new WrapPanel{Margin=new Thickness(4,0,4,4)};
            foreach(var z in new[]{0.75,0.9,1.0,1.1,1.25,1.5}) {
                double val=z;bool active=Math.Abs(prefs.DefaultZoom-val)<0.01;
                var b=Btn(Txt(Math.Round(val*100)+"%",12.5,active?AccentInk:Ink,active?700:500),Math.Round(val*100)+"%",()=>{prefs.DefaultZoom=val;Dirty();RenderSettingsInto(target,false);},double.NaN,30,8,active?Gold:Surface,active?GoldHot:Hot);
                b.Padding=new Thickness(10,0,10,0);b.Margin=new Thickness(0,0,5,5);zRow.Children.Add(b);
            }
            barCard.Children.Add(zRow);
        }

        // 4. ВКЛАДКИ И ОКНА
        if(sTabs && Match("вкладки перенос ссылки окно закрепление соседняя звук фон подтверждение закрыть")) {
            Heading(Loc.T("set_tabs_behavior"),target);
            var card=(StackPanel)Card(target).Child;
            Toggle(Loc.T("set_open_next"),prefs.OpenTabNext,v=>prefs.OpenTabNext=v,card);
            Toggle(Loc.T("set_switch_new"),prefs.SwitchToNewTab,v=>prefs.SwitchToNewTab=v,card);
            Toggle(Loc.T("set_mute_bg"),prefs.MuteBackgroundTabs,v=>{prefs.MuteBackgroundTabs=v;ApplyAllWebSettings();},card);
            Toggle(Loc.T("set_confirm_close"),prefs.ConfirmCloseMany,v=>prefs.ConfirmCloseMany=v,card);
            var acts=new WrapPanel{Margin=new Thickness(4,10,4,4)};
            var nw=Pill(Loc.T("new_window")+"  ·  Ctrl+N",()=>NewWindow(),true);nw.Margin=new Thickness(0,0,8,6);acts.Children.Add(nw);
            var all=Pill(Loc.T("tabs_list"),()=>PanelFor("tabs"));all.Margin=new Thickness(0,0,8,6);acts.Children.Add(all);
            if(tabs.Any(x=>x.Pending!=null)) {
                var la=Pill(Loc.T("launch_all"),LaunchAllDeferred);la.Margin=new Thickness(0,0,8,6);acts.Children.Add(la);
            }
            card.Children.Add(acts);
            Hint("Перетаскивание работает везде: переставляйте вкладки, выносите их за пределы окна в новое окно, перетаскивайте ссылки со страниц, закладок и ярлыков на панель вкладок или на панель закладок. Клавиши: Ctrl+Shift+PageUp / PageDown.",card);
        }

        // 4bis. ПОРЯДОК
        if(sOrder && Match("порядок порядок чистка дубликаты папки пространства spaces order folder")) {
            Heading(Loc.T("order_title"),target);
            var card=(StackPanel)Card(target).Child;
            var thrLbl=Txt("Порог напоминания об очистке вкладок (0 — выключено)",13.5,Ink,500);thrLbl.Margin=new Thickness(6,2,6,6);card.Children.Add(thrLbl);
            var thr=new WrapPanel{Margin=new Thickness(4,0,4,8)};
            foreach(var v in new[]{0,5,10,15,25,35,50}) {
                int val=v;bool active=prefs.OrderCleanupThreshold==val;
                var b=Btn(Txt(val==0?"Выкл":val.ToString(),12.5,active?AccentInk:Ink,active?700:500),val.ToString(),()=>{prefs.OrderCleanupThreshold=val;Dirty();RefreshOrderBar();RenderSettingsInto(target,false);},double.NaN,34,8,active?Gold:Surface,active?GoldHot:Hot);
                b.Padding=new Thickness(13,0,13,0);b.Margin=new Thickness(0,0,6,6);thr.Children.Add(b);
            }
            card.Children.Add(thr);
            Toggle("Авто-папки по домену",prefs.AutoFolders,v=>prefs.AutoFolders=v,card,"Предлагать собирать одно-доменные вкладки в папку (кнопка на плашке «Может закроем?» и в контекстном меню вкладки)");
            Toggle("Предложения чистки",prefs.OrderSuggestions,v=>{prefs.OrderSuggestions=v;RefreshOrderBar();},card,"Показывать плашку «Может закроем?» при превышении порога");
            Toggle("Показывать выгоду в МБ",prefs.OrderShowFreedMb,v=>{prefs.OrderShowFreedMb=v;RefreshOrderBar();},card);
            Toggle("Кнопка «Пространства» в панели",prefs.OrderShowPlanet,v=>{prefs.OrderShowPlanet=v;ApplyTheme(true);},card,"Иконка планеты справа в навигационной панели (Ctrl+Space — следующее пространство)");
            Hint("«Порядок» учится вашим правилам: сложил вкладки домена в папку — следующая вкладка с этого домена попадёт туда же. Правила видны и удаляются ниже.",card);

            Heading(Loc.T("order_rules"),target);
            var rulesCard=(StackPanel)Card(target).Child;
            var rules=prefs.OrderRules.ToList();
            if(rules.Count==0) rulesCard.Children.Add(Txt("Правил пока нет — сложите вкладку домена в папку, и правило появится.",13,Gray));
            foreach(var r in rules) {
                var rule=r;
                var f=prefs.OrderFolders.FirstOrDefault(x=>x.Id==rule.FolderId);
                var row=Columns(-1,0);row.Margin=new Thickness(0,0,0,4);
                Place(row,Txt(rule.Domain+"  →  "+(f!=null?f.Name:"?"),13,Ink,500),0);
                var forget=Pill(Loc.T("order_rule_forget"),()=>{prefs.OrderRules.Remove(rule);Dirty();RenderSettingsInto(target,false);});
                Place(row,forget,1);
                rulesCard.Children.Add(row);
            }

            Heading(Loc.T("order_spaces"),target);
            var spCard=(StackPanel)Card(target).Child;
            if(prefs.Spaces.Count==0) Hint(Loc.T("order_spaces_empty_sub"),spCard);
            foreach(var sp in prefs.Spaces) {
                var space=sp;
                var row=Columns(0,-1,0,0);row.Margin=new Thickness(0,0,0,6);row.VerticalAlignment=V.Center;
                Place(row,Txt(space.Emoji+" "+space.Name,13.5,Ink,600),0);
                if(prefs.Spaces.Count>0) {
                    var delSpace=Pill(Loc.T("order_space_delete"),()=>{
                        int fallback=prefs.Spaces.FirstOrDefault(s=>s.Id!=space.Id)?.Id ?? 0;
                        foreach(var t in tabs.Where(t=>t.SpaceId==space.Id)) t.SpaceId=fallback;
                        foreach(var f2 in prefs.OrderFolders.Where(f2=>f2.SpaceId==space.Id)) f2.SpaceId=fallback;
                        bool wasCurrent=prefs.CurrentSpaceId==space.Id;
                        prefs.Spaces.Remove(space);
                        if(wasCurrent) {
                            prefs.CurrentSpaceId=fallback;
                            var target2=prefs.Spaces.FirstOrDefault(s=>s.Id==fallback);
                            if(target2!=null) {
                                prefs.Pins=target2.Pins;prefs.AppTheme=target2.AppTheme;prefs.AccentIndex=target2.AccentIndex;prefs.Theme=target2.Theme;prefs.CustomWallpaper=target2.CustomWallpaper??"";prefs.Engine=target2.Engine;
                            }
                            if(!tabs.Any(t2=>!t2.Closed && t2.SpaceId==prefs.CurrentSpaceId)) NewTab(null,false,true);
                        }
                        Dirty();
                        ApplyTheme(true);
                        RebuildStrip();
                        RenderSettingsInto(target,false);
                    });
                    delSpace.Margin=new Thickness(8,0,0,0);
                    Place(row,delSpace,3);
                }
                var kidsPill=Pill("🧸",()=>{space.KidsMode=!space.KidsMode;Dirty();RenderSettingsInto(target,false);},space.KidsMode);
                kidsPill.Margin=new Thickness(0,0,0,0);
                Place(row,kidsPill,2);
                spCard.Children.Add(row);
                if(space.KidsMode) {
                    var domBox=InputBox(Loc.T("order_kid_allowed"),out var domInput);domInput.Text=string.Join(", ",space.AllowedDomains);domBox.Margin=new Thickness(4,0,4,8);
                    domInput.TextChanged+=(s,e)=>{space.AllowedDomains=domInput.Text.Split(',').Select(x=>x.Trim()).Where(x=>x.Length>0).ToList();Dirty();};
                    spCard.Children.Add(domBox);
                }
            }
            var newSpace=Pill("＋  "+Loc.T("order_space_create"),CreateSpace,true);
            newSpace.Margin=new Thickness(4,6,4,2);
            spCard.Children.Add(newSpace);
        }

        // 5. ОПТИМИЗАЦИЯ
        if(sOpt && Match("оптимизация память озу ram скорость gpu ускорение анимации спящие сон кеш производительность")) {
            Heading(Loc.T("set_perf"),target);
            var memCard=(StackPanel)Card(target).Child;
            long ram=0;try{ram=Process.GetCurrentProcess().WorkingSet64;}catch{}
            int sleeping=tabs.Count(x=>x.Sleeping);
            int deferred=tabs.Count(x=>x.Pending!=null);
            int loaded=tabs.Count(x=>x.Core!=null);
            var stats=Columns(-1,-1,-1,-1);
            void Stat(int col,string val,string lbl) {
                var st=new StackPanel{Margin=new Thickness(4,2,4,2)};
                st.Children.Add(Txt(val,20,Ink,700));
                st.Children.Add(Txt(lbl,12,Gray));
                Place(stats,st,col);
            }
            Stat(0,Addresses.FormatSize(ram),"ОЗУ процесса");
            Stat(1,tabs.Count.ToString(),"Всего вкладок");
            Stat(2,loaded.ToString(),"Активных WebView");
            Stat(3,(sleeping+deferred).ToString(),"Спит / отложено");
            memCard.Children.Add(stats);

            var mActs=new WrapPanel{Margin=new Thickness(2,14,2,2)};
            var freeBtn=Pill(Loc.T("set_free_ram"),async ()=>{
                int n=await FreeMemoryNow();
                RenderSettingsInto(target,false);
                MessageBox.Show(this,n>0?"Усыплено фоновых вкладок: "+n+". ОЗУ освобождено.":"Все фоновые вкладки уже спят или активны.","Оптимизация StenBrowser");
            },true);
            freeBtn.Margin=new Thickness(0,0,8,4);mActs.Children.Add(freeBtn);
            memCard.Children.Add(mActs);

            Heading(Loc.T("optimization"),target);
            var prCard=(StackPanel)Card(target).Child;
            var prRow=new WrapPanel();
            void Preset(string label,string desc,Action apply) {
                var b=Pill(label,()=>{apply();ApplyTheme();ApplyAllWebSettings();Dirty();RenderSettingsInto(target,false);});
                b.ToolTip=desc;b.Margin=new Thickness(0,0,8,6);prRow.Children.Add(b);
            }
            Preset("Баланс","Оптимальное сочетание красоты и скорости",()=>{
                prefs.Animations=true;prefs.LazyRestore=true;prefs.AutoSleepTabs=false;prefs.HardwareAcceleration=true;prefs.OnlineSuggestions=true;prefs.DiskCacheMb=0;
            });
            Preset("Макс. скорость","Минимум задержек и максимум плавности",()=>{
                prefs.Animations=true;prefs.LazyRestore=false;prefs.AutoSleepTabs=false;prefs.HardwareAcceleration=true;prefs.OnlineSuggestions=true;prefs.DiskCacheMb=512;
            });
            Preset("Экономия ОЗУ","Минимум нагрузки на память и батарею",()=>{
                prefs.Animations=false;prefs.LazyRestore=true;prefs.AutoSleepTabs=true;prefs.SleepMinutes=15;prefs.OnlineSuggestions=false;prefs.DiskCacheMb=128;
            });
            prCard.Children.Add(prRow);

            Heading(Loc.T("set_perf"),target);
            var oCard=(StackPanel)Card(target).Child;
            Toggle(Loc.T("set_animations"),prefs.Animations,v=>{prefs.Animations=v;UI.AnimationsEnabled=v;UpdateLoadingBar(current.Busy);RefreshHomes();},oCard,"Отключите для максимального отклика на слабых ПК");
            Toggle(Loc.T("set_lazy_restore"),prefs.LazyRestore,v=>prefs.LazyRestore=v,oCard,"Восстановленные вкладки не тратят ОЗУ до первого клика");
            Toggle(Loc.T("set_auto_sleep"),prefs.AutoSleepTabs,v=>prefs.AutoSleepTabs=v,oCard,"Освобождает память у фоновых вкладок без звука и закрепления");
            if(prefs.AutoSleepTabs) {
                var slLbl=Txt("Засыпание через",13,Ink,500);slLbl.Margin=new Thickness(6,4,6,6);oCard.Children.Add(slLbl);
                var slRow=new WrapPanel{Margin=new Thickness(4,0,4,8)};
                foreach(var mins in new[]{5,15,30,60}) {
                    int m=mins;bool active=prefs.SleepMinutes==m;
                    var b=Btn(Txt(m+" мин",12.5,active?AccentInk:Ink,active?700:500),m+" мин",()=>{prefs.SleepMinutes=m;Dirty();RenderSettingsInto(target,false);},double.NaN,30,8,active?Gold:Surface,active?GoldHot:Hot);
                    b.Padding=new Thickness(11,0,11,0);b.Margin=new Thickness(0,0,6,4);slRow.Children.Add(b);
                }
                oCard.Children.Add(slRow);
            }
            Toggle(Loc.T("set_hw_accel"),prefs.HardwareAcceleration,v=>{prefs.HardwareAcceleration=v;environment=null;},oCard,"Требуется перезапуск браузера для полного применения");

            var dcLbl=Txt("Ограничение дискового кеша (применится при перезапуске)",13.5,Ink,500);dcLbl.Margin=new Thickness(6,10,6,6);oCard.Children.Add(dcLbl);
            var dcRow=new WrapPanel{Margin=new Thickness(4,0,4,4)};
            foreach(var mb in new[]{0,128,256,512,1024}) {
                int v=mb;bool active=prefs.DiskCacheMb==v;
                string txt=v==0?"Авто":v+" МБ";
                var b=Btn(Txt(txt,12.5,active?AccentInk:Ink,active?700:500),txt,()=>{prefs.DiskCacheMb=v;environment=null;Dirty();RenderSettingsInto(target,false);},double.NaN,30,8,active?Gold:Surface,active?GoldHot:Hot);
                b.Padding=new Thickness(11,0,11,0);b.Margin=new Thickness(0,0,6,4);dcRow.Children.Add(b);
            }
            oCard.Children.Add(dcRow);
        }

        // 5B. TOR
        if(sTor && Match("tor тор onion аноним анонимность мост bridge луковиц приватный tor.exe сеть подключение поиск поисковик фон обои запуск javascript попапы скачивание файлов downloads popups scripts search engine wallpaper connection")) {
            Heading(Loc.T("tor_home_title"),target);
            var main=(StackPanel)Card(target).Child;
            var launch=Columns(-1,0);
            launch.Margin=new Thickness(4,4,4,8);
            var desc=Place(launch,Txt(Loc.T("tor_desc"),13,Ink,500));
            desc.TextWrapping=TextWrapping.Wrap;desc.Margin=new Thickness(0,0,16,0);
            Place(launch,Pill(Loc.T("tor_open"),OpenTorWindow,true),1).ToolTip="Ctrl+Alt+T";
            main.Children.Add(launch);
            var pathBox=InputBox(Loc.T("tor_path"),out var tbPath);
            pathBox.Margin=new Thickness(4,6,4,4);
            tbPath.Text=prefs.TorExePath??"";
            tbPath.ToolTip=Loc.T("tor_path_hint");
            tbPath.TextChanged+=(s2,e2)=>{prefs.TorExePath=tbPath.Text;torWindow?.ResetConnectionError();Dirty();};
            var pathRow=Columns(-1,0);
            var row=Row();row.Margin=new Thickness(3,6,4,4);
            var browse=Pill(Loc.T("tor_browse"),()=>{
                var dlg=new OpenFileDialog{Title=Loc.T("tor_browse"),Filter="tor.exe|tor.exe|*.*|*.*"};
                if(dlg.ShowDialog(this)==true) tbPath.Text=dlg.FileName;
            });
            var detect=Pill(Loc.T("tor_detect"),async ()=>{
                var path=tbPath.Text;
                try {
                    var f=await System.Threading.Tasks.Task.Run(()=>TorLauncher.FindTorExe(path));
                    if(!closing)MessageBox.Show(this,f==null?Loc.T("tor_not_found"):string.Format(Loc.T("tor_found"),f),"StenBrowser");
                } catch(Exception ex){if(!closing)MessageBox.Show(this,ex.Message,"StenBrowser");}
            });
            detect.Margin=new Thickness(8,0,0,0);
            row.Children.Add(browse);row.Children.Add(detect);
            pathRow.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            pathRow.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            Place(pathRow,pathBox);Place(pathRow,row,1);
            pathRow.SizeChanged+=(s,e)=>{
                bool narrow=e.NewSize.Width<570;
                Grid.SetRow(row,narrow?1:0);
                Grid.SetColumn(row,narrow?0:1);
            };
            main.Children.Add(pathRow);
            Hint(Loc.T("tor_path_hint"),main);
            Toggle(Loc.T("tor_auto"),prefs.TorAutoStart,v=>prefs.TorAutoStart=v,main);
            Hint(Loc.T("tor_disclaimer"),main);

            Heading(Loc.T("set_wallpaper"),target);
            var design=(StackPanel)Card(target).Child;
            WallpaperPicker(design,true,()=>RenderSettingsInto(target,false));
            var choose=Columns(-1,0);
            choose.Margin=new Thickness(6,12,6,4);
            var caption=Place(choose,Txt(Loc.T("set_search_default"),14,Ink,500));
            caption.TextWrapping=TextWrapping.Wrap;
            var engineRow=Row();
            engineRow.Children.Add(Txt(Addresses.EngineName(prefs.TorEngine),13.5,Ink,600));
            var down=Ico("down",15,Ink);down.Margin=new Thickness(10,0,0,0);
            engineRow.Children.Add(down);
            var engine=Place(choose,Btn(engineRow,Loc.T("pick_engine"),null,double.NaN,36,11,Quiet,QuietHover),1);
            engine.Padding=new Thickness(14,0,14,0);
            engine.Click+=(s,e)=>{
                var menu=Menu();
                for(int i=-1;i<Addresses.Engines.Length;i++) {
                    int n=i;
                    Option(menu,Addresses.EngineName(n),()=>SetTorEngine(n),prefs.TorEngine==n?"check":null);
                }
                ShowMenu(engine,menu,true);
            };
            design.Children.Add(choose);

            Heading(Loc.T("privacy")+" · Tor",target);
            var privacy=(StackPanel)Card(target).Child;
            Toggle(Loc.T("set_scripts"),prefs.TorScripts,v=>{prefs.TorScripts=v;torWindow?.RefreshHome();},privacy);
            Toggle(Loc.T("set_popups"),prefs.TorBlockPopups,v=>prefs.TorBlockPopups=v,privacy);
            Toggle(Loc.T("tor_downloads"),prefs.TorBlockDownloads,v=>prefs.TorBlockDownloads=v,privacy);

            Heading(Loc.T("tor_bridges"),target);
            var tCard=(StackPanel)Card(target).Child;
            var bridges=new TextBox{Height=96,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,FontFamily=UI.Font,FontSize=12,Padding=new Thickness(10,8,10,8),Background=Surface,Foreground=Ink,BorderBrush=Quiet,BorderThickness=new Thickness(1),CaretBrush=Ink,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(2,0,2,2),Text=prefs.TorBridges??""};
            bridges.TextChanged+=(s2,e2)=>{prefs.TorBridges=bridges.Text;torWindow?.ResetConnectionError();Dirty();};
            tCard.Children.Add(bridges);
            Toggle(Loc.T("tor_local_bridges"),prefs.TorLocalBridges,v=>prefs.TorLocalBridges=v,tCard);
            Hint(Loc.T("tor_bridges_hint"),tCard);
        }

        // 6. ПРИВАТНОСТЬ
        if(sPriv && Match("приватность безопасность отслеживание tracking история пароли автозаполнение javascript всплывающие devtools cookie кеш очистить выход")) {
            Heading(Loc.T("set_tracking"),target);
            var card=(StackPanel)Card(target).Child;
            var lvRow=new WrapPanel{Margin=new Thickness(2,2,2,4)};
            string[] levels={"Выкл","Базовая","Сбалансированная","Строгая"};
            for(int i=0;i<4;i++) {
                int lv=i;bool active=prefs.TrackingLevel==lv;
                var b=Btn(Txt(levels[lv],13,active?AccentInk:Ink,active?700:500),levels[lv],()=>{
                    prefs.TrackingLevel=lv;ApplyAllWebSettings();Dirty();RenderSettingsInto(target,false);
                },double.NaN,34,9,active?Gold:Surface,active?GoldHot:Hot);
                b.Padding=new Thickness(12,0,12,0);b.Margin=new Thickness(0,0,6,6);lvRow.Children.Add(b);
            }
            card.Children.Add(lvRow);
            Hint("Использует встроенную защиту движка WebView2 от сторонних трекеров.",card);

            Heading(Loc.T("privacy"),target);
            var pCard=(StackPanel)Card(target).Child;
            Toggle(Loc.T("set_save_history"),prefs.SaveHistory,v=>prefs.SaveHistory=v,pCard);
            Toggle(Loc.T("set_autofill"),prefs.Autofill,v=>{prefs.Autofill=v;ApplyAllWebSettings();},pCard);
            Toggle(Loc.T("set_save_pwd"),prefs.SavePasswords,v=>{prefs.SavePasswords=v;ApplyAllWebSettings();},pCard);
            Toggle(Loc.T("set_scripts"),prefs.EnableScripts,v=>{prefs.EnableScripts=v;ApplyAllWebSettings();},pCard,"Изменение применится после обновления страницы");
            Toggle(Loc.T("set_popups"),prefs.BlockPopups,v=>prefs.BlockPopups=v,pCard);
            Toggle(Loc.T("set_statusbar"),prefs.StatusBar,v=>{prefs.StatusBar=v;ApplyAllWebSettings();},pCard);
            Toggle(Loc.T("set_devtools"),prefs.DevTools,v=>{prefs.DevTools=v;ApplyAllWebSettings();},pCard);
            Toggle(Loc.T("set_clear_exit"),prefs.ClearOnExit,v=>prefs.ClearOnExit=v,pCard,"Закладки и настройки сохранятся");

            Heading(Loc.T("set_clear_data"),target);
            var cCard=(StackPanel)Card(target).Child;
            CheckBox Chk(string label,bool def) {
                var cb=new CheckBox{Content=Txt(label,13.5,Ink,500),IsChecked=def,Margin=new Thickness(4,4,4,4),VerticalContentAlignment=V.Center};
                cCard.Children.Add(cb);return cb;
            }
            var cbCookies=Chk("Cookie и данные авторизации",true);
            var cbCache=Chk("Кеш страниц и изображений",true);
            var cbStorage=Chk("Локальное хранилище (LocalStorage / IndexedDB)",false);
            var cbHistory=Chk("История посещений StenBrowser",false);
            var cbAutofill=Chk("Данные автозаполнения",false);
            var cbPasswords=Chk("Сохранённые пароли",false);

            var cleanBtn=Pill(Loc.T("set_clear_data"),async ()=>{
                var kinds=(CoreWebView2BrowsingDataKinds)0;
                if(cbCookies.IsChecked==true) kinds|=CoreWebView2BrowsingDataKinds.Cookies;
                if(cbCache.IsChecked==true) kinds|=CoreWebView2BrowsingDataKinds.DiskCache;
                if(cbStorage.IsChecked==true) kinds|=CoreWebView2BrowsingDataKinds.AllDomStorage;
                if(cbAutofill.IsChecked==true) kinds|=CoreWebView2BrowsingDataKinds.GeneralAutofill;
                if(cbPasswords.IsChecked==true) kinds|=CoreWebView2BrowsingDataKinds.PasswordAutosave;
                bool clearHist=cbHistory.IsChecked==true;
                if(kinds==0 && !clearHist) { MessageBox.Show(this,"Отметьте хотя бы один пункт.","Очистка данных"); return; }
                if(MessageBox.Show(this,"Удалить выбранные данные браузера?","Данные StenBrowser",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
                try {
                    if(clearHist) { prefs.History.Clear(); closed.Clear(); closedList.Clear(); Dirty(); }
                    if(kinds!=0) {
                        var tab=tabs.FirstOrDefault(x=>!x.Private && x.Core!=null);
                        if(tab==null) { tab=NewTab(null,false); var web=await Init(tab); if(web==null)return; web.Visibility=Vis.Collapsed; }
                        await tab.Core.Profile.ClearBrowsingDataAsync(kinds);
                    }
                    MessageBox.Show(this,"Выбранные данные удалены.","StenBrowser");
                } catch(Exception ex){ MessageBox.Show(this,ex.GetBaseException().Message,"StenBrowser"); }
            },true);
            cleanBtn.Margin=new Thickness(2,10,2,2);cCard.Children.Add(cleanBtn);
        }

        // 7. ФАЙЛЫ И ЗАГРУЗКИ
        if(sFiles && Match("файлы загрузки папка сохранить pdf html изображения видео")) {
            Heading(Loc.T("open_file"),target);
            var fCard=(StackPanel)Card(target).Child;
            var openBtn=Pill(Loc.T("open_computer_file")+"  ·  Ctrl+O",PickAndOpenFiles,true);
            openBtn.Margin=new Thickness(2,2,2,8);fCard.Children.Add(openBtn);
            Toggle(Loc.T("set_open_files_new"),prefs.OpenFilesInNewTab,v=>prefs.OpenFilesInNewTab=v,fCard);
            Hint("Поддерживаются: HTML, PDF, TXT, MD, JSON, XML, CSV, SVG, PNG, JPG, GIF, WebP, MP4, WebM, MP3, WAV. Остальные файлы открываются через карточку с кнопкой запуска в системной программе. Можно также перетащить файл прямо на окно или ввести путь в адресной строке.",fCard);

            Heading(Loc.T("downloads"),target);
            var dCard=(StackPanel)Card(target).Child;
            var curDir=string.IsNullOrWhiteSpace(prefs.DownloadDir)?Loc.T("system_downloads"):prefs.DownloadDir;
            var dirLbl=Txt(curDir,13.5,Ink,600);dirLbl.TextWrapping=TextWrapping.Wrap;dirLbl.Margin=new Thickness(4,2,4,10);dCard.Children.Add(dirLbl);
            var dRow=new WrapPanel{Margin=new Thickness(2,0,2,8)};
            var pickDir=Pill(Loc.T("set_choose_folder"),()=>{
                var dlg=new SaveFileDialog {
                    Title="Выберите папку загрузок и нажмите «Сохранить»",
                    FileName="Сохранить сюда",
                    CheckFileExists=false,OverwritePrompt=false,ValidateNames=false
                };
                if(dlg.ShowDialog(this)==true) {
                    var folder=Path.GetDirectoryName(dlg.FileName);
                    if(!string.IsNullOrEmpty(folder) && Directory.Exists(folder)) {
                        prefs.DownloadDir=folder;Dirty();RenderSettingsInto(target,false);
                    }
                }
            });
            pickDir.Margin=new Thickness(0,0,6,6);dRow.Children.Add(pickDir);
            if(!string.IsNullOrWhiteSpace(prefs.DownloadDir)) {
                var rst=Pill(Loc.T("set_default"),()=>{prefs.DownloadDir="";Dirty();RenderSettingsInto(target,false);});
                rst.Margin=new Thickness(0,0,6,6);dRow.Children.Add(rst);
            }
            var openDir=Pill(Loc.T("set_open_folder"),()=>{
                string p=Directory.Exists(prefs.DownloadDir)?prefs.DownloadDir:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");
                if(Directory.Exists(p)) Process.Start(new ProcessStartInfo("explorer.exe","\""+p+"\""){UseShellExecute=false});
            });
            openDir.Margin=new Thickness(0,0,0,6);dRow.Children.Add(openDir);
            dCard.Children.Add(dRow);
            Toggle(Loc.T("set_ask_dl"),prefs.AskDownloadPath,v=>prefs.AskDownloadPath=v,dCard);
            Toggle(Loc.T("set_open_dl_start"),prefs.OpenDownloadsOnStart,v=>prefs.OpenDownloadsOnStart=v,dCard);
        }

        // 8. О БРАУЗЕРЕ
        if(sAbout && Match("о браузере версия профиль экспорт импорт сброс клавиши")) {
            Heading(Loc.T("set_profile"),target);
            var prCard=(StackPanel)Card(target).Child;
            var prRow=new WrapPanel{Margin=new Thickness(2,2,2,6)};
            var expB=Pill(Loc.T("export")+" "+Loc.T("bookmarks").ToLowerInvariant(),ExportBookmarks);expB.Margin=new Thickness(0,0,8,6);prRow.Children.Add(expB);
            var impB=Pill(Loc.T("import")+" "+Loc.T("bookmarks").ToLowerInvariant(),ImportBookmarks);impB.Margin=new Thickness(0,0,8,6);prRow.Children.Add(impB);
            var dirB=Pill(Loc.T("set_profile_folder"),()=>{
                try {Process.Start(new ProcessStartInfo("explorer.exe","\""+Boot.Root+"\""){UseShellExecute=false});}catch{}
            });
            dirB.Margin=new Thickness(0,0,8,6);prRow.Children.Add(dirB);
            prCard.Children.Add(prRow);
            var resetBtn=Pill(Loc.T("set_reset"),()=>{
                if(MessageBox.Show(this,"Сбросить все настройки StenBrowser по умолчанию? Включится системная тема; ваши закладки и история сохранятся.","Сброс настроек",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
                prefs.ResetDefaults(true);
                environment=null;
                ApplyTheme();ApplyAllWebSettings();Dirty();
            });
            resetBtn.Margin=new Thickness(2,4,2,2);prCard.Children.Add(resetBtn);
            Hint("Экспорт и импорт закладок используют формат HTML, совместимый с Google Chrome и Mozilla Firefox.",prCard);
            var abCard=(StackPanel)Card(target).Child;
            AboutContent(abCard);
        }

        if(target.Children.Count==0) Hint(Loc.T("set_not_found")+" «"+q+"»",target);
        if(animate && UI.AnimationsEnabled) {
            int order=0;
            foreach(FrameworkElement item in target.Children)
                FadeIn(item,205,9,Math.Min(120,22*order++));
        }
    }

    void ApplyLanguageLive(string lang) {
        prefs.Language=lang;
        Loc.Current=lang;
        Dirty();
        foreach(var win in OpenWindows.ToArray()) win.RefreshChromeTheme();
    }

    // --- Plugins / Extensions Side Panel ---
    void BuildPluginsPanel() {
        var builtins=new (string id,string name,string desc,string icon)[] {
            ("adblock","AdBlock Lite","Блокировка популярных рекламных и трекер-доменов","shield"),
            ("cookie_hide","Cookie Banner Hider","Автоматически скрывает назойливые cookie-баннеры","check"),
            ("dark_sites","Dark Reader Lite","Тёмный режим для любых сайтов","moon"),
            ("reader_css","Focus Reader","Убирает боковые колонки и делает текст удобнее","file"),
            ("anti_copy","Anti-Copy Unlock","Снимает запрет на выделение и копирование текста","copy")
        };
        Heading(Loc.T("plugins_builtin"));
        var bCard=(StackPanel)Card().Child;
        foreach(var bp in builtins) {
            string pid=bp.id;
            bool on=prefs.EnabledPlugins.Contains(pid);
            Toggle(bp.name,on,v=>{
                if(v) { if(!prefs.EnabledPlugins.Contains(pid)) prefs.EnabledPlugins.Add(pid); }
                else prefs.EnabledPlugins.Remove(pid);
                Dirty();
                ApplyPluginsToAllOpenTabs();
            },bCard,bp.desc);
        }
        Hint(Loc.T("plugins_live_hint"));

        Heading(Loc.T("plugins_custom"));
        var cCard=(StackPanel)Card().Child;
        if(prefs.CustomPlugins.Count==0) Hint(Loc.T("plugins_custom_empty"),cCard);
        else {
            foreach(var cp in prefs.CustomPlugins.ToArray()) {
                var item=cp;
                var row=Columns(-1,0);
                var inner=new StackPanel();
                Toggle(item.Name+(item.IsCss?" (.css)":" (.js)"),item.Enabled,v=>{item.Enabled=v;Dirty();ApplyPluginsToAllOpenTabs();},inner,Path.GetFileName(item.FilePath));
                Place(row,inner,0);
                Place(row,Btn(Ico("close",14,Gray),Loc.T("remove"),()=>{
                    prefs.CustomPlugins.Remove(item);Dirty();PanelFor("plugins",true);
                },26,26),1);
                cCard.Children.Add(row);
            }
        }
        var addWrap=new WrapPanel{Margin=new Thickness(2,6,2,2)};
        var addJs=Pill(Loc.T("plugins_add_js"),()=>{
            var dlg=new OpenFileDialog{Title="Выберите плагин (.js или .css)",Filter="Плагины (*.js;*.css)|*.js;*.css"};
            if(dlg.ShowDialog(this)!=true)return;
            string dest=Path.Combine(PluginsFolder,Path.GetFileName(dlg.FileName));
            try { File.Copy(dlg.FileName,dest,true); } catch { dest=dlg.FileName; }
            string ext=Path.GetExtension(dest).TrimStart('.').ToLowerInvariant();
            prefs.CustomPlugins.Add(new PluginItem{Id=Guid.NewGuid().ToString("N").Substring(0,8),Name=Path.GetFileNameWithoutExtension(dest),IsCss=ext=="css",FilePath=dest,Enabled=true});
            Dirty();ApplyPluginsToAllOpenTabs();PanelFor("plugins",true);
        },true);
        addJs.Margin=new Thickness(0,0,6,6);addWrap.Children.Add(addJs);
        var openPDir=Pill(Loc.T("dl_folder"),()=>{
            try { Process.Start(new ProcessStartInfo("explorer.exe","\""+PluginsFolder+"\""){UseShellExecute=false}); } catch {}
        });
        openPDir.Margin=new Thickness(0,0,0,6);addWrap.Children.Add(openPDir);
        cCard.Children.Add(addWrap);

        Heading(Loc.T("ext_section"));
        var eCard=(StackPanel)Card().Child;
        Hint(Loc.T("ext_hint"),eCard);
        var addExt=Pill(Loc.T("ext_add"),async()=>{
            var dlg=new SaveFileDialog {
                Title="Выберите папку с manifest.json и нажмите «Сохранить»",
                FileName="manifest.json",CheckFileExists=false,OverwritePrompt=false,ValidateNames=false
            };
            if(dlg.ShowDialog(this)!=true) return;
            string folder=Path.GetDirectoryName(dlg.FileName);
            if(string.IsNullOrEmpty(folder) || !File.Exists(Path.Combine(folder,"manifest.json"))) {
                MessageBox.Show(this,"В выбранной папке не найден файл manifest.json.","Расширения StenBrowser",MessageBoxButton.OK,MessageBoxImage.Information);
                return;
            }
            string err=await InstallNativeExtensionAsync(folder);
            if(err!=null) MessageBox.Show(this,"Не удалось подключить расширение:\n"+err,"Расширения StenBrowser",MessageBoxButton.OK,MessageBoxImage.Warning);
            else MessageBox.Show(this,"Расширение подключено! Перезагрузите страницу.","Расширения StenBrowser",MessageBoxButton.OK,MessageBoxImage.Information);
        });
        eCard.Children.Add(addExt);
    }

    // --- Quick Text Translator Side Panel ---
    void BuildTranslatorPanel() {
        var langPick=new ComboBox{Height=34,Margin=new Thickness(0,0,0,10)};
        int selIdx=0;
        for(int i=0;i<Loc.TranslateLanguages.Length;i++) {
            langPick.Items.Add(Loc.TranslateLanguages[i].Name);
            if(Loc.TranslateLanguages[i].Code==prefs.TranslateTarget) selIdx=i;
        }
        langPick.SelectedIndex=selIdx;
        langPick.SelectionChanged+=(s,e)=>{
            if(langPick.SelectedIndex>=0 && langPick.SelectedIndex<Loc.TranslateLanguages.Length) {
                prefs.TranslateTarget=Loc.TranslateLanguages[langPick.SelectedIndex].Code;Dirty();
                if(translateBarOpen) BuildTranslateBar();
            }
        };
        list.Children.Add(Txt(Loc.T("translate_to"),13,Gray,600));
        list.Children.Add(langPick);

        if(current!=null && !current.IsHome && !current.IsSettings && current.Core!=null) {
            var pBtn=Pill(current.Translated?Loc.T("show_original"):Loc.T("translate_page"),async()=>{
                if(current.Translated) { RestoreOriginalPage(current); PanelFor("translator",true); }
                else { await TranslateCurrentPageAsync(current,prefs.TranslateTarget); PanelFor("translator",true); }
            },true);
            pBtn.Margin=new Thickness(0,0,0,14);list.Children.Add(pBtn);
        }

        Heading(Loc.T("text_translator"));
        var src=new TextBox{AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=96,Padding=new Thickness(10),FontSize=13.5,Background=Surface,Foreground=Ink,BorderBrush=Quiet,BorderThickness=new Thickness(1),Margin=new Thickness(0,0,0,8)};
        list.Children.Add(src);
        var outBox=new TextBox{AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,IsReadOnly=true,MinHeight=96,Padding=new Thickness(10),FontSize=13.5,Background=CardBg,Foreground=Ink,BorderBrush=Quiet,BorderThickness=new Thickness(1),Margin=new Thickness(0,8,0,8)};
        var runRow=new WrapPanel();
        var goBtn=Pill(Loc.T("translate_now"),async()=>{
            if(string.IsNullOrWhiteSpace(src.Text)) return;
            outBox.Text=Loc.T("translating");
            string res=await TranslateTextAsync(src.Text,prefs.TranslateTarget);
            outBox.Text=res??Loc.T("translate_failed");
        },true);
        goBtn.Margin=new Thickness(0,0,6,4);runRow.Children.Add(goBtn);
        var cpBtn=Pill(Loc.T("copy"),()=>CopyText(outBox.Text));
        cpBtn.Margin=new Thickness(0,0,0,4);runRow.Children.Add(cpBtn);
        list.Children.Add(runRow);
        list.Children.Add(outBox);
    }

    // --- Real Chromium/Edge DevTools Docked Side Panel (Win32 SetParent via HwndHost) ---
    void BuildDevToolsPanel() {
        var root=new DockPanel {Margin=new Thickness(0)};
        sidebar.Child=root;

        var bar=new Border{Background=Paper,BorderBrush=Quiet,BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(12,7,8,7)};
        var header=Columns(-1,0,0);
        var titleRow=Row();
        titleRow.Children.Add(Ico("code",16,Ink));
        var title=Txt(" "+PanelLabel("devtools"),15.5,Ink,700);
        title.VerticalAlignment=V.Center;
        titleRow.Children.Add(title);
        Place(header,titleRow,0);
        Place(header,Tool("window",Loc.T("devtools_detach"),()=>DetachDevTools(current),16),1);
        Place(header,Tool("close",Loc.T("close")+"  ·  Esc",()=>PanelFor("")),2);
        bar.Child=header;
        DockPanel.SetDock(bar,Dock.Top);
        root.Children.Add(bar);

        var hostGrid=new Grid{Background=Paper,ClipToBounds=true};
        EnsureDevToolsHost();
        if(devToolsHost.Parent is Panel oldP) oldP.Children.Remove(devToolsHost);
        hostGrid.Children.Add(devToolsHost);

        var statusInner=new StackPanel{MaxWidth=300,HorizontalAlignment=H.Center,VerticalAlignment=V.Center};
        devToolsStatusText=Txt("",13,Gray);
        devToolsStatusText.TextWrapping=TextWrapping.Wrap;
        devToolsStatusText.TextAlignment=TextAlignment.Center;
        devToolsStatusText.Margin=new Thickness(0,0,0,14);
        statusInner.Children.Add(devToolsStatusText);
        devToolsStatusActions=new StackPanel{HorizontalAlignment=H.Center};
        statusInner.Children.Add(devToolsStatusActions);
        devToolsStatus=Box(statusInner,Paper,20,0);
        devToolsStatus.HorizontalAlignment=H.Stretch;
        devToolsStatus.VerticalAlignment=V.Stretch;
        devToolsStatus.Visibility=Vis.Collapsed;
        hostGrid.Children.Add(devToolsStatus);

        root.Children.Add(hostGrid);
        SyncDevToolsHost();
    }

    void PickCustomWallpaper() {
        var dlg=new OpenFileDialog {
            Title="Выберите картинку для фона новой вкладки",
            Filter="Изображения|*.png;*.jpg;*.jpeg;*.webp;*.bmp|Все файлы (*.*)|*.*"
        };
        if(dlg.ShowDialog(this)!=true) return;
        prefs.CustomWallpaper=dlg.FileName;
        prefs.Theme=3;
        customWallKey="";
        RefreshHomes();Dirty();
        RerenderActiveSettings();
    }

    void ExportBookmarks() {
        var dlg=new SaveFileDialog {
            Title="Экспорт закладок (HTML)",
            Filter="Закладки HTML (*.html)|*.html",
            FileName="stenbrowser-bookmarks.html"
        };
        if(dlg.ShowDialog(this)!=true)return;
        try {
            var sb=new StringBuilder();
            sb.AppendLine("<!DOCTYPE NETSCAPE-Bookmark-file-1>");
            sb.AppendLine("<META HTTP-EQUIV=\"Content-Type\" CONTENT=\"text/html; charset=UTF-8\">");
            sb.AppendLine("<TITLE>Закладки StenBrowser</TITLE>");
            sb.AppendLine("<H1>Закладки StenBrowser</H1><DL><p>");
            foreach(var m in prefs.Marks) {
                sb.Append("  <DT><A HREF=\"").Append(WebUtility.HtmlEncode(m.Url)).Append("\">")
                  .Append(WebUtility.HtmlEncode(m.Name)).AppendLine("</A>");
            }
            sb.AppendLine("</DL><p>");
            File.WriteAllText(dlg.FileName,sb.ToString(),Encoding.UTF8);
            MessageBox.Show(this,"Экспортировано закладок: "+prefs.Marks.Count,"Экспорт закладок");
        } catch(Exception ex){ MessageBox.Show(this,ex.Message,"Экспорт закладок"); }
    }

    void ImportBookmarks() {
        var dlg=new OpenFileDialog {
            Title="Импорт закладок (HTML из Chrome / Firefox / StenBrowser)",
            Filter="Закладки HTML (*.html;*.htm)|*.html;*.htm|Все файлы (*.*)|*.*"
        };
        if(dlg.ShowDialog(this)!=true)return;
        try {
            string html=File.ReadAllText(dlg.FileName,Encoding.UTF8);
            var rx=new Regex(@"<A\s+[^>]*HREF\s*=\s*""([^""]+)""[^>]*>([^<]*)</A>",RegexOptions.IgnoreCase);
            var existing=new HashSet<string>(prefs.Marks.Select(x=>x.Url),StringComparer.OrdinalIgnoreCase);
            int added=0;
            foreach(Match m in rx.Matches(html)) {
                var url=Addresses.Web(WebUtility.HtmlDecode(m.Groups[1].Value));
                if(url==null || !existing.Add(url))continue;
                var name=WebUtility.HtmlDecode(m.Groups[2].Value).Trim();
                if(name.Length==0) name=new Uri(url).Host;
                if(name.Length>120) name=name.Substring(0,120);
                prefs.Marks.Add(new Link(name,url));
                added++;
            }
            BuildBookmarksBar();Dirty();Sync();
            if(screen=="marks")RefreshList();
            MessageBox.Show(this,"Добавлено новых закладок: "+added,"Импорт закладок");
        } catch(Exception ex){ MessageBox.Show(this,ex.Message,"Импорт закладок"); }
    }

    void About() { AboutContent(list); }
    void AboutContent(StackPanel target) {
        var row=Row();row.Margin=new Thickness(2,6,0,4);
        row.Children.Add(Brand(52));
        var title=new StackPanel{Margin=new Thickness(14,0,0,0)};
        title.Children.Add(Txt("StenBrowser "+Boot.CurrentVersion,18,Ink,700));
        title.Children.Add(Txt("Windows x64  ·  WebView2",12.5,Gray));
        row.Children.Add(title);
        target.Children.Add(row);
        try{Hint("Версия движка "+CoreWebView2Environment.GetAvailableBrowserVersionString(),target);}catch{}
        var updStatus=Txt("",12.5,Gray);updStatus.TextWrapping=TextWrapping.Wrap;updStatus.Margin=new Thickness(4,2,4,6);updStatus.Visibility=Vis.Collapsed;
        var checkBtn=Pill(Loc.T("update_check"),async()=>{
            updStatus.Visibility=Vis.Visible;
            updStatus.Text=Loc.T("update_checking");
            string res=await CheckForUpdatesAsync(true);
            if(res==null) updStatus.Text=string.Format(Loc.T("update_latest"),Boot.CurrentVersion);
            else if(res.StartsWith("ERR:") || res.StartsWith("HTTP ") || res=="Invalid version format") updStatus.Text=string.Format(Loc.T("update_error"),res);
            else updStatus.Text=string.Format(Loc.T("update_available"),res,Boot.CurrentVersion);
        });
        checkBtn.Margin=new Thickness(0,4,0,4);
        target.Children.Add(checkBtn);
        target.Children.Add(updStatus);
        Heading(Loc.T("menu"),target);
        Hint(
            "Ctrl+T   Новая вкладка\n"+
            "Ctrl+N   Новое окно\n"+
            "Ctrl+O   Открыть файл с компьютера\n"+
            "Ctrl+L   Адресная строка\n"+
            "Ctrl+W   Закрыть вкладку\n"+
            "Ctrl+Shift+T   Вернуть вкладку\n"+
            "Ctrl+Shift+N   Приватная вкладка\n"+
            "Ctrl+Shift+S   Два сайта рядом\n"+
            "Ctrl+Shift+A   Список вкладок\n"+
            "Ctrl+Shift+PageUp / PageDown   Переместить вкладку\n"+
            "Ctrl+D   Добавить закладку\n"+
            "Ctrl+Shift+B   Закладки (панель справа)\n"+
            "Ctrl+Shift+O   Показать/скрыть панель закладок\n"+
            "Ctrl+H   История\n"+
            "Ctrl+J   Загрузки\n"+
            "Ctrl+P   Печать\n"+
            "Ctrl+,   Настройки (отдельной вкладкой)\n"+
            "F11   Во весь экран\n"+
            "F12   Инструменты разработчика",target);
        Heading("Microsoft WebView2 SDK",target);
        Hint(Boot.Text("license"),target);Hint(Boot.Text("notice"),target);
    }
 }
}
