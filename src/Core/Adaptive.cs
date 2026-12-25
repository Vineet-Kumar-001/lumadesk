namespace LumaDesk;

public record SystemLoad(double? Cpu, double? Gpu, int MemoryPercent, long AvailableMb);

public sealed class Adaptive
{
    int hot,cool;
    public int Level {get;private set;}
    public bool MemoryPressure {get;private set;}

    public void Observe(SystemLoad load)
    {
        bool low=load.MemoryPercent>=90 || load.AvailableMb is >0 and <1200;
        if(low)MemoryPressure=true;
        else if(load.MemoryPercent<84&&load.AvailableMb>1900)MemoryPressure=false;
        bool busy=load.Cpu>=82||load.Gpu>=88;
        bool clear=(load.Cpu??0)<68&&(load.Gpu??0)<72;
        if(busy||MemoryPressure){
            cool=0;hot++;
            if(hot>=3)Level=1;
            if(hot>=6||MemoryPressure)Level=2;
        }else if(clear){
            hot=0;
            if(++cool>=4){Level=Math.Max(0,Level-1);cool=0;}
        }else{cool=hot=0;}
    }
    public Preferences Resolve(Preferences options,Assignment assignment,bool battery,bool saver,string? pause,bool nativeVideo=false)
    {
        var requested=assignment.Fps>0?assignment.Fps:options.Fps;
        int effective=requested;
        var quality=assignment.Quality!=""?assignment.Quality:options.Quality;
        int level=options.Adaptive?Level:0;
        string? reason=null;
        if(options.Adaptive&&battery){
            effective=Math.Min(effective,Math.Clamp(options.BatteryFps,1,240));
            if(effective<requested)reason="Battery limit";
        }
        if(level>0)reason=MemoryPressure?"Memory pressure":"High system load";
        if(options.Adaptive&&saver){
            effective=Math.Min(effective,Math.Clamp(options.SaverFps,1,240));
            reason="Battery saver";level=2;
        }
        // Leave source size, media speed and preferred frame rate intact under load.
        // An unfiltered video has no intermediate render target to downscale.
        // Keep adaptive memory, effect and battery policy independent of video sampling.
        if(!nativeVideo&&level==2&&quality is "High" or "Ultra")quality="Medium";
        return options with {
            Fps=effective, Quality=quality, Pressure=level, Adjustment=pause??reason,
            Paused=pause!=null, Suspend=pause is "Fullscreen" or "Sleep" or "Locked" or "Display off" or "Battery saver",
            Volume=assignment.Volume>=0?assignment.Volume:options.Volume,
            Presets=NoPresets,Shortcuts=NoShortcuts
        };
    }
    static readonly Dictionary<string,System.Text.Json.Nodes.JsonObject> NoPresets=[];
    static readonly Dictionary<string,string> NoShortcuts=[];
}
