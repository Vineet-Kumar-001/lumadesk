using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
using Serilog;
using System.Text.Json.Nodes;
using Application=System.Windows.Application;
using MessageBox=System.Windows.MessageBox;

namespace LumaDesk;

public partial class Manager : Window
{
    readonly LibraryViewModel vm;
    WebView2? view;
    public static string Assets => System.IO.Path.Combine(AppContext.BaseDirectory,"View");

    [STAThread]
    public static int Main(string[] args)
    {
        bool test=args.Contains("--profile")&&Environment.GetEnvironmentVariable("LUMADESK_TEST_ROOT")!=null;
        using var mutex=new Mutex(true,"Local\\LumaDesk.Manager."+Environment.UserName+(test?".Profile":""),out bool first);
        if(!first){ if(!test)Wake(); return 0; }
        string root;
        try{
            root=DataLocation.Root();DataLocation.ClearAtStartup(root);
        }
        catch(Exception ex){MessageBox.Show(ex.Message,"LumaDesk");return 1;}
        Log.Logger=new LoggerConfiguration().WriteTo.File(System.IO.Path.Combine(root,"Logs","app-.log"),rollingInterval:RollingInterval.Day,retainedFileCountLimit:7).CreateLogger();
        try
        {
            var app=new Application();
            var manager=new Manager(new(new Storage(root)));
            app.MainWindow=manager;
            manager.Start(args);
            return app.Run();
        }
        catch(Exception ex){ Log.Fatal(ex,"Startup failed"); MessageBox.Show(ex.Message,"LumaDesk"); return 1; }
        finally { Log.CloseAndFlush(); }
    }

    Manager(LibraryViewModel model)
    {
        DataContext=vm=model;
        Title="LumaDesk";
        Width=Math.Min(1240,SystemParameters.WorkArea.Width*.92);
        Height=Math.Min(820,SystemParameters.WorkArea.Height*.93);
        MinWidth=800; MinHeight=500;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(14,15,21));
        vm.Send=Send;
        StateChanged+=(_,_)=>UpdateViewPower();
        Closed+=(_,_)=> ReleaseView();
    }

    bool loaded;
    async void UpdateViewPower()
    {
        var browser=view?.CoreWebView2;
        if(browser==null)return;
        try{
            bool minimized=WindowState==WindowState.Minimized;
            if(!minimized&&browser.IsSuspended)browser.Resume();
            browser.MemoryUsageTargetLevel=minimized?CoreWebView2MemoryUsageTargetLevel.Low:CoreWebView2MemoryUsageTargetLevel.Normal;
            if(minimized){
                await browser.TrySuspendAsync();
                if(view?.CoreWebView2==browser&&WindowState!=WindowState.Minimized&&browser.IsSuspended)browser.Resume();
            }
        }catch(Exception e) when(e is NotImplementedException or InvalidOperationException or System.Runtime.InteropServices.COMException){ }
    }
    int[] ManagerBrowsers(){
        try{return view?.CoreWebView2?.Environment.GetProcessInfos().Select(p=>p.ProcessId).ToArray()??[];}
        catch(System.Runtime.InteropServices.COMException){return [];}
    }
    public void Send(object message) { if(loaded)view?.CoreWebView2?.PostWebMessageAsJson(Json.Pack(message)); }
    void ReleaseView(){ loaded=false;Content=null; view?.Dispose(); view=null; }
    async void OpenView()
    {
        Show();
        WindowState=WindowState.Normal;
        Activate();
        if(view!=null) return;
        var current=view=new WebView2 { AllowExternalDrop=true, DefaultBackgroundColor=System.Drawing.Color.FromArgb(14,15,21) };
        Content=current;
        try
        {
            var env=await CoreWebView2Environment.CreateAsync(null,System.IO.Path.Combine(vm.Store.Root,"Cache","Management"));
            if(current!=view) return;
            await current.EnsureCoreWebView2Async(env);
            if(current!=view) return;
            var web=current.CoreWebView2;
            web.Settings.AreDefaultContextMenusEnabled=false;
            web.Settings.AreDevToolsEnabled=false;
            web.Settings.AreHostObjectsAllowed=false;
            web.Settings.IsStatusBarEnabled=false;
            web.Settings.IsZoomControlEnabled=false;
            web.SetVirtualHostNameToFolderMapping("ui.invalid",Assets,CoreWebView2HostResourceAccessKind.Deny);
            web.SetVirtualHostNameToFolderMapping("media.invalid",vm.Store.Media,CoreWebView2HostResourceAccessKind.Allow);
            web.SetVirtualHostNameToFolderMapping("thumb.invalid",System.IO.Path.Combine(vm.Store.Root,"Thumbnails"),CoreWebView2HostResourceAccessKind.Allow);
            web.NavigationStarting+=(_,e)=>e.Cancel=e.Uri!="https://ui.invalid/index.html";
            web.NewWindowRequested+=(_,e)=>e.Handled=true;
            web.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
            web.DownloadStarting+=(_,e)=>e.Cancel=true;
            web.WebMessageReceived+=async (_,e)=>{
                if(e.Source!="https://ui.invalid/index.html") return;
                try {
                    var command=Json.Read<JsonObject>(e.WebMessageAsJson);
                    if((string?)command["action"]=="drop")
                        await vm.Import(e.AdditionalObjects.OfType<CoreWebView2File>().Select(f=>f.Path).ToArray());
                    else await vm.Command(command);
                }
                catch(Exception ex){Report(ex);}
            };
            web.NavigationCompleted+=(_,e)=>{if(e.IsSuccess&&view==current){loaded=true;vm.Refresh();}};
            web.Navigate("https://ui.invalid/index.html");
        }
        catch(Exception ex) { if(current==view){Log.Error(ex,"Manager");ReleaseView(); MessageBox.Show(ex.Message,"LumaDesk");} }
    }
    void Report(Exception ex){Log.Error(ex,"Operation"); Send(new {error=ex.Message});}

}
