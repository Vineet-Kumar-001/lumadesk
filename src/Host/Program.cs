using System.IO;
using Microsoft.Web.WebView2.Core;
using System.IO.Pipes;

namespace LumaDesk;

internal sealed partial class Player : IDisposable
{
    Desktop? surface;
    Form? preview;
    CoreWebView2Controller? controller;
    CoreWebView2 web=>controller!.CoreWebView2;
    Playback? config;
    string? failure;
    bool shown;
    bool paused;
    readonly CancellationTokenSource lifetime=new();
    readonly System.Windows.Forms.Timer mouse=new(){Interval=40};
    bool tracking;
    [STAThread]
    static void Main(string[] args)
    {
        if(args.Length!=1 || !Guid.TryParseExact(args[0],"N",out _)) return;
        ApplicationConfiguration.Initialize();
        using var player=new Player();
        using var loop=new ApplicationContext();
        using var dispatcher=new Control();
        dispatcher.CreateControl();
        dispatcher.BeginInvoke(async ()=>{try{await player.Run(args[0]);}catch(Exception){ }finally{loop.ExitThread();}});
        Application.Run(loop);
    }

    async Task Run(string name)
    {
        using var pipe=new NamedPipeClientStream(".",name,PipeDirection.InOut,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
        await pipe.ConnectAsync(8000);
        while(!lifetime.IsCancellationRequested)
        {
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            timeout.CancelAfter(30000);
            Report result;
            Request request=await Protocol.Read<Request>(pipe,timeout.Token);
            try {
                request.Validate();
                if(request.Command is "Shutdown" or "RemoveWallpaper") return;
                if(request.Config is {} c){
                    bool init=config==null;
                    bool change=!init&&(config!.Item.Id!=c.Item.Id||
                        (c.Item.Project!=null&&!System.Text.Json.Nodes.JsonNode.DeepEquals(c.Item.Project,config.Item.Project)));
                    if(!init)ResumeController();
                    config=c;
                    paused=c.Settings.Paused;
                    if(init) await Create(c);
                    else if(change)await Navigate(c);
                    else await Configure();
                }
                if(request.Command is "Pause" or "Resume"){
                    paused=request.Command=="Pause";
                    ResumeController();
                    await Configure();
                }
                result=await Status();
            } catch(Exception ex){ result=new("Error",Error:ex.Message); }
            await Protocol.Write(pipe,result,timeout.Token);
        }
    }

    async Task Create(Playback c)
    {
        nint handle;
        if(c.Preview)
        {
            preview=new Form {Text="Preview  ·  "+c.Item.Name,ClientSize=new(960,540),BackColor=Color.Black,StartPosition=FormStartPosition.CenterScreen};
            preview.FormClosed+=(_,_)=>lifetime.Cancel();
            preview.Show();
            handle=preview.Handle;
        }
        else {surface=new Desktop(c.Bounds);handle=surface.Handle;}
        var cache=Path.Combine(c.Root,"Cache",c.Item.Kind=="Web"?"Sandbox-"+c.Item.Id:"Player");
        var env=await CoreWebView2Environment.CreateAsync(null,cache,
            new CoreWebView2EnvironmentOptions("--force-color-profile=srgb --autoplay-policy=no-user-gesture-required --disable-backgrounding-occluded-windows --disable-renderer-backgrounding --disable-background-timer-throttling"));
        controller=await env.CreateCoreWebView2ControllerAsync(handle);
        mouse.Tick+=async (_,_)=>{
            if(tracking)return;
            tracking=true;
            try{await Pointer();}catch(Exception){mouse.Stop();}finally{tracking=false;}
        };
        controller.Bounds=preview?.ClientRectangle??new Rectangle(0,0,c.Bounds.Width,c.Bounds.Height);
        if(preview!=null)preview.Resize+=(_,_)=>controller.Bounds=preview.ClientRectangle;
        controller.IsVisible=true;
        var settings=web.Settings;
        settings.AreHostObjectsAllowed=false;
        settings.AreDevToolsEnabled=false;
        settings.AreDefaultContextMenusEnabled=false;
        settings.IsWebMessageEnabled=false;
        settings.IsStatusBarEnabled=false;
        settings.IsZoomControlEnabled=false;
        settings.AreDefaultScriptDialogsEnabled=false;
        settings.AreBrowserAcceleratorKeysEnabled=false;
        web.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
        web.DownloadStarting+=(_,e)=>e.Cancel=true;
        web.NewWindowRequested+=(_,e)=>e.Handled=true;
        web.LaunchingExternalUriScheme+=(_,e)=>e.Cancel=true;
        web.ProcessFailed+=(_,e)=>{
            if(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.GpuProcessExited) graphics=null;
            else failure="Renderer failed: "+e.ProcessFailedKind;
        };
        web.FrameNavigationStarting+=(_,e)=>e.Cancel=true;
        web.NavigationStarting+=(_,e)=>e.Cancel=e.Uri!=allowed;
        if(c.Item.Kind!="Web")await ObserveMedia();
        await Navigate(c);
    }
    string? allowed;
    async Task Navigate(Playback c)
    {
        shown=false;
        last=null; decoder=null; platform=null;
        allowed=await Prepare(web.Environment,c);
        TaskCompletionSource loaded=new(TaskCreationOptions.RunContinuationsAsynchronously);
        void Loaded(object? sender,CoreWebView2NavigationCompletedEventArgs e){
            if(e.IsSuccess) loaded.TrySetResult();
            else loaded.TrySetException(new IOException("Navigation failed. "+e.WebErrorStatus));
        }
        web.NavigationCompleted+=Loaded;
        try{
            web.Navigate(allowed);
            await loaded.Task.WaitAsync(TimeSpan.FromSeconds(12));
        }finally{web.NavigationCompleted-=Loaded;}
        if(c.Item.Kind!="Web"&&graphics==null)await GraphicsInfo();
        await Configure();
    }

    Task<string> Prepare(CoreWebView2Environment env, Playback c)
    {
        if(c.Item.Kind=="Web")return PrepareWeb(env,c);
        web.Settings.IsGeneralAutofillEnabled=false;
        web.SetVirtualHostNameToFolderMapping("player.invalid",Path.Combine(AppContext.BaseDirectory,"View","Player"),CoreWebView2HostResourceAccessKind.Deny);
        web.SetVirtualHostNameToFolderMapping("media.invalid",Path.Combine(c.Root,"Wallpapers"),CoreWebView2HostResourceAccessKind.Allow);
        return Task.FromResult("https://player.invalid/player.html");
    }
    async Task Configure()
    {
        var c=config!;
        web.IsMuted=c.Settings.Muted||paused;
        try{
            web.MemoryUsageTargetLevel=paused||c.Settings.Pressure>=2
                ?CoreWebView2MemoryUsageTargetLevel.Low:CoreWebView2MemoryUsageTargetLevel.Normal;
        }catch(Exception e) when(e is NotImplementedException or System.Runtime.InteropServices.COMException){}
        last=null;
        mouse.Enabled=!paused&&!c.Preview&&(c.Item.Kind=="Web"||c.Item.Effects.ContainsKey("parallax"));
        if(c.Item.Kind=="Web"){await WebSettings(c);return;}
        string data=Json.Pack(new {item=c.Item,settings=c.Settings,paused});
        await web.ExecuteScriptAsync($"window.configure({data})");
    }
    async Task<Report> Status()
    {
        if(failure!=null) return new("Failed",Error:failure);
        Report r;
        if(last!=null&&(suspended||last.StaticFrame||paused))r=last;
        else if(config!.Item.Kind=="Web") r=await WebReport();
        else r=Json.Read<Report>(await web.ExecuteScriptAsync("window.metrics()"));
        if(r.Error!=null)return r;
        if(r.Ready && !shown){
            surface?.Position(true);
            shown=true;
        }
        if(shown && surface!=null && !surface.Attached()) return new("Explorer layer lost",Error:"Reattach");
#if DEBUG
        if(shown && r.Ready && Environment.GetEnvironmentVariable("LUMADESK_TEST_ROOT")==config!.Root){
            string filename=Path.Combine(config.Root,"frame-"+config.Item.Id+".png");
            if(!File.Exists(filename)){
                using var png=File.Create(filename);
                await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,png);
            }
        }
#endif
        if(r.Ready)last=r;
        return await Complete(r);
    }
    public void Dispose()
    {
        mouse.Dispose();
        if(receiver!=null)receiver.DevToolsProtocolEventReceived-=OnProperties;
        controller?.Close();
        surface?.Dispose();
        preview?.Dispose();
        lifetime.Dispose();
    }
}
