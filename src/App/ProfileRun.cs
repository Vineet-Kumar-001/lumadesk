using System.Diagnostics;
using System.IO;
using System.Text.Json.Nodes;

namespace LumaDesk;

public partial class Manager
{
    // Only used by scripts/measure.ps1 against an isolated library.
    async void ProfileRun(string[] args)
    {
        profiling=true;
        string root=vm.Store.Root;
        string output=Path.Combine(root,"samples.jsonl");
        var elapsed=Stopwatch.StartNew();
        async Task Wait(Func<bool> predicate,int seconds=25)
        {
            var until=elapsed.Elapsed.TotalSeconds+seconds;
            while(!predicate()){
                if(elapsed.Elapsed.TotalSeconds>until)throw new TimeoutException(Json.Pack(vm.Engine.Reports));
                await Task.Delay(125);
            }
        }
        Report? Current()=>vm.Engine.Reports.Values.FirstOrDefault();
        string? selected=null;
        async Task Record(string phase,int seconds)
        {
            long until=elapsed.ElapsedMilliseconds+seconds*1000L;
            do{
                await Task.Delay(1000);
                var r=Current();
                if(r==null||!r.Ready||r.ItemId!=selected||r.Error!=null)throw new InvalidOperationException("Unexpected sample in "+phase+" "+Json.Pack(r));
                var sample=new {phase,ms=elapsed.ElapsedMilliseconds,report=r,usage};
                await File.AppendAllTextAsync(output,Json.Pack(sample)+"\n");
            }while(elapsed.ElapsedMilliseconds<until);
        }
        try{
            var input=Path.Combine(Path.GetDirectoryName(root)!,"perf-input");
            var mode=args[Array.IndexOf(args,"--profile")+1];
            if(mode=="ultra"){
                await ApplyUltra(Environment.GetEnvironmentVariable("LUMADESK_LOCAL_PROBE")!);
                var samples=File.ReadAllLines(Path.Combine(root,"Logs","ultra-playback.jsonl"));
                if(samples.Length<2||Current() is not {Ready:true,Quality:"Ultra",Target:60} report||
                    vm.Options.Speed!=1||vm.Options.PreferredWidth!=report.SourceWidth||vm.Options.PreferredHeight!=report.SourceHeight)
                    throw new IOException("Ultra failed: "+samples.FirstOrDefault());
                File.WriteAllLines(output,samples);
                File.WriteAllText(Path.Combine(root,"result.txt"),"complete");
                return;
            }
            vm.Options.Fps=60;
            vm.Options.BatteryFps=60;
            vm.Options.Quality="High";
            vm.Options.Adaptive=mode!="baseline"&&mode!="video";
            vm.Options.Muted=true;
            if(mode=="user"&&double.TryParse(Environment.GetEnvironmentVariable("LUMADESK_PROBE_SPEED"),System.Globalization.CultureInfo.InvariantCulture,out double speed))
                vm.Options.Speed=Math.Clamp(speed,.1,8);
            var plan=mode=="suite"?new[]{"Motion.mp4","Still.png","Loop.webp","HTML","WebGL","WebM.webm"}:
                mode=="user"?new[]{"Current"}:mode=="software"?new[]{"Fallback.mp4"}:new[]{"Motion.mp4"};
            foreach(string asset in plan){
                string path=asset=="Current"?Environment.GetEnvironmentVariable("LUMADESK_LOCAL_PROBE")!:Path.Combine(input,asset);
                await vm.Import([path]);
                var w=vm.State.Items.First();
                if(w.Name!=Path.GetFileNameWithoutExtension(asset)&&asset!="Current")throw new Exception("Fixture import failed: "+asset);
                if(asset=="Current"&&Environment.GetEnvironmentVariable("LUMADESK_PROBE_EFFECTS") is {} fx)
                    w.Effects=Json.Read<JsonObject>(fx);
                selected=w.Id;
                vm.Apply(w);
                await Wait(()=>Current() is {Ready:true} r&&r.ItemId==w.Id);
                await Task.Delay(3100);
                await Record(asset,mode=="soak"?300:mode=="dashboard"?2:asset=="Motion.mp4"?24:mode=="user"?15:10);
                if(mode=="dashboard"){await CheckDashboard();break;}
                if(mode=="suite"&&asset=="Motion.mp4"){
                    var time=Current()!.Time;
                    if(long.TryParse(Environment.GetEnvironmentVariable("LUMADESK_FULLSCREEN_PROBE"),out long hwnd)){
                        vm.TestWindow=(nint)hwnd;
                        await Wait(()=>Current()?.Status=="Paused");
                        await Record("Fullscreen",4);
                        vm.TestWindow=0;
                        await Wait(()=>Current()?.Status=="Attached"&&Current()?.Time!=time);
                        await Record("Resume",4);
                    }
                    vm.Policy.Sleeping=true;
                    await Wait(()=>Current()?.Adjustment=="Sleep"&&Current()?.Status=="Paused");
                    await Record("SleepFlag",3);
                    vm.Policy.Sleeping=false;
                    await Wait(()=>Current()?.Status=="Attached");
                    await Record("WakeFlag",3);
                    vm.Options.Fps=24;
                    await Wait(()=>Current()?.Target==24);
                    await Record("Limit24",6);
                    vm.Options.Fps=60;
                }
            }
            await File.WriteAllTextAsync(Path.Combine(root,"result.txt"),"complete");
        }catch(Exception ex){
            await File.WriteAllTextAsync(Path.Combine(root,"result.txt"),ex.ToString());
        }finally{Exit();}
    }
}
