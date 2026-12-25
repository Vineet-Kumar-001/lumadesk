using Microsoft.Web.WebView2.Core;
using System.Text.Json;

namespace LumaDesk;

internal sealed partial class Player
{
    CoreWebView2DevToolsProtocolEventReceiver? receiver;
    string? decoder, graphics;
    bool? platform;
    bool suspended,hidden;
    Report? last;
    int[] browserPids=[];
    long sampledPids;

    async Task ObserveMedia()
    {
        try{
            receiver=web.GetDevToolsProtocolEventReceiver("Media.playerPropertiesChanged");
            receiver.DevToolsProtocolEventReceived+=OnProperties;
            await web.CallDevToolsProtocolMethodAsync("Media.enable","{}");
        }catch(System.Runtime.InteropServices.COMException){ /* Optional DevTools domain. */ }
    }

    void OnProperties(object? sender,CoreWebView2DevToolsProtocolEventReceivedEventArgs e)
    {
        try{
            using var payload=JsonDocument.Parse(e.ParameterObjectAsJson);
            if(!payload.RootElement.TryGetProperty("properties",out var properties))return;
            foreach(var field in properties.EnumerateArray()){
                string value=field.GetProperty("value").ToString().Trim('"');
                switch(field.GetProperty("name").GetString()){
                    case "kVideoDecoderName" or "video_decoder": decoder=value;break;
                    case "kIsPlatformVideoDecoder" or "is_platform_video_decoder":
                        if(bool.TryParse(value,out bool flag))platform=flag;
                        break;
                }
            }
        }catch(JsonException){}
    }

    async Task GraphicsInfo()
    {
        string result=await web.ExecuteScriptAsync("""
            (()=>{
             const canvas=document.createElement('canvas')
             canvas.width=canvas.height=1
             const gl=canvas.getContext('webgl2')||canvas.getContext('webgl')
             if(!gl)return 'WebGL unavailable'
             const ext=gl.getExtension('WEBGL_debug_renderer_info')
             const name=gl.getParameter(ext?ext.UNMASKED_RENDERER_WEBGL:gl.RENDERER)
             gl.getExtension('WEBGL_lose_context')?.loseContext()
             return name
            })()
            """);
        if(result!="null")graphics=Json.Read<string>(result);
    }

    async Task<Report> WebReport()
    {
        string value=await web.ExecuteScriptAsync("window.lumaMetrics?.()");
        if(value!="null"){
            try{
                var m=Json.Read<WebMetrics>(value);
                return new Report("Loaded",m.Fps,true){Backend=m.Backend,Graphics=m.Graphics,
                    FrameMs=m.FrameMs,P95Ms=m.P95Ms,Frames=m.Frames,Elapsed=m.Elapsed};
            } catch(JsonException){}
        }
        return new Report("Loaded",Ready:true){Backend="WebView2 · HTML"};
    }
    record WebMetrics(double? Fps,double? FrameMs,double? P95Ms,long? Frames,double? Elapsed,string? Backend,string? Graphics);

    void ResumeController()
    {
        if(!hidden)return;
        if(web.IsSuspended) web.Resume();
        suspended=false;
        controller!.IsVisible=true;
        hidden=false;
    }
    async Task<Report> Complete(Report r)
    {
        var c=config!;
        if(shown&&paused&&c.Settings.Suspend&&!hidden){
            controller!.IsVisible=false;
            hidden=true;
            try{suspended=await web.TrySuspendAsync().WaitAsync(TimeSpan.FromSeconds(2));}
            catch(Exception ex) when(ex is TimeoutException or System.Runtime.InteropServices.COMException){suspended=false;}
        }
        long now=Environment.TickCount64;
        if(browserPids.Length==0||now-sampledPids>5000){
            sampledPids=now;
            try{browserPids=web.Environment.GetProcessInfos().Select(i=>i.ProcessId).Distinct().ToArray();}
            catch(System.Runtime.InteropServices.COMException){browserPids=[];}
        }
        return r with {
            Window=surface?.Handle.ToInt64()??0,
            Status=shown?(paused?"Paused":preview!=null?"Preview":"Attached"):"Loading",
            Suspended=suspended, Fps=paused?0:r.Fps,FrameMs=paused?null:r.FrameMs,
            Graphics=r.Graphics??graphics,Decoder=decoder,PlatformDecoder=platform,
            OutputWidth=controller!.Bounds.Width,OutputHeight=controller.Bounds.Height,
            BrowserPids=browserPids,Target=c.Settings.Fps,Quality=c.Settings.Quality,
            Adjustment=c.Settings.Adjustment
        };
    }
}
