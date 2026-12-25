#if DEBUG
using System.IO;
using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using System.Drawing;
using System.Runtime.InteropServices;

namespace LumaDesk;

public partial class Manager
{
    [DllImport("user32")] static extern nint WindowFromPoint(Point p);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetClassName(nint w,System.Text.StringBuilder b,int len);
    async void Smoke()
    {
        var dir=vm.Store.Root;
        var watch=Stopwatch.StartNew();
        void Note(string m)=>File.AppendAllText(Path.Combine(dir,"test.txt"),$"{watch.ElapsedMilliseconds} {m}\n");
        async Task Wait(Func<bool> ready,int loops=150){
            while(!ready()){
                if(--loops==0)throw new TimeoutException(Json.Pack(vm.Engine.Reports));
                await Task.Delay(200);
            }
        }
        try{
            await Wait(()=>view?.CoreWebView2!=null);
            await Task.Delay(3500);
            var web=view!.CoreWebView2;
            Note(await web.ExecuteScriptAsync("[typeof state,typeof nav,typeof post,typeof chrome,window.lastError]"));
            Note(await web.ExecuteScriptAsync("document.body.innerText.substring(0,500)"));
            using(var img=File.Create(Path.Combine(dir,"manager.png")))await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,img);
            Note("Displays "+Json.Pack(vm.Displays));
            Note("System GPU "+await web.ExecuteScriptAsync("usage?.gpu"));
            Note(await web.ExecuteScriptAsync("nav.map(p=>{go(p);return [p,document.querySelector('main').childElementCount]})"));
            Note(await web.ExecuteScriptAsync("go('Wallpaper Studio');handlers.addLayer(null,'Shape');handlers.addLayer(null,'Particles');handlers.key();handlers.saveScene();'saved'"));
            await Wait(()=>vm.State.Items.Any(x=>x.Kind=="Project"));
            await Task.Delay(400);
            Note("Studio "+await web.ExecuteScriptAsync("[projectId,project.layers.length,window.lastError]"));
            Close();
            Note("Manager closed");
            var reopened=new Storage(dir).Load().Items.First(w=>w.Kind=="Project");
            if(reopened.Project?["layers"]?.AsArray().Count!=2)throw new Exception("Studio persistence failed");
            Note("Studio database round trip passed");
            vm.Options.Fullscreen=false;
            vm.Apply(vm.State.Items.First(i=>i.Kind=="Project"));
            await Wait(()=>vm.Engine.Reports.Values.Any(x=>x.Ready));
            Note("Studio host "+Json.Pack(vm.Engine.Reports));
            var fx=vm.State.Items.First(i=>i.Kind=="Image") with { Id=Json.Id(),Name="Effects probe" };
            Directory.CreateDirectory(vm.Store.Folder(fx.Id));
            File.Copy(Path.Combine(vm.Store.Folder(vm.State.Items.First(i=>i.Kind=="Image").Id),fx.Entry),Path.Combine(vm.Store.Folder(fx.Id),fx.Entry));
            fx.Effects["grayscale"]=100;
            vm.State.Items.Add(fx);vm.Apply(fx);
            await Wait(()=>vm.Engine.Reports.Values.Any(r=>r.Ready&&r.ItemId==fx.Id));
            using(var frame=new Bitmap(Path.Combine(dir,"frame-"+fx.Id+".png"))){
                var colors=new HashSet<int>();
                for(int y=30;y<frame.Height;y+=73){
                    var c=frame.GetPixel(frame.Width/2,y);
                    if(Math.Abs(c.R-c.G)+Math.Abs(c.G-c.B)>3)throw new Exception("Grayscale test failed");
                    colors.Add(c.ToArgb());
                }
                if(colors.Count<4)throw new Exception("Effects frame blank");
                Note($"Grayscale render {colors.Count} sampled levels");
            }
            foreach(var file in Directory.GetFileSystemEntries(dir+"-input").Order())
            {
                int before=vm.State.Items.Count;
                await vm.Import([file]);
                if(vm.State.Items.Count==before)throw new Exception("Import failed");
                var item=vm.State.Items.First();

                vm.Apply(item);vm.Save();
                Note("Requested "+item.Name);
                await Wait(()=>vm.Engine.Reports.Values.Any(r=>r.Ready && r.ItemId==item.Id));
                await Task.Delay(1200);
                var r=vm.Engine.Reports.Values.First();
                Note(Json.Pack(r));
                var filePath=Path.Combine(dir,"frame-"+item.Id+".png");
                await Wait(()=>File.Exists(filePath));
                Color center;
                using(var frame=new Bitmap(filePath)){
                    var colors=new HashSet<int>();
                    for(int y=10;y<frame.Height;y+=67)for(int x=10;x<frame.Width;x+=73)colors.Add(frame.GetPixel(x,y).ToArgb());
                    center=frame.GetPixel(frame.Width/2,frame.Height/2);
                    Note($"{item.Kind} frame {frame.Width}x{frame.Height} center {center} sampled colors {colors.Count}");
                    if((item.Name=="Marker"||item.Kind=="Web")&&!(center.G>150 && center.G<190 && center.B>125 && center.B<165 && center.R<95 && colors.Count==1))throw new Exception("Marker mismatch");
                    if(item.Kind=="Model" && colors.Count<2)throw new Exception("Blank model");
                    if(item.Kind is "Animation" or "Video" && colors.Count<3)throw new Exception("Blank media frame");
                }
                if(item.Name=="Marker"){
                    var b=Screen.PrimaryScreen!.Bounds;
                    using var sample=new Bitmap(b.Width,b.Height);
                    using(var g=Graphics.FromImage(sample))g.CopyFromScreen(b.Location,Point.Empty,b.Size);
                    int hits=0,total=0,visible=0;
                    string hitClass="";
                    for(int y=10;y<b.Height-105;y+=35)for(int x=10;x<b.Width;x+=35){
                        total++;
                        var cls=new System.Text.StringBuilder(128);
                        GetClassName(WindowFromPoint(new Point(b.Left+x,b.Top+y)),cls,128);
                        if(cls.ToString()=="SysListView32")visible++;
                        var color=sample.GetPixel(x,y);
                        if(Math.Abs(color.R-center.R)+Math.Abs(color.G-center.G)+Math.Abs(color.B-center.B)<12){
                            hits++;
                            var s=new System.Text.StringBuilder(128);
                            GetClassName(WindowFromPoint(new Point(b.Left+x,b.Top+y)),s,128);
                            hitClass=s.ToString();
                        }
                    }
                    Note($"Desktop marker pixels {hits}/{total}, hit test {hitClass}, uncovered icon view {visible}");
                    Note(await CompositionProbe.Sample(center));
                    Note(CompositionProbe.HitTest());
                    var pid=vm.Engine.Pids.First();
                    using(var host=Process.GetProcessById(pid))host.Kill();
                    await Wait(()=>vm.Engine.Reports.Values.Any(r2=>r2.Ready&&r2.Window!=r.Window));
                    Note("Recovered after host crash");
                }
                if(item.Kind=="Video"){
                    vm.Quick("pause");
                    await Wait(()=>vm.Engine.Reports.Values.First().Status=="Paused");
                    double? t=vm.Engine.Reports.Values.First().Time;
                    await Task.Delay(1800);
                    Note($"Pause {t} -> {vm.Engine.Reports.Values.First().Time}");
                    vm.Quick("resume");
                    await Wait(()=>vm.Engine.Reports.Values.First().Status=="Attached");
                    await Task.Delay(1800);Note("Resumed "+Json.Pack(vm.Engine.Reports.Values.First()));
                }
            }
            var rotation=new Playlist {Items=[new(vm.State.Items.First(w=>w.Name=="Marker").Id,5),new(reopened.Id,5)]};
            vm.State.Playlists.Add(rotation);
            await vm.Command(new System.Text.Json.Nodes.JsonObject {["action"]="playList",["id"]=rotation.Id});
            await Wait(()=>rotation.Index==1);
            if(vm.For(vm.Target).Id!=reopened.Id)throw new Exception("Wrong playlist target");
            Note("Timed playlist switched");
            rotation.Target=null;
            var scheduled=vm.State.Items.First(w=>w.Name=="Marker");
            await vm.Command(Json.Read<System.Text.Json.Nodes.JsonObject>(Json.Pack(new {action="rules",value=new[]{new Rule("00:00",vm.Target,scheduled.Id)}})));
            await Wait(()=>vm.For(vm.Target).Id==scheduled.Id);
            Note("Clock rule switched");
            var restored=new Storage(dir).Load();
            if(restored.Assignments[vm.Target].Id!=scheduled.Id)throw new Exception("Lost assignment");
            Note("Scheduled assignment restored from SQLite");
        }catch(Exception ex){Note("FAIL "+ex);}
        finally{Note("Finished");Exit();}
    }
}
#endif
