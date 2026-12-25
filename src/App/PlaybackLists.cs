using System.Text.Json.Nodes;
using Microsoft.Win32;
namespace LumaDesk;

public partial class LibraryViewModel
{
    readonly Dictionary<string,Rule?> currentRules=[];
    DateTime nextCheck;
    void StopList(string target)
    {
        foreach(var p in State.Playlists.Where(p=>p.Target==target)){p.Target=null;p.Next=null;}
    }
    void Step(Playlist p,int direction=1)
    {
        if(p.Target==null)return;
        for(int i=0;i<p.Items.Count;i++){
            var entry=Rotation.Advance(p,DateTime.UtcNow,direction);
            if(entry==null)break;
            if(Find(entry.Id) is {} w){Apply(w,p.Target);return;}
        }
        p.Target=null;p.Next=null;
    }
    void StartList(Playlist p,string target)
    {
        StopList(target);
        p.Target=target;p.Index=-1;p.Bag.Clear();
        Step(p);
    }
    void Clock()
    {
        bool dirty=false;
        if(State.Schedules.Count>0 && DateTime.UtcNow>=nextCheck){
            nextCheck=DateTime.UtcNow.AddSeconds(10);
            bool light=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1) is not 0;
            foreach(var group in State.Schedules.GroupBy(r=>r.Target)){
                var rule=Rotation.Current(group,DateTime.Now,light);
                if(rule==null||currentRules.GetValueOrDefault(group.Key)==rule)continue;
                currentRules[group.Key]=rule;
                if(Find(rule.Id) is {} w){ StopList(group.Key);Apply(w,group.Key);dirty=true; }
                else if(State.Playlists.Find(x=>x.Id==rule.Id) is {} p){StartList(p,group.Key);dirty=true;}
            }
        }
        if(Policy.Reason==null)
            foreach(var p in State.Playlists.Where(x=>x.Target!=null&&x.Next<=DateTime.UtcNow)){
                Step(p); dirty=true;
            }
        if(dirty)Save();
    }
    void Lists(string action,JsonObject m)
    {
        var id=(string?)m["id"];
        var p=State.Playlists.Find(x=>x.Id==id);
        switch(action){
            case "playlist":
                var edit=Json.Read<Playlist>(m["value"]!.ToJsonString());
                if(p!=null){
                    p.Name=edit.Name;p.Items=edit.Items;p.Order=edit.Order;p.Repeat=edit.Repeat;
                    p.Bag.Clear();
                    if(p.Index>=p.Items.Count)p.Index=-1;
                }else {edit.Id=Json.Id();State.Playlists.Add(edit);}
                break;
            case "playList" when p!=null: StartList(p,Target);break;
            case "stopList" when p!=null: p.Target=null;p.Next=null;break;
            case "deleteList" when p!=null:
                State.Playlists.Remove(p);
                State.Schedules.RemoveAll(r=>r.Id==id);
                break;
            case "rules":
                State.Schedules=Json.Read<List<Rule>>(m["value"]!.ToJsonString());
                currentRules.Clear();nextCheck=DateTime.MinValue;break;
        }
        Save();
    }
}
