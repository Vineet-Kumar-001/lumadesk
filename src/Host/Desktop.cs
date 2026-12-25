using System.Runtime.InteropServices;
using System.ComponentModel;

namespace LumaDesk;

internal sealed class Desktop : NativeWindow, IDisposable
{
    delegate bool Callback(nint hwnd,nint state);
    [DllImport("user32")] static extern bool EnumWindows(Callback callback,nint context);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern nint FindWindow(string cls,string? title);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern nint FindWindowEx(nint parent,nint after,string cls,string? title);
    [DllImport("user32")] static extern nint SendMessageTimeout(nint w,uint msg,nint p,nint l,uint flags,uint timeout,out nint result);
    [DllImport("user32")] static extern nint GetParent(nint w);
    [DllImport("user32")] static extern nint GetWindow(nint w,int flag);
    [DllImport("user32")] static extern bool IsWindow(nint w);
    [DllImport("user32")] static extern bool IsWindowVisible(nint w);
    [DllImport("user32",SetLastError=true)] static extern nint SetParent(nint w,nint parent);
    [DllImport("user32",SetLastError=true)] static extern bool SetWindowPos(nint w,nint after,int x,int y,int width,int height,uint flags);
    [DllImport("user32")] static extern int GetWindowLong(nint w,int index);
    [DllImport("user32")] static extern int SetWindowLong(nint w,int index,int value);
    [DllImport("user32")] static extern bool ScreenToClient(nint w,ref Point point);
    [DllImport("user32",SetLastError=true)] static extern bool SetLayeredWindowAttributes(nint w,uint key,byte alpha,uint flags);
    nint parent,icons,worker;
    bool raised;
    readonly Area bounds;

    public Desktop(Area bounds)
    {
        this.bounds=bounds;
        var prog=FindWindow("Progman",null);
        if(prog==0) throw new InvalidOperationException("Explorer desktop is unavailable.");
        SendMessageTimeout(prog,0x052C,0xD,1,2,1000,out _);
        icons=FindWindowEx(prog,0,"SHELLDLL_DefView",null);
        worker=FindWindowEx(prog,0,"WorkerW",null);
        raised=icons!=0 && worker!=0 && (GetWindowLong(prog,-20)&0x200000)!=0;
        if(raised) parent=prog;
        else EnumWindows((h,_)=>{
            var view=FindWindowEx(h,0,"SHELLDLL_DefView",null);
            if(view==0) return true;
            icons=view;
            parent=FindWindowEx(0,h,"WorkerW",null);
            return parent==0;
        },0);
        if(parent==0 || icons==0) throw new InvalidOperationException("No compatible Explorer layer. Use Preview.");
        CreateHandle(new CreateParams {Caption="LumaDesk surface",Style=unchecked((int)0x82000000),ExStyle=0x08000080|(raised?0x80000:0),
            Width=bounds.Width,Height=bounds.Height});
        try {
            SetWindowLong(Handle,-16,0x42000000); // WS_CHILD | WS_CLIPCHILDREN
            SetParent(Handle,parent);
            if(GetParent(Handle)!=parent) throw new Win32Exception(Marshal.GetLastWin32Error());
            if(raised && !SetLayeredWindowAttributes(Handle,0,255,2))throw new Win32Exception();
            Position(false);
        } catch { Dispose(); throw; }
    }
    public void Position(bool show)
    {
        var at=new Point(bounds.X,bounds.Y);
        nint after=raised?icons:0;
        if(Environment.GetEnvironmentVariable("LUMADESK_PERF")=="1"){
            var existing=FindWindowEx(parent,0,null!,"LumaDesk surface");
            if(existing==Handle)existing=FindWindowEx(parent,Handle,null!,"LumaDesk surface");
            if(existing!=0)after=existing;
        }
        if(!ScreenToClient(parent,ref at) ||
           !SetWindowPos(Handle,after,at.X,at.Y,bounds.Width,bounds.Height,show?0x50u:0x10u))
            throw new Win32Exception();
    }
    bool Above(nint a,nint b)
    {
        for(int i=0;i<512 && a!=0;i++,a=GetWindow(a,2)) if(a==b)return true;
        return false;
    }
    public bool Attached()
    {
        if(!IsWindow(Handle)||!IsWindow(parent)||!IsWindow(icons)||GetParent(Handle)!=parent) return false;
        if(raised){
            if(!IsWindow(worker))return false;
            if(!Above(icons,Handle)||!Above(Handle,worker)) Position(true);
            if(!Above(icons,Handle)||!Above(Handle,worker)) return false;
        }
        return IsWindowVisible(Handle);
    }
    protected override void WndProc(ref Message m)
    {
        if(m.Msg==0x84){m.Result=-1;return;} // HTTRANSPARENT
        base.WndProc(ref m);
    }
    public void Dispose(){if(Handle!=0) DestroyHandle();}
}
