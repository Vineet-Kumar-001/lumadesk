using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace LumaDesk;

public static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
    public static string Pack<T>(T value) => JsonSerializer.Serialize(value, Options);
    public static T Read<T>(string value) => JsonSerializer.Deserialize<T>(value, Options)
        ?? throw new InvalidDataException("Empty document.");
    public static string Id() => Guid.NewGuid().ToString("N");
}

public record Wallpaper(string Id, string Name, string Kind, string Entry, string Hash, long Bytes)
{
    public int Width { get; set; }
    public int Height { get; set; }
    public double Duration { get; set; }
    public string Category { get; set; } = "Custom";
    public string Tags { get; set; } = "";
    public bool Favorite { get; set; }
    public bool Deleted { get; set; }
    public DateTime Added { get; init; } = DateTime.UtcNow;
    public DateTime? Used { get; set; }
    public JsonObject Effects { get; set; } = new();
    public JsonObject? Project { get; set; }
    public string Url => "https://media.invalid/" + Id + "/" + Uri.EscapeDataString(Entry);
    public string Ratio {
        get {
            if (Width<=0 || Height<=0) return "";
            int a=Width,b=Height;
            while (b>0) (a,b)=(b,a%b);
            return $"{Width/a}:{Height/a}";
        }
    }
}

public record Preferences
{
    public int PerformanceVersion { get; set; }
    public bool UpgradePerformance()
    {
        if(PerformanceVersion>=1)return false;
        PerformanceVersion=1;
        PreferredWidth=3840; PreferredHeight=2160;
        Fps=60; Quality="High"; Adaptive=true;
        BatteryFps=60; SaverFps=24; BatterySaver=false;
        return true;
    }
    public string Accent { get; set; } = "#ad9bff";
    public bool Light { get; set; }
    public bool Muted { get; set; } = true;
    public bool Paused { get; set; }
    public string Target { get; set; } = "all";
    public string Mode { get; set; } = "all";
    public int Fps { get; set; } = 60;
    public int PreferredWidth { get; set; } = 3840;
    public int PreferredHeight { get; set; } = 2160;
    public int SaverFps { get; set; } = 24;
    public int BatteryFps { get; set; } = 60;
    public Dictionary<string,int> EffectQuality { get; set; } = [];
    // The following fields are populated on the playback copy, never on saved preferences.
    public int Pressure { get; init; }
    public bool Suspend { get; init; }
    public string? Adjustment { get; init; }
    public int CustomQuality { get; set; } = 85;
    public string Quality { get; set; } = "High";
    public int Volume { get; set; } = 35;
    public double Speed { get; set; } = 1;
    public bool Loop { get; set; } = true;
    public string Scale { get; set; } = "Fill";
    public bool Startup { get; set; }
    public bool Fullscreen { get; set; } = true;
    public bool BatterySaver { get; set; }
    public bool OnBattery { get; set; }
    public bool Idle { get; set; }
    public int IdleMinutes { get; set; } = 10;
    public bool Lock { get; set; } = true;
    public bool DisplayOff { get; set; } = true;
    public bool Adaptive { get; set; } = true;
    public Dictionary<string,string> Shortcuts { get; set; } = [];
    public Dictionary<string, JsonObject> Presets { get; set; } = [];
}

public class Session
{
    public Preferences Settings { get; set; } = new();
    public List<Wallpaper> Items { get; set; } = [];
    public Dictionary<string, Assignment> Assignments { get; set; } = [];
    public List<Playlist> Playlists { get; set; } = [];
    public List<Rule> Schedules { get; set; } = [];
}
public class Assignment
{
    public string? Id { get; set; }
    public bool Disabled { get; set; }
    public int Fps { get; set; }
    public int Volume { get; set; } = -1;
    public string Quality { get; set; } = "";
}
public record Entry(string Id, int Seconds);
public class Playlist
{
    public string Id { get; set; } = Json.Id();
    public string Name { get; set; } = "New playlist";
    public List<Entry> Items { get; set; } = [];
    public string Order { get; set; } = "Sequential";
    public bool Repeat { get; set; } = true;
    public string? Target { get; set; }
    public int Index { get; set; } = -1;
    public DateTime? Next { get; set; }
    public List<int> Bag { get; set; } = [];
}
public record Rule(string Time, string Target, string Id, string Type = "Clock", double Latitude = 0, double Longitude = 0);
