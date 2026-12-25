#if DEBUG
using System.Drawing;
using System.Runtime.InteropServices;
namespace LumaDesk;

// Sample only the shell composition, even when applications cover the screen.
internal static class CompositionProbe
{
    [StructLayout(LayoutKind.Sequential)]
    struct Properties
    {
        public int Flags;
        public int X,Y,Right,Bottom;
        public int X2,Y2,Right2,Bottom2;
        public byte Opacity;
        public int Visible,Client;
    }
    [DllImport("dwmapi")] static extern int DwmRegisterThumbnail(nint dst,nint src,out nint thumb);
    [DllImport("dwmapi")] static extern int DwmUpdateThumbnailProperties(nint thumb,ref Properties properties);
    [DllImport("dwmapi")] static extern int DwmUnregisterThumbnail(nint thumb);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern nint FindWindow(string cls,string? title);
    [DllImport("user32")] static extern nint ChildWindowFromPointEx(nint parent,Point pt,uint flags);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetClassName(nint hwnd,System.Text.StringBuilder name,int count);
    [DllImport("user32")] static extern bool IsWindowVisible(nint hwnd);
    static string Class(nint hwnd){
        var sb=new System.Text.StringBuilder(256); GetClassName(hwnd,sb,256);return sb.ToString();
    }
    public static string HitTest()
    {
        var shell=FindWindow("Progman",null);
        int hits=0;
        for(int x=20;x<1000;x+=100)for(int y=20;y<700;y+=80){
            var point=new Point(x,y);
            var view=ChildWindowFromPointEx(shell,point,3);
            if(Class(view)=="SHELLDLL_DefView" && Class(ChildWindowFromPointEx(view,point,3))=="SysListView32")hits++;
        }
        return $"Shell hit tests to SysListView32 {hits}/90, taskbar visible {IsWindowVisible(FindWindow("Shell_TrayWnd",null))}";
    }
    public static async Task<string> Sample(Color marker)
    {
        using var form=new Form {Text="LumaDesk desktop check",ShowInTaskbar=false,TopMost=true,FormBorderStyle=FormBorderStyle.None,
           StartPosition=FormStartPosition.CenterScreen,ClientSize=new(400,225)};
        form.Show();
        int hr=DwmRegisterThumbnail(form.Handle,FindWindow("Progman",null),out var thumb);
        if(hr!=0)return $"DWM unavailable {hr}";
        try{
            var p=new Properties{Flags=13,Right=400,Bottom=225,Opacity=255,Visible=1};
            Marshal.ThrowExceptionForHR(DwmUpdateThumbnailProperties(thumb,ref p));
            await Task.Delay(700);
            using var image=new Bitmap(400,225);
            using(var g=Graphics.FromImage(image))g.CopyFromScreen(form.PointToScreen(Point.Empty),Point.Empty,image.Size);
            int hits=0;
            for(int y=0;y<225;y+=5)for(int x=0;x<400;x+=5){
                var c=image.GetPixel(x,y);
                if(Math.Abs(c.R-marker.R)+Math.Abs(c.G-marker.G)+Math.Abs(c.B-marker.B)<18) hits++;
            }
            return $"DWM Progman marker count {hits}/3600";
        }finally{DwmUnregisterThumbnail(thumb);}
    }
}
#endif
