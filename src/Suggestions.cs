using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using static StenBrowser.UI;
using H=System.Windows.HorizontalAlignment;

namespace StenBrowser {
 partial class Browser {
    static readonly HttpClient SugClient=CreateSugClient();
    static HttpClient CreateSugClient() {
        var c=new HttpClient{Timeout=TimeSpan.FromSeconds(3)};
        try { c.DefaultRequestHeaders.UserAgent.ParseAdd("StenBrowser/2.0"); } catch {}
        return c;
    }

    readonly Popup suggestions=new Popup {AllowsTransparency=true,StaysOpen=true,Placement=PlacementMode.Bottom,VerticalOffset=-3};
    readonly List<(Button button,Action action)> matches=new List<(Button,Action)>();
    CancellationTokenSource sugCts;
    int sugVersion;
    int picked=-1;

    void CancelSuggestions() {
        sugVersion++;
        var old=sugCts;sugCts=null;
        if(old!=null) { try { old.Cancel(); old.Dispose(); } catch {} }
    }

    void HideMatches() {
        CancelSuggestions();
        suggestions.IsOpen=false;suggestions.PlacementTarget=null;suggestions.Child=null;matches.Clear();picked=-1;
    }

    void ConnectSearch(TextBox input,FrameworkElement anchor) {
        input.LostKeyboardFocus+=(s,e)=>{if(suggestions.PlacementTarget==anchor)HideMatches();};
        input.TextChanged+=(s,e)=>{
            if(!input.IsKeyboardFocused || current==null || (input==address&&!typing))return;
            FillMatches(input,anchor);
        };
        input.PreviewKeyDown+=(s,e)=>{
            if(!suggestions.IsOpen || suggestions.PlacementTarget!=anchor)return;
            if(e.Key==Key.Down || e.Key==Key.Up) {
                e.Handled=true;
                if(picked>=0 && picked<matches.Count)matches[picked].button.Background=Clear;
                picked=(picked+(e.Key==Key.Down?1:matches.Count))%(matches.Count+1);
                if(picked==matches.Count)picked=-1;
                if(picked>=0 && picked<matches.Count)matches[picked].button.Background=Light;
            } else if(e.Key==Key.Enter && picked>=0 && picked<matches.Count && Keyboard.Modifiers==ModifierKeys.None) {
                e.Handled=true;var action=matches[picked].action;HideMatches();action();
            }
        };
    }

    void FillMatches(TextBox input,FrameworkElement anchor) {
        HideMatches();
        if(!prefs.ShowSuggestions)return;
        string q=input.Text.Trim();
        if(q.Length==0 || q.Length>200 || anchor.ActualWidth<220 || !anchor.IsVisible)return;
        var owner=current;
        var stack=new StackPanel();
        var urls=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var texts=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int max=ActualHeight<660?4:6;
        bool Has(string s)=>s!=null && s.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;
        void Add(string icon,string title,string detail,string note,Action action) {
            var line=Columns(40,-1,0);Place(line,Ico(icon,17,Gray));
            var info=Place(line,new StackPanel{Margin=new Thickness(2,0,5,0)},1);
            info.Children.Add(Txt(title,13.5,Ink,600));
            if(!string.IsNullOrEmpty(detail)) info.Children.Add(Txt(detail,12,Gray));
            var tip=Place(line,Txt(note,11.5,Gray),2);tip.Margin=new Thickness(3,0,13,0);
            if(anchor.ActualWidth<450)tip.Visibility=Visibility.Collapsed;
            var button=Btn(line,string.IsNullOrEmpty(detail)?title:detail,()=>{HideMatches();action();},double.NaN,string.IsNullOrEmpty(detail)?42:50,10);
            button.HorizontalContentAlignment=H.Stretch;button.Focusable=false;
            matches.Add((button,action));stack.Children.Add(button);
        }

        var localUri=Addresses.LocalFile(q);
        if(localUri!=null) {
            var lp=Addresses.LocalPath(localUri)??q;
            Add("file",System.IO.Path.GetFileName(lp),lp,Loc.T("open_file"),()=>OpenLocalFile(lp,false,owner));
            urls.Add(localUri);
        }
        foreach(var t in tabs.Where(t=>t!=owner && t.Private==owner.Private && !t.IsHome && !t.IsSettings && (Has(t.Title)||Has(t.Url))).Take(max)) {
            Add(t.AllowLocal?"file":"tabs",t.Title,DisplayUrl(t),Loc.T("to_tab"),()=>Select(t));urls.Add(t.Url);
        }
        void Group(List<Link> source,string glyph,string name) {
            if(matches.Count>=max)return;
            foreach(var item in source) {
                if((Has(item.Name)||Has(item.Url)) && urls.Add(item.Url)) {
                    Add(glyph,item.Name,item.Url,name,()=>GoUser(owner,item.Url));
                    texts.Add(item.Name);
                    if(matches.Count>=max)break;
                }
            }
        }
        Group(prefs.Marks,"mark",Loc.T("bookmark"));Group(prefs.Pins,"home",Loc.T("shortcut"));
        if(!owner.Private)Group(prefs.History,"history",Loc.T("history_item"));

        Border ShowPopup(bool animate) {
            var panel=Box(stack,Surface,18,6);panel.Effect=Shadow(14,UI.IsDark?.45:.17,3);panel.Width=anchor.ActualWidth;
            panel.Margin=new Thickness(10,9,10,12);panel.BorderThickness=new Thickness(1);panel.BorderBrush=Quiet;
            suggestions.PlacementTarget=anchor;suggestions.HorizontalOffset=0;suggestions.VerticalOffset=3;
            suggestions.Child=panel;
            if(!suggestions.IsOpen) {
                suggestions.IsOpen=true;
                if(animate) UI.FadeIn(panel,140,-5);
            }
            return panel;
        }

        if(matches.Count>0) ShowPopup(true);

        // Debounced live online search suggestions (in both omnibox AND start-page search bar!)
        if(prefs.OnlineSuggestions && !owner.Private && q.Length>=2 && localUri==null && Addresses.Web(q)==null) {
            var cts=new CancellationTokenSource();
            sugCts=cts;
            int version=++sugVersion;
            int engine=prefs.Engine;
            string engineName=Addresses.Engines[engine];
            _=FetchOnlineSuggestionsAsync(q,engine,cts.Token).ContinueWith(task=>{
                if(task.IsCanceled || task.IsFaulted || task.Result==null || task.Result.Count==0)return;
                Dispatcher.BeginInvoke(new Action(()=>{
                    if(closing || version!=sugVersion || current!=owner || !input.IsKeyboardFocused)return;
                    if(input.Text.Trim()!=q)return;
                    bool hadMatches=matches.Count>0;
                    int added=0;
                    int cap=ActualHeight<660?4:5;
                    foreach(var s in task.Result) {
                        if(added>=cap)break;
                        string sug=(s??"").Trim();
                        if(sug.Length==0 || sug.Equals(q,StringComparison.OrdinalIgnoreCase) || !texts.Add(sug))continue;
                        if(added==0 && hadMatches) {
                            stack.Children.Add(new Border{Height=1,Background=Quiet,Margin=new Thickness(10,4,10,4)});
                        }
                        string target=sug;
                        Add("search",target,"",engineName,()=>{input.Text=target;GoUser(owner,target);});
                        added++;
                    }
                    if(added>0 && !suggestions.IsOpen) ShowPopup(true);
                }));
            });
        }
    }

    async Task<List<string>> FetchOnlineSuggestionsAsync(string query,int engine,CancellationToken ct) {
        try {
            await Task.Delay(180,ct).ConfigureAwait(false);
            string url=Addresses.SuggestUrl(engine,query);
            using(var resp=await SugClient.GetAsync(url,ct).ConfigureAwait(false)) {
                if(!resp.IsSuccessStatusCode) return null;
                string json=await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                var ser=new JavaScriptSerializer();
                var root=ser.DeserializeObject(json) as IEnumerable;
                if(root==null) return null;
                var parts=root.Cast<object>().ToList();
                if(parts.Count<2) return null;
                var items=parts[1] as IEnumerable;
                if(items==null) return null;
                var result=new List<string>();
                foreach(var it in items) {
                    if(it is string str && str.Length>0 && str.Length<=120) result.Add(str);
                    if(result.Count>=6) break;
                }
                return result;
            }
        } catch { return null; }
    }
 }
}
