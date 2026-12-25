using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.IO;
using System.Windows.Interop;

namespace LumaDesk;

public class Policy
{
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int L,T,R,B; }
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size;public Rect Monitor,Work;public int Flags; }
    [StructLayout(LayoutKind.Sequential)] struct Idle { public uint Size,Time; }
    [DllImport("user32")]static extern nint GetForegroundWindow();
    [DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetClassName(nint w,StringBuilder b,int len);
    [DllImport("user32")]static extern bool GetWindowRect(nint w,out Rect rect);
    [DllImport("user32")]static extern nint MonitorFromWindow(nint w,int flags);
    [DllImport("user32")]static extern bool GetMonitorInfo(nint monitor,ref MonitorInfo info);
    [DllImport("user32")]static extern bool GetLastInputInfo(ref Idle input);
    [DllImport("kernel32")]static extern bool GetSystemPowerStatus([Out] byte[] output);
    [DllImport("user32")]static extern int GetWindowThreadProcessId(nint w,out int pid);

    public bool Locked,Sleeping,Off;
    public bool Battery,Saver;
    public string? Reason;
    internal static bool Fullscreen(nint target)
    {
        if(target==0)return false;
        GetWindowThreadProcessId(target,out int pid);
        if(pid==Environment.ProcessId)return false;
        StringBuilder name=new(128);
        GetClassName(target,name,128);
        if(name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")return false;
        MonitorInfo info=new(){Size=Marshal.SizeOf<MonitorInfo>()};
        if(!GetWindowRect(target,out var r)||!GetMonitorInfo(MonitorFromWindow(target,2),ref info))return false;
        var m=info.Monitor;
        return r.L<=m.L && r.R>=m.R && r.T<=m.T && r.B>=m.B;
    }

    public void Check(Preferences p,nint testWindow=0)
    {
        byte[] power=new byte[12];
        bool known=GetSystemPowerStatus(power);
        Battery=known && power[0]==0;
        Saver=known && power[3]==1;
        Idle input=new(){Size=8};
        Reason=p.Paused?"Paused":Sleeping?"Sleep":p.Lock&&Locked?"Locked":
            p.DisplayOff&&Off?"Display off":p.OnBattery&&Battery?"On battery":
            p.BatterySaver&&Saver?"Battery saver":
            p.Idle&&GetLastInputInfo(ref input)&&unchecked((uint)Environment.TickCount-input.Time)>p.IdleMinutes*60000?"Idle":
            p.Fullscreen&&Fullscreen(testWindow==0?GetForegroundWindow():testWindow)?"Fullscreen":null;
    }


}

public partial class Manager
{
    [DllImport("user32")]static extern nint RegisterPowerSettingNotification(nint hwnd,ref Guid guid,int flags);
    [DllImport("user32")]static extern bool UnregisterPowerSettingNotification(nint handle);
    [DllImport("wtsapi32")]static extern bool WTSRegisterSessionNotification(nint hwnd,int flags);
    [DllImport("wtsapi32")]static extern bool WTSUnRegisterSessionNotification(nint hwnd);
    [DllImport("user32")]static extern bool RegisterHotKey(nint hwnd,int id,uint modifiers,uint key);
    [DllImport("user32")]static extern bool UnregisterHotKey(nint hwnd,int id);
    readonly Dictionary<int,string> hotkeys=[];
    nint power,hwnd;
    void MonitorPower(nint handle)
    {
        hwnd=handle;
        Guid display=new("6fe69556-704a-47a0-8f24-c28d936fda47");
        power=RegisterPowerSettingNotification(handle,ref display,0);
        WTSRegisterSessionNotification(handle,0);
        vm.SettingsChanged=SettingsChanged;
        RegisterKeys(vm.Options);
    }
    void RegisterKeys(Preferences options)
    {
        foreach(var id in hotkeys.Keys)UnregisterHotKey(hwnd,id);
        hotkeys.Clear();
        int key=120;
        foreach(var (action,chord) in options.Shortcuts)
        {
            if(chord.Length!=1||!char.IsAsciiLetterOrDigit(chord[0])) continue;
            if(RegisterHotKey(hwnd,++key,0x4003,char.ToUpperInvariant(chord[0])))hotkeys.Add(key,action);
            else vm.Send(new {error="Ctrl + Alt + "+chord+" is unavailable."});
        }
    }
    void SettingsChanged(Preferences next)
    {
        next.BatteryFps=Math.Clamp(next.BatteryFps,1,240);
        next.SaverFps=Math.Clamp(next.SaverFps,1,240);
        next.Volume=Math.Clamp(next.Volume,0,100);
        next.Speed=Math.Clamp(next.Speed,.1,8);
        next.Fps=Math.Clamp(next.Fps,1,240);
        if(next.Startup!=vm.Options.Startup){
            using var run=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if(next.Startup)run.SetValue("LumaDesk","\""+Environment.ProcessPath+"\" --tray");
            else run.DeleteValue("LumaDesk",false);
        }
        RegisterKeys(next);
    }
    void Events(int msg,nint w,nint l)
    {
        if(msg==0x0312 && hotkeys.TryGetValue((int)w,out var action))vm.Quick(action);
        if(msg==0x02B1 && w is 7 or 8) vm.Policy.Locked=w==7;
        if(msg==0x0218){
            if(w==4)vm.Policy.Sleeping=true;
            if(w is 7 or 18){vm.Policy.Sleeping=false;vm.Policy.Off=false;vm.Engine.Retry();}
            if(w==0x8013 && l!=0)vm.Policy.Off=Marshal.ReadInt32(l,20)==0;
        }
    }
    void ReleaseEvents()
    {
        if(power!=0)UnregisterPowerSettingNotification(power);
        WTSUnRegisterSessionNotification(hwnd);
        foreach(var id in hotkeys.Keys)UnregisterHotKey(hwnd,id);
    }
}
