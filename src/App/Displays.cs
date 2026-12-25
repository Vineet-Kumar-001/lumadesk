using System.Runtime.InteropServices;
using System.Drawing;
using System.Text.Json.Nodes;

namespace LumaDesk;

public record DisplayInfo(string Id,string Name,Area Bounds,int Hz,uint Dpi,bool Primary,string Orientation)
{
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern bool EnumDisplaySettings(string device,int mode,byte[] data);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern bool EnumDisplayDevices(string device,uint index,byte[] data,uint flags);
    [DllImport("user32")] static extern nint MonitorFromPoint(Point p,uint flags);
    [DllImport("shcore")] static extern int GetDpiForMonitor(nint monitor,int type,out uint x,out uint y);
    public static DisplayInfo[] Read()=>Screen.AllScreens.Select(s=>{
        var b=s.Bounds;
        var dev=new byte[840];
        var mode=new byte[220];
        BitConverter.GetBytes(dev.Length).CopyTo(dev,0);
        BitConverter.GetBytes((short)220).CopyTo(mode,68);
        string Read(int start,int count)=>System.Text.Encoding.Unicode.GetString(dev,start,count).TrimEnd('\0');
        bool info=EnumDisplayDevices(s.DeviceName,0,dev,1);
        EnumDisplaySettings(s.DeviceName,-1,mode);
        GetDpiForMonitor(MonitorFromPoint(b.Location,2),0,out uint dpi,out _);
        string id=info?Read(328,256):"";
        return new DisplayInfo(id.Length>0?id:s.DeviceName,info?Read(68,256):s.DeviceName,
            new(b.X,b.Y,b.Width,b.Height),BitConverter.ToInt32(mode,184),dpi,s.Primary,
            new[]{"Landscape","Portrait","Landscape flipped","Portrait flipped"}[mode[84]%4]);
    }).OrderByDescending(s=>s.Primary).ToArray();
}

public partial class LibraryViewModel
{
    public DisplayInfo[] Displays {get;private set;}=DisplayInfo.Read();
    long lastScan;
    void Scan()
    {
        if(Environment.TickCount64-lastScan<15000)return;
        lastScan=Environment.TickCount64;
        var current=DisplayInfo.Read();
        if(current.Length>0&&!Displays.SequenceEqual(current)){
            Displays=current;
            Refresh();
        }
    }
    Dictionary<string,Playback> Targets()
    {
        Scan();
        Dictionary<string,Playback> result=[];
        if(Options.Mode=="span"){
            var b=SystemInformation.VirtualScreen;
            if(Find(For("span").Id) is {} item)
                result["span"]=new(Store.Root,item,new(b.X,b.Y,b.Width,b.Height),Effective(For("span"),item));
        }else foreach(var screen in Displays){
            var a=For(screen.Id);
            if(a.Disabled) continue;
            string target=Options.Mode=="all"?"all":screen.Id;
            if(Find(For(target).Id) is {} item)
                result[screen.Id]=new(Store.Root,item,screen.Bounds,Effective(a,item));
        }
        return result;
    }
    public void DisplayChanged()=>lastScan=-15000;
    public Adaptive Adaptive {get;}=new();
    Preferences Effective(Assignment a,Wallpaper item)=>Adaptive.Resolve(Options,a,Policy.Battery,Policy.Saver,Policy.Reason,
        item.Kind=="Video"&&item.Effects.Count==0);
    void SetDisplay(JsonObject msg)
    {
        string key=(string)msg["key"]!;
        if(key is "all" or "span")Options.Mode=key;
        else if(Displays.Any(x=>x.Id==key)){
            Options.Mode="individual";
            Options.Target=key;
        }
        if(msg["value"] is {} value)
            State.Assignments[key]=Json.Read<Assignment>(value.ToJsonString());
        Engine.Retry(); Save();
    }
}
