using System.IO;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;

namespace LumaDesk;

public partial class Manager
{
    // Use the manager's unshown HWND. No activation, synthetic input or desktop capture.
    async Task CheckDashboard()
    {
        var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(vm.Store.Root,"Cache","MonitorTest"));
        var control=await env.CreateCoreWebView2ControllerAsync(new WindowInteropHelper(this).Handle);
        try{
            control.Bounds=new System.Drawing.Rectangle(0,0,2240,1600);
            control.IsVisible=true;
            var web=control.CoreWebView2;
            web.SetVirtualHostNameToFolderMapping("ui.invalid",Assets,CoreWebView2HostResourceAccessKind.Deny);
            web.SetVirtualHostNameToFolderMapping("media.invalid",vm.Store.Media,CoreWebView2HostResourceAccessKind.Allow);
            web.SetVirtualHostNameToFolderMapping("thumb.invalid",Path.Combine(vm.Store.Root,"Thumbnails"),CoreWebView2HostResourceAccessKind.Allow);
            TaskCompletionSource loaded=new(TaskCreationOptions.RunContinuationsAsynchronously);
            web.NavigationCompleted+=(_,e)=>loaded.TrySetResult();
            web.Navigate("https://ui.invalid/index.html");
            await loaded.Task.WaitAsync(TimeSpan.FromSeconds(15));
            web.PostWebMessageAsJson(Json.Pack(new {state=vm.State,extra=new {displays=vm.Displays,root=vm.Store.Root}}));
            await Task.Delay(500);
            var pages=await web.ExecuteScriptAsync("nav.map(p=>{go(p);return [p,document.querySelector('main').childElementCount]})");
            File.WriteAllText(Path.Combine(vm.Store.Root,"pages.json"),pages);
            await web.ExecuteScriptAsync("go('Performance')");
            for(int i=0;i<3;i++){
                web.PostWebMessageAsJson(Json.Pack(new {reports=vm.Engine.Reports,usage}));
                await Task.Delay(600);
            }
            string result=await web.ExecuteScriptAsync("""
                nav.length===8 && !window.lastError && document.querySelectorAll('#perf tbody tr').length===4 &&
                !!document.querySelector('#perf .cadence') && !/undefined|NaN/.test(document.querySelector('#perf').innerText)
                && document.querySelector('#perf').innerText.includes(String(Object.values(reports)[0].outputWidth))
                """);
            string content=await web.ExecuteScriptAsync("[window.lastError,document.querySelector('main').innerText]");
            File.WriteAllText(Path.Combine(vm.Store.Root,"dashboard.json"),content);
            if(result!="true")throw new Exception("Dashboard failed "+content);
            using var file=File.Create(Path.Combine(vm.Store.Root,"dashboard.png"));
            await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,file);
        }finally{control.Close();}
    }
}
