using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using Serilog;

namespace LumaDesk;

public record HostKey(string? Sandbox,Area Area,bool Preview);

public sealed class Client : IDisposable
{
    readonly NamedPipeServerStream pipe;
    readonly Process process;
    readonly HostKey key;
    Playback? previous;
    Report? recent;
    long nextPoll;
    public bool Exited => process.HasExited;
    public int Pid=>process.Id;
    public Client(HostKey key)
    {
        this.key=key;
        string name=Json.Id();
        pipe=new(name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
        try {
            process=Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"LumaDesk.Host.exe"),name){
                UseShellExecute=false
            })??throw new IOException("Renderer did not start.");
        } catch {pipe.Dispose();throw;}
    }
    public bool Matches(HostKey expected)=>key==expected && !Exited;
    public async Task<Report> Poll(Playback c,bool collect)
    {
        bool unchanged=previous==c;
        if(unchanged&&recent!=null&&Environment.TickCount64<nextPoll&&(!collect||recent.StaticFrame||recent.Suspended||c.Settings.Paused))return recent;
        using var timeout=new CancellationTokenSource(previous==null?24000:6500);
        if(!pipe.IsConnected)await pipe.WaitForConnectionAsync(timeout.Token);
        var cmd=unchanged?new Request("GetMetrics"):new Request("ApplyWallpaper",c);
        cmd.Validate();
        await Protocol.Write(pipe,cmd,timeout.Token);
        var result=await Protocol.Read<Report>(pipe,timeout.Token);
        previous=c;recent=result;
        nextPoll=Environment.TickCount64+(!result.Ready?0:result.StaticFrame||result.Suspended||c.Settings.Paused?7000:collect?0:3000);
        return result;
    }
    public void Dispose()
    {
        try{
            if(pipe.IsConnected) {
                using var limit=new CancellationTokenSource(250);
                Protocol.Write(pipe,new Request("Shutdown"),limit.Token).GetAwaiter().GetResult();
            }
        } catch {}
        pipe.Dispose();
        _=Task.Run(()=>{
            try { if(!process.WaitForExit(3000)) process.Kill(); } catch {}
            finally {process.Dispose();}
        });
    }
}

public sealed class Supervisor : IDisposable
{
    readonly Dictionary<string,Client> hosts=[];
    readonly Dictionary<string,DateTime> cooldown=[];
    public Dictionary<string,Report> Reports {get;}=[];
    public IEnumerable<int> Pids=>hosts.Values.Select(c=>c.Pid);
    bool polling,stopped;
    public bool CollectMetrics {get;set;}
    public void Retry()=>cooldown.Clear();
    public async Task Tick(Dictionary<string,Playback> desired)
    {
        if(polling||stopped)return;
        polling=true;
        try {
            foreach(var key in hosts.Keys.Concat(Reports.Keys).Distinct().Except(desired.Keys).ToArray()){
                Drop(key);Reports.Remove(key);cooldown.Remove(key);
            }
            await Task.WhenAll(desired.Select(pair=>Update(pair.Key,pair.Value)));
        }
        finally {polling=false;}
    }
    void Drop(string key){if(hosts.Remove(key,out var host)) host.Dispose();}
    async Task Update(string key, Playback c)
    {
        if(cooldown.GetValueOrDefault(key)>DateTime.UtcNow) return;
        HostKey signature=new(c.Item.Kind=="Web"||c.Preview?c.Item.Id:null,c.Bounds,c.Preview);
        try {
            if(!hosts.TryGetValue(key,out var client)||!client.Matches(signature)){
                Drop(key);
                Reports[key]=new("Starting");
                hosts[key]=client=new Client(signature);
            }
            var report=await client.Poll(c,CollectMetrics);
            if(stopped)return;
            Reports[key]=report with {ItemId=c.Item.Id};
            if(report.Error!=null)throw new InvalidOperationException(report.Error);
        }
        catch(Exception e){
            if(stopped)return;
            Drop(key);
            Log.Warning(e,"Renderer {Monitor}",key);
            Reports[key]=new("Unavailable",Error:e.Message);
            cooldown[key]=DateTime.UtcNow.AddSeconds(e.Message=="Reattach"?1:10);
        }
    }
    public bool PreviewClosed=>hosts.TryGetValue("preview",out var c) && c.Exited;
    public void Dispose(){
        stopped=true;
        foreach(var host in hosts.Values) host.Dispose();
        hosts.Clear();
    }
}

public partial class LibraryViewModel
{
    public Supervisor Engine {get;}=new();
    public string? Preview;
    Wallpaper? draft;
    public Preferences Options=>State.Settings;
    public string Target=>Options.Mode=="individual"?Options.Target:Options.Mode;
    public Wallpaper? Find(string? id)=>State.Items.Find(i=>i.Id==id&&!i.Deleted);
    public Assignment For(string target)
    {
        if(!State.Assignments.TryGetValue(target,out var assignment))
            State.Assignments[target]=assignment=new();
        return assignment;
    }
    public void Apply(Wallpaper? w,string? target=null)
    {
        target??=Target;
        if(w!=null)w.Used=DateTime.UtcNow;
        var a=For(target);
        a.Id=w?.Id;
        a.Disabled=false;
        Engine.Retry();
    }
    public void Quick(string action)
    {
        if(action is "next" or "previous" && State.Playlists.Find(p=>p.Target==Target) is {} current){
            Step(current,action=="next"?1:-1); Save(); return;
        }
        if(action is "stop" or "random")StopList(Target);
        var list=State.Items.Where(i=>!i.Deleted && i.Kind!="Audio").ToList();
        int index=list.FindIndex(x=>x.Id==For(Target).Id);
        switch(action){
            case "pause": Options.Paused=true;break;
            case "resume":Options.Paused=false;break;
            case "mute":Options.Muted=!Options.Muted;break;
            case "stop":Apply(null);break;
            case "random" when list.Count>0: Apply(list[Random.Shared.Next(list.Count)]);break;
            case "next" or "previous" when list.Count>0:
                Apply(list[(index+(action=="next"?1:-1)+list.Count)%list.Count]);break;
            default:return;
        }
        Save();
    }
    public nint TestWindow;
    bool ForbidPreview=>Policy.Reason is "Fullscreen" or "Sleep" or "Locked" or "Display off"||Options.Adaptive&&Adaptive.MemoryPressure;
    public async Task Tick()
    {
        Policy.Check(Options,TestWindow);
        Clock();
        if(Engine.PreviewClosed)Preview=null;
        var desired=Targets();
        if(!ForbidPreview&&Find(Preview) is {} item)
            desired["preview"]=new(Store.Root,draft??item,new(0,0,960,540),Options with {Paused=false},true);
        await Engine.Tick(desired);

    }


    Task EngineCommand(string action,System.Text.Json.Nodes.JsonObject msg,Wallpaper? w)
    {
        switch(action){
            case "playlist" or "playList" or "stopList" or "deleteList" or "rules": Lists(action,msg); break;
            case "display": SetDisplay(msg);break;
            case "apply" when w!=null: StopList(Target);Apply(w);Save("Requested desktop attachment"); break;
            case "effects" when w!=null: State.Items[State.Items.IndexOf(w)]=w with {Effects=msg["value"]!.DeepClone().AsObject()};Preview=null;Save("Saved properties");break;
            case "previewFx" when w!=null:
                draft=w with {Effects=msg["value"]!.DeepClone().AsObject()};Preview=w.Id;Engine.Retry();break;
            case "preview":draft=null;Preview=w?.Id;Engine.Retry();break;
            default:Quick(action);break;
        }
        return Task.CompletedTask;
    }
}
