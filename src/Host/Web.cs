using Microsoft.Web.WebView2.Core;
using System.IO;

namespace LumaDesk;

internal sealed partial class Player
{
    const string WebOrigin="https://project.invalid/";
    const string Policy="default-src 'none'; base-uri 'none'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; "+
        "img-src 'self' blob: data:; font-src 'self' data:; media-src 'self' blob: data:; connect-src 'self' blob: data:; "+
        "form-action 'none'; object-src 'none'; frame-src 'none'; worker-src 'none'; frame-ancestors 'none'";
    async Task<string> PrepareWeb(CoreWebView2Environment env,Playback c)
    {
        web.Settings.IsGeneralAutofillEnabled=false;
        web.Settings.IsPasswordAutosaveEnabled=false;
        string folder=Path.Combine(c.Root,"Wallpapers",c.Item.Id);
        string url=WebOrigin+Uri.EscapeDataString(c.Item.Entry);
        web.SetVirtualHostNameToFolderMapping("project.invalid",folder,CoreWebView2HostResourceAccessKind.Deny);
        web.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All,CoreWebView2WebResourceRequestSourceKinds.All);
        web.WebResourceRequested+=(_,e)=>{
            var req=e.Request;
            if(req.Method=="GET" && req.Uri.StartsWith(WebOrigin,StringComparison.Ordinal))
            {
                if(req.Uri==url) {
                    e.Response=env.CreateWebResourceResponse(new MemoryStream(File.ReadAllBytes(Path.Combine(folder,c.Item.Entry))),200,"OK",
                        "Content-Type: text/html; charset=utf-8\r\nContent-Security-Policy: "+Policy+"\r\nX-DNS-Prefetch-Control: off\r\nCache-Control: no-store");
                }
                return;
            }
            e.Response=env.CreateWebResourceResponse(null,403,"Offline","Content-Type: text/plain");
        };
        await web.AddScriptToExecuteOnDocumentCreatedAsync("""
            (()=>{
              for(const key of ['RTCPeerConnection','webkitRTCPeerConnection','WebTransport'])
                Object.defineProperty(window,key,{value:undefined,configurable:false});
              let renderer=null,kind='HTML · rAF callbacks'
              const orig=HTMLCanvasElement.prototype.getContext
              HTMLCanvasElement.prototype.getContext=function(...params){
                const ctx=orig.apply(this,params)
                if(ctx&&String(params[0]).startsWith('webgl')&&!renderer){
                  const ext=ctx.getExtension('WEBGL_debug_renderer_info')
                  renderer=ctx.getParameter(ext?ext.UNMASKED_RENDERER_WEBGL:ctx.RENDERER)
                  kind=params[0]+' · rAF callbacks'
                }
                return ctx
              }
              const raf=window.requestAnimationFrame.bind(window)
              const queue=new Map()
              let fps=60,paused=false,active=false,next=0,id=0,last=null,first=null,total=0
              const gaps=[]
              function tick(t){
                active=false
                if(paused||!queue.size)return
                const step=1000/fps
                if(t+.6>=next){
                  if(!next||t-next>step*4)next=t
                  next+=step*Math.max(1,Math.floor((t+.6-next)/step)+1)
                  if(last!==null){
                    gaps.push(t-last);if(gaps.length>240)gaps.shift()
                    total++
                  }else first=t
                  last=t
                  const tasks=Array.from(queue.keys())
                  for(const key of tasks){
                    const fn=queue.get(key);queue.delete(key)
                    if(fn)try{fn(t)}catch(e){console.error(e)}
                  }
                }
                schedule()
              }
              function schedule(){if(!paused&&!active&&queue.size){active=true;raf(tick)}}
              window.requestAnimationFrame=fn=>{queue.set(++id,fn);schedule();return id}
              window.cancelAnimationFrame=id=>queue.delete(id)
              window.lumaMetrics=()=>{
                const ms=gaps.length&&performance.now()-last<1500?gaps.reduce((x,y)=>x+y,0)/gaps.length:null
                return {fps:ms?1000/ms:null,frameMs:ms,frames:total,elapsed:last==null?0:last-first,
                 p95Ms:gaps.length?gaps.slice().sort((a,b)=>a-b)[Math.ceil(gaps.length*.95)-1]:null,backend:kind,graphics:renderer}
              }
              window.lumaConfigure=data=>{
                if(paused!==data.paused||fps!==data.fps){last=first=null;gaps.length=0;total=next=0}
                paused=data.paused;fps=data.fps;schedule();
                window.luma=data;
                for(const m of document.querySelectorAll('audio,video')){
                  m.volume=data.volume/100;
                  if(paused&&!m.paused){m.dataset.lumaPlay='1';m.pause()}
                  else if(!paused&&m.dataset.lumaPlay){delete m.dataset.lumaPlay;m.play().catch(()=>{})}
                }
                for(const anim of document.getAnimations()){
                  if(paused&&anim.playState==='running'){anim.luma=true;anim.pause()}
                  else if(!paused&&anim.luma){anim.luma=false;anim.play()}
                }
                window.dispatchEvent(new CustomEvent('lumachange',{detail:data}))
              }
            })()
            """);
        return url;
    }
    async Task WebSettings(Playback c)
    {
        controller!.IsVisible=true;
        var data=Json.Pack(new {paused,c.Settings.Fps,c.Settings.Volume,c.Settings.Speed,c.Settings.Pressure,c.Settings.Quality,c.Settings.EffectQuality,properties=c.Item.Effects});
        await web.ExecuteScriptAsync($"window.lumaConfigure({data})");
        if(paused){
            await web.CallDevToolsProtocolMethodAsync("Animation.enable","{}");
            await web.CallDevToolsProtocolMethodAsync("Animation.setPlaybackRate","{\"playbackRate\":0}");
        }else{
            await web.CallDevToolsProtocolMethodAsync("Animation.setPlaybackRate","{\"playbackRate\":1}");
        }
    }
    Point? pointer;
    async Task Pointer()
    {
        if(paused || config!.Preview)return;
        var pos=Cursor.Position;
        if(pointer==pos)return;
        pointer=pos;
        var b=config.Bounds;
        if(pos.X<b.X||pos.Y<b.Y||pos.X>=b.X+b.Width||pos.Y>=b.Y+b.Height)return;
        var x=(pos.X-b.X)/(double)b.Width;
        var y=(pos.Y-b.Y)/(double)b.Height;
        string js=FormattableString.Invariant($"window.dispatchEvent(new MouseEvent('mousemove',{{clientX:innerWidth*{x},clientY:innerHeight*{y}}}))");
        await web.ExecuteScriptAsync(js);
    }
}
