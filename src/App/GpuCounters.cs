using System.Runtime.InteropServices;

namespace LumaDesk;

public record GpuSample(double? Busy, long? DedicatedMb, long? SharedMb, double? AppBusy,double? VideoDecode);

// PDH_FMT_COUNTERVALUE_ITEM_W on 64-bit Windows has a pointer, status, padding and a double.
internal sealed class GpuCounters : IDisposable
{
    [DllImport("pdh",CharSet=CharSet.Unicode)]static extern uint PdhOpenQuery(string? path,nuint tag,out nint query);
    [DllImport("pdh",CharSet=CharSet.Unicode)]static extern uint PdhAddCounter(nint query,string path,nuint tag,out nint counter);
    [DllImport("pdh")]static extern uint PdhCollectQueryData(nint query);
    [DllImport("pdh",CharSet=CharSet.Unicode)]static extern uint PdhGetFormattedCounterArray(nint counter,uint format,ref uint bytes,out uint count,nint buffer);
    [DllImport("pdh")]static extern uint PdhCloseQuery(nint query);
    [StructLayout(LayoutKind.Sequential)]
    struct Reading {public nint Name;public uint Status;public double Value;}
    nint query,engines,dedicated,shared;
    bool disposed;
    readonly object gate=new();
    public GpuSample? Read(HashSet<int>? appPids=null)
    {
        lock(gate){
            if(disposed)return null;
            if(query==0){
                if(PdhOpenQuery(null,0,out query)!=0)return null;
                PdhAddCounter(query,@"\GPU Engine(*)\Utilization Percentage",0,out engines);
                PdhAddCounter(query,@"\GPU Adapter Memory(*)\Dedicated Usage",0,out dedicated);
                PdhAddCounter(query,@"\GPU Adapter Memory(*)\Shared Usage",0,out shared);
            }
            if(PdhCollectQueryData(query)!=0)return null;
            Dictionary<string,double> groups=[],mine=[],decode=[];
            foreach(var (name,value) in Values(engines)){
                int start=name.IndexOf("luid_",StringComparison.Ordinal);
                if(start<0)continue;
                string key=name[start..];
                groups[key]=groups.GetValueOrDefault(key)+value;
                if(appPids!=null&&name.StartsWith("pid_")&&start>5&&int.TryParse(name.AsSpan(4,start-5),out int pid)&&appPids.Contains(pid)){
                    mine[key]=mine.GetValueOrDefault(key)+value;
                    if(key.Contains("VideoDecode",StringComparison.OrdinalIgnoreCase))
                        decode[key]=decode.GetValueOrDefault(key)+value;
                }
            }
            long? Memory(nint counter){
                var data=Values(counter);
                return data.Count==0?null:(long)Math.Round(data.Sum(v=>v.Value)/1048576d);
            }
            return new(groups.Count==0?null:Math.Round(Math.Min(100,groups.Values.Max()),1),Memory(dedicated),Memory(shared),
                mine.Count>0?Math.Round(Math.Min(100,mine.Values.Max()),2):null,
                decode.Count>0?Math.Round(Math.Min(100,decode.Values.Max()),2):null);
        }
    }

    static List<(string Name,double Value)> Values(nint counter)
    {
        List<(string,double)> result=[];
        if(counter==0)return result;
        uint size=0;
        const uint format=0x200;
        if(PdhGetFormattedCounterArray(counter,format,ref size,out _,0)!=0x800007D2 || size>16777216)return result;
        var buf=Marshal.AllocHGlobal((int)size);
        try{
            if(PdhGetFormattedCounterArray(counter,format,ref size,out uint count,buf)!=0)return result;
            int stride=Marshal.SizeOf<Reading>();
            for(int i=0;i<count;i++){
                var val=Marshal.PtrToStructure<Reading>(buf+i*stride);
                if(val.Status<=1&&double.IsFinite(val.Value)&&val.Value>=0&&Marshal.PtrToStringUni(val.Name) is {} name)
                    result.Add((name,val.Value));
            }
            return result;
        }finally{Marshal.FreeHGlobal(buf);}
    }
    public void Dispose()
    {
        lock(gate){
            disposed=true;
            if(query!=0)PdhCloseQuery(query);
            query=0;
        }
    }
}
