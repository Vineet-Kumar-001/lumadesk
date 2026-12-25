using System.IO;
using System.Windows;

namespace LumaDesk;

public static class DataLocation
{
    static readonly string DefaultPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaDesk");
    static string Pointer=>Path.Combine(DefaultPath,"Settings","location.txt");
    public static string Root()
    {
        if(Environment.GetEnvironmentVariable("LUMADESK_TEST_ROOT") is string test)return test;
        if(!File.Exists(Pointer))return DefaultPath;
        string path=File.ReadAllText(Pointer);
        if(!Directory.Exists(path))throw new IOException("The configured LumaDesk library is unavailable. Reconnect the drive or remove "+Pointer);
        return path;
    }
    public static void Select(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Pointer)!);
        File.WriteAllText(Pointer+".new",path);
        File.Move(Pointer+".new",Pointer,true);
    }
    public static void ClearAtStartup(string root)
    {
        var flag=Path.Combine(root,"Settings","clear-cache");
        if(!File.Exists(flag))return;
        string cache=Path.Combine(root,"Cache");
        if(Directory.Exists(cache)&&!File.GetAttributes(cache).HasFlag(FileAttributes.ReparsePoint))
            foreach(string folder in Directory.GetDirectories(cache)){
                var name=Path.GetFileName(folder);
                if(name is not ("Player" or "Management") &&
                   !(name.StartsWith("Sandbox-")&&Guid.TryParseExact(name[8..],"N",out _)))continue;
                if(!File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint))Directory.Delete(folder,true);
            }
        File.Delete(flag);
    }
}

public partial class LibraryViewModel
{
    async Task DataCommand(string action)
    {
        if(action=="cache"){
            File.WriteAllText(Path.Combine(Store.Root,"Settings","clear-cache"),"");
            Send(new {note="WebView caches will be cleared on next launch."});return;
        }
        var dialog=new Microsoft.Win32.OpenFolderDialog {Title=action=="restore"?"Select a trusted LumaDesk library or backup":"Choose a parent directory for the library copy"};
        if(dialog.ShowDialog()!=true)return;
        string path=Path.GetFullPath(dialog.FolderName);
        if(path.StartsWith(@"\\",StringComparison.Ordinal))throw new IOException("Select a local disk.");
        if(action=="restore"){
            if(!File.Exists(Path.Combine(path,"library.db"))||!Directory.Exists(Path.Combine(path,"Wallpapers")))
                throw new InvalidDataException("Choose a LumaDesk library containing library.db and Wallpapers.");
            if(System.Windows.MessageBox.Show("Switch to this local library at next launch? Only open backups you trust. The current library will remain on disk.",
                "LumaDesk",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
        }else{
            path=Path.Combine(path,"LumaDesk-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            if(Directory.Exists(path)||path.StartsWith(Store.Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new IOException("Choose a location outside the active library.");
            var snapshot=Json.Read<Session>(Json.Pack(State));
            Send(new {note="Copying library and settings…"});
            await Task.Run(()=>{
                var destination=new Storage(path);
                destination.Load();
                foreach(var name in new[]{"Projects","Wallpapers","Thumbnails","Presets"}){
                    string folder=Path.Combine(Store.Root,name);
                    foreach(var file in Directory.EnumerateFiles(folder,"*",new EnumerationOptions{
                        RecurseSubdirectories=true,IgnoreInaccessible=false,AttributesToSkip=FileAttributes.ReparsePoint
                    })){
                        string dest=Path.Combine(path,name,Path.GetRelativePath(folder,file));
                        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                        File.Copy(file,dest);
                    }
                }
                destination.Save(snapshot);
            });
        }
        if(action!="backup")DataLocation.Select(path);
        Send(new {note=action=="backup"?"Backup created in "+path:"Exit from the tray and reopen to use "+path});
    }
}
