using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace LumaDesk.Setup;
static class Program
{
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern int MessageBox(nint w,string text,string title,uint flags);
    [STAThread]
    static int Main(string[] args)
    {
        bool test=args is ["--verify"];
        string path=test?Path.Combine(Path.GetTempPath(),"LumaSetup-"+Guid.NewGuid().ToString("N")):
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","LumaDesk");
        try{
            if(!test){
                if(MessageBox(0,$"Install LumaDesk for this user in {path}?\n\nRequires Microsoft Edge WebView2 Runtime. Exit any running copy before updating.","LumaDesk setup",0x24)!=6)return 0;
                if(Process.GetProcessesByName("LumaDesk").Length!=0)throw new IOException("Exit LumaDesk from its tray menu first.");
                if(Directory.Exists(path)&&Directory.EnumerateFileSystemEntries(path).Any()&&!File.Exists(Path.Combine(path,"LumaDesk.exe")))
                    throw new IOException("Destination is occupied by other files.");
            }
            using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("LumaDesk.zip")
                ?? throw new IOException("Missing application package. Build using scripts/publish.ps1.");
            using var zip=new ZipArchive(stream);
            zip.ExtractToDirectory(path,true);
            string exe=Path.Combine(path,"LumaDesk.exe");
            foreach(string file in new[]{"LumaDesk.exe","LumaDesk.Host.exe","WebView2Loader.dll","View/index.html","View/Player/player.html"})
                if(!File.Exists(Path.Combine(path,file)))throw new InvalidDataException(file);
            if(test)return 0;
            var programs=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
            dynamic link=shell.CreateShortcut(Path.Combine(programs,"LumaDesk.lnk"));
            link.TargetPath=exe;
            link.WorkingDirectory=path;
            link.IconLocation=exe+",0";
            link.Save();
            if(MessageBox(0,"Installed. Launch LumaDesk now?","LumaDesk setup",0x24)==6)
                Process.Start(new ProcessStartInfo(exe){UseShellExecute=false});
            return 0;
        }catch(Exception ex){
            if(!test) MessageBox(0,ex.Message,"LumaDesk setup",16);
            return 1;
        }finally{
            if(test&&Directory.Exists(path)&&Path.GetFullPath(path).StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase))
                Directory.Delete(path,true);
        }
    }
}
