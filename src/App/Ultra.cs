using System.IO;
using System.Security.Cryptography;
using Serilog;

namespace LumaDesk;

public partial class Manager
{
    // Explicit one-shot launch. Use the same storage and renderer as the library UI.
    bool recording;
    async Task ApplyUltra(string path)
    {
        var output=Path.Combine(vm.Store.Root,"Logs","ultra-playback.jsonl");

        try{
            if(!Path.IsPathFullyQualified(path)||Storage.Kind(path)!="Video"||!File.Exists(path))
                throw new InvalidDataException("Choose a local video file.");
            var hash=await Task.Run(()=>{
                using var input=File.OpenRead(path);
                return Convert.ToHexString(SHA256.HashData(input));
            });
            var video=vm.State.Items.Find(item=>item.Kind=="Video"&&item.Hash==hash);
            if(video==null){
                var hashes=vm.State.Items.Select(w=>w.Hash).ToHashSet();
                video=await Task.Run(()=>vm.Store.Import(path,hashes))??throw new IOException("Import failed.");
                vm.State.Items.Insert(0,video);
            }
            if(video.Deleted)throw new InvalidOperationException("Restore the selected video from Trash first.");
            vm.Options.Quality="Ultra";
            vm.Options.Fps=60;
            vm.Options.Speed=1;
            vm.Options.Paused=false;
            vm.Options.Loop=true;
            vm.Options.BatteryFps=60;
            vm.Options.Adaptive=true;
            var assignment=vm.For(vm.Target);
            assignment.Quality="";
            assignment.Fps=0;
            await vm.Command(new(){["action"]="apply",["id"]=video.Id});
            Report? Current()=>vm.Engine.Reports.Values.FirstOrDefault(r=>r.ItemId==video.Id&&r.Ready);
            for(int i=0;i<180&&Current()==null&&!exiting;i++)await Task.Delay(150);
            if(exiting)return;
            if(Current() is not {SourceWidth:>0,SourceHeight:>0} first)
                throw new IOException("Video did not start. Check Performance.");
            vm.Options.PreferredWidth=first.SourceWidth;
            vm.Options.PreferredHeight=first.SourceHeight;
            vm.Save();
            // Collect a bounded diagnostic interval, then restore ordinary tray sampling.
            recording=true;
            await Task.Delay(3200);
            var rows=new List<object>();
            for(int i=0;i<18&&!exiting;i++){
                await Task.Delay(1000);
                if(Current() is not {} r||exiting)break;
                rows.Add(new {phase="Ultra",ms=Environment.TickCount64,report=r,usage});
            }
            File.WriteAllText(output,string.Join("\n",rows.Select(row=>Json.Pack(row)))+"\n");
        }catch(Exception ex){
            Log.Error(ex,"Ultra playback");
            File.WriteAllText(output,Json.Pack(new {error=ex.Message}));
        }finally{recording=false;}
    }
}
