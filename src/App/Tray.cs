using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Serilog;
using Application=System.Windows.Application;
using System.IO;

namespace LumaDesk;

public partial class Manager
{
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string msg);
    [DllImport("user32")] static extern bool PostMessage(nint hwnd,int msg,nint w,nint l);
    static readonly int WakeId=RegisterWindowMessage("LumaDesk.Show.7A0151");
    static void Wake()=>PostMessage(0xffff,WakeId,0,0);
    readonly NotifyIcon tray=new();
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(500)};
    bool exiting,busy;
    readonly GpuCounters gpu=new();
    readonly Resources resources=new();
    Usage? usage;
    GpuSample? counters;
    long lastLoad,nextBrowserCheck,nextReport;
    int[] managerBrowsers=[];
    bool profiling;
    async Task Monitor()
    {
        long now=Environment.TickCount64;
        var measuring=profiling||recording||IsVisible&&WindowState!=System.Windows.WindowState.Minimized;
        bool idle=vm.Engine.Reports.Values.All(r=>r.StaticFrame||r.Suspended||!r.Ready);
        if(measuring&&now>=nextBrowserCheck){
            managerBrowsers=ManagerBrowsers();
            nextBrowserCheck=now+4000;
        }
        bool sample=now-lastLoad>=(profiling||recording?900:measuring?1900:5000);
        if(sample && (measuring||vm.Options.Adaptive&&(!idle||vm.Adaptive.Level!=0))){
            lastLoad=now;
            int[] hosts=vm.Engine.Pids.ToArray();
            int[] browsers=vm.Engine.Reports.Values.SelectMany(r=>r.BrowserPids).Concat(managerBrowsers).Distinct().ToArray();
            try{
                var group=hosts.Concat(browsers).Append(Environment.ProcessId).ToHashSet();
                counters=await Task.Run(()=>gpu.Read(group));
            }catch(Exception ex){counters=null;Log.Debug(ex,"GPU counters unavailable");}
            var load=resources.ReadLoad(counters?.Busy);
            vm.Adaptive.Observe(load);
            if(measuring)usage=resources.Read(hosts,browsers,load,counters,vm.Policy,vm.Adaptive.Level);
        }
        if(measuring&&now>=nextReport){
            nextReport=now+900;
            Send(new {reports=vm.Engine.Reports,usage,gpu=counters});
        }
    }
    void Start(string[] args)
    {
        Application.Current.ShutdownMode=System.Windows.ShutdownMode.OnExplicitShutdown;
        var handle=new WindowInteropHelper(this).EnsureHandle();
        MonitorPower(handle);
        HwndSource.FromHwnd(handle).AddHook(Hook);
        var menu=tray.ContextMenuStrip=new ContextMenuStrip();
        tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!)??System.Drawing.SystemIcons.Application;
        tray.Text="LumaDesk";
        tray.DoubleClick+=(_,_)=>OpenView();
        menu.Items.Add("Open LumaDesk",null,(_,_)=>OpenView());
        menu.Items.Add(new ToolStripSeparator());
        foreach(var label in new[]{"Pause wallpaper","Resume wallpaper","Next wallpaper","Previous wallpaper","Random wallpaper","Mute / unmute","Stop wallpaper"})
            menu.Items.Add(label,null,(_,_)=>vm.Quick(label.Split(' ')[0].ToLowerInvariant()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Settings",null,(_,_)=>{vm.OpenSettings=true;OpenView();if(loaded)vm.Refresh();});
        menu.Items.Add("Exit",null,(_,_)=>Exit());
        tray.Visible=!(args.Contains("--profile")&&Environment.GetEnvironmentVariable("LUMADESK_TEST_ROOT")!=null);
        Closing+=(_,e)=>{ if(!exiting){e.Cancel=true;Hide();ReleaseView();} };
        Application.Current.SessionEnding+=(_,_)=>Exit();
        timer.Tick+=async (_,_)=>{
            if(busy)return;
            busy=true;
            try{
                vm.Engine.CollectMetrics=profiling||recording||IsVisible&&WindowState!=System.Windows.WindowState.Minimized;
                await vm.Tick();
                if(!exiting)await Monitor();
            }catch(Exception ex){Log.Error(ex,"Supervisor");}
            finally{busy=false;}
        };
        timer.Start();
        if(args.Contains("--profile")&&Environment.GetEnvironmentVariable("LUMADESK_TEST_ROOT")!=null){tray.Visible=false;ProfileRun(args);return;}
        if(args is ["--tray","--apply-ultra",var path]){
            _=ApplyUltra(path);
            return;
        }
        if(!args.Contains("--tray")) OpenView();
        if(args.Contains("--check") && Environment.GetEnvironmentVariable("LUMADESK_TEST_ROOT")!=null)VerifyBuild();
#if DEBUG
        if(args.Contains("--smoke") && Environment.GetEnvironmentVariable("LUMADESK_TEST_ROOT")!=null)Smoke();
#endif
    }
    async void VerifyBuild()
    {
        var report=Path.Combine(vm.Store.Root,"check.txt");
        try{
            for(int n=0;n<160&&!loaded;n++)await Task.Delay(100);
            if(view?.CoreWebView2==null||!loaded)throw new InvalidOperationException("WebView failed to load");
            await Task.Delay(900);
            string result=await view.CoreWebView2.ExecuteScriptAsync("document.querySelectorAll('nav button').length===8 && !window.lastError && items.length>0");
            if(result!="true")throw new InvalidOperationException("Manager check failed");
            Close();
            vm.Options.Fullscreen=false;
            vm.Apply(vm.State.Items.First());
            for(int n=0;n<160&&!vm.Engine.Reports.Values.Any(r=>r.Ready);n++)await Task.Delay(125);
            if(!vm.Engine.Reports.Values.Any(r=>r.Ready))throw new IOException(Json.Pack(vm.Engine.Reports));
            File.WriteAllText(report,"PASS "+RuntimeInformation.ProcessArchitecture+" manager + host");
        }catch(Exception ex){File.WriteAllText(report,"FAIL "+ex);}
        finally{Exit();}
    }
    nint Hook(nint hwnd,int msg,nint w,nint l,ref bool handled)
    {
        Events(msg,w,l);
        if(msg==0x007e)vm.DisplayChanged();
        if(msg==WakeId&&!profiling)OpenView();
        return 0;
    }
    void Exit()
    {
        if(exiting)return;
        exiting=true;
        timer.Stop();
        ReleaseEvents();
        gpu.Dispose();
        vm.Engine.Dispose();
        tray.Visible=false;
        tray.ContextMenuStrip?.Dispose();
        tray.Icon?.Dispose();
        tray.Dispose();
        Application.Current.Shutdown();
    }
}
