using System.Buffers.Binary;
using System.Text.Json.Nodes;

namespace LumaDesk;

public record Area(int X,int Y,int Width,int Height);
public record Playback(string Root, Wallpaper Item, Area Bounds, Preferences Settings, bool Preview=false);
public record Request(string Command, Playback? Config=null)
{
    public void Validate()
    {
        if(Command is not ("ApplyWallpaper" or "RemoveWallpaper" or "Pause" or "Resume" or "ChangeVolume"
            or "ChangeFPS" or "ChangeQuality" or "ChangeMonitor" or "GetStatus" or "GetMetrics" or "Shutdown"))
            throw new InvalidDataException("Unknown command");
        if(Command=="ApplyWallpaper" && Config==null) throw new InvalidDataException("Missing playback data");
        if(Config is {} c && (!Guid.TryParseExact(c.Item.Id,"N",out _) || !Path.IsPathFullyQualified(c.Root)
            || c.Item.Entry!=Path.GetFileName(c.Item.Entry) || c.Settings.Fps is <1 or >240
            || c.Settings.Volume is <0 or >100 || c.Settings.Speed is <0.1 or >8
            || c.Bounds.Width<=0 || c.Bounds.Height<=0)) throw new InvalidDataException("Invalid playback data");
    }
}
public record Report(string Status, double? Fps=null, bool Ready=false, string? Error=null, long Window=0, double? Time=null,string? ItemId=null)
{
    public double? FrameMs {get;init;}
    public double? P95Ms {get;init;}
    public double? SourceFps {get;init;}
    public long? Dropped {get;init;}
    public long? TotalVideoFrames {get;init;}
    public long? Frames {get;init;}
    public double? Elapsed {get;init;}
    public long? MissedCallbacks {get;init;}
    public int SourceWidth {get;init;}
    public int SourceHeight {get;init;}
    public int OutputWidth {get;init;}
    public int OutputHeight {get;init;}
    public string? Backend {get;init;}
    public string? Graphics {get;init;}
    public string? Decoder {get;init;}
    public bool? PlatformDecoder {get;init;}
    public bool StaticFrame {get;init;}
    public bool Suspended {get;init;}
    public int Target {get;init;}
    public string? Quality {get;init;}
    public string? Adjustment {get;init;}
    public int[] BrowserPids {get;init;}=[];
}

public static class Protocol
{
    const int Limit=8*1024*1024;
    public static async Task Write<T>(Stream stream,T value,CancellationToken token)
    {
        byte[] bytes=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(value,Json.Options);
        if(bytes.Length>Limit) throw new InvalidDataException("IPC request too large");
        await stream.WriteAsync(BitConverter.GetBytes(bytes.Length),token).ConfigureAwait(false);
        await stream.WriteAsync(bytes,token).ConfigureAwait(false);
        await stream.FlushAsync(token).ConfigureAwait(false);
    }
    public static async Task<T> Read<T>(Stream stream,CancellationToken token)
    {
        byte[] header=new byte[4];
        await stream.ReadExactlyAsync(header,token);
        int size=BinaryPrimitives.ReadInt32LittleEndian(header);
        if(size is <=0 or >Limit) throw new InvalidDataException("Invalid message length");
        byte[] bytes=new byte[size];
        await stream.ReadExactlyAsync(bytes,token);
        return System.Text.Json.JsonSerializer.Deserialize<T>(bytes,Json.Options)??throw new InvalidDataException("Empty message");
    }
}
