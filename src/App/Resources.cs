using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LumaDesk;

public record ProcessGroup(double? Cpu,double WorkingMb,double PrivateMb,int Count);
public record Usage(ProcessGroup Manager, ProcessGroup Host, ProcessGroup WebView, SystemLoad System,
    GpuSample? Gpu, bool Battery,bool Saver,string? Reason,int Pressure);

internal sealed class Resources
{
    [StructLayout(LayoutKind.Sequential)]struct Memory{
        public uint Size,Load; public ulong Total,Available,Page,FreePage,Virtual,FreeVirtual,Extended;
    }
    [DllImport("kernel32")]static extern bool GlobalMemoryStatusEx(ref Memory value);
    [DllImport("kernel32")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    readonly Dictionary<int,(double Cpu,long Stamp)> history=[];
    long idle,total;
    public SystemLoad ReadLoad(double? gpu)
    {
        Memory m=new(){Size=(uint)Marshal.SizeOf<Memory>()};
        bool known=GlobalMemoryStatusEx(ref m);
        double? cpu=null;
        if(GetSystemTimes(out long nowIdle,out long kernel,out long user)){
            long current=kernel+user;
            if(total>0&&current>total)cpu=Math.Clamp(100d*(1-(nowIdle-idle)/(double)(current-total)),0,100);
            idle=nowIdle;total=current;
        }
        return new(cpu,gpu,known?(int)m.Load:0,known?(long)(m.Available>>20):0);
    }
    public Usage Read(int[] hosts,int[] browsers,SystemLoad load,GpuSample? gpu,Policy power,int pressure)
    {
        long now=Environment.TickCount64;
        HashSet<int> alive=[];
        ProcessGroup Group(IEnumerable<int> pids)
        {
            double sum=0;long ram=0,priv=0;int count=0;bool measured=false;
            foreach(int id in pids){
                if(!alive.Add(id))continue;
                try{
                    using var p=Process.GetProcessById(id);
                    double cpu=p.TotalProcessorTime.TotalMilliseconds;
                    if(history.TryGetValue(id,out var prev)&&now>prev.Stamp && cpu>=prev.Cpu){
                        measured=true;
                        sum+=100*(cpu-prev.Cpu)/(now-prev.Stamp)/Environment.ProcessorCount;
                    }
                    history[id]=(cpu,now);
                    ram+=p.WorkingSet64;priv+=p.PrivateMemorySize64;count++;
                }catch(Exception ex) when(ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception){}
            }
            return new(measured?Math.Round(sum,3):null,Math.Round(ram/1048576d,2),Math.Round(priv/1048576d,2),count);
        }
        var usage=new Usage(Group([Environment.ProcessId]),Group(hosts),Group(browsers),load,gpu,power.Battery,power.Saver,power.Reason,pressure);
        foreach(int pid in history.Keys.Except(alive).ToArray())history.Remove(pid);
        return usage;
    }
}
