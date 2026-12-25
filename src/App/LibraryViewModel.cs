using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Text.Json.Nodes;
using System.Diagnostics;
using Serilog;

namespace LumaDesk;

public partial class LibraryViewModel : ObservableObject
{
    public Storage Store {get;}
    [ObservableProperty] public partial Session State {get;set;}
    public Action<object> Send {get;set;} = _=>{};
    public LibraryViewModel(Storage store)
    {
        Store=store;
        State=Store.Load();
        bool upgraded=State.Settings.UpgradePerformance();
        if(State.Items.Count==0)
        {
            var hashes=new HashSet<string>();
            foreach(var file in Directory.GetFiles(Path.Combine(Manager.Assets,"Collection"),"*.svg").Order())
                if(Store.Import(file,hashes) is {} w){ w.Category="Nature"; State.Items.Add(w); }
            Store.Save(State);
        }else if(upgraded)Store.Save(State);
    }
    public void Refresh(string? note=null) => Send(new {state=State,note,extra=Extra()});
    public bool OpenSettings;
    public Action<Preferences>? SettingsChanged;
    public Policy Policy {get;}=new();
    object Extra(){bool settings=OpenSettings;OpenSettings=false;return new {settings,displays=Displays,root=Store.Root};}
    public void Save(string? note=null){ Store.Save(State); Refresh(note); }
    bool importing;
    public async Task Import(string[] paths)
    {
        if(importing) return;
        importing=true;
        Send(new {note="Copying local files…"});
        try {
            var hashes=State.Items.Select(w=>w.Hash).ToHashSet();
            var results=await Task.Run(()=>{
                List<Wallpaper> added=[];
                int duplicates=0;
                List<string> errors=[];
                foreach(var path in paths)
                try{
                    foreach(var file in Storage.Files(path))
                    try {
                        var item=Store.Import(file,hashes);
                        if(item!=null) added.Add(item); else duplicates++;
                    } catch(Exception e){ Log.Warning(e,"Import");errors.Add(e.Message); }
                } catch(Exception e){ Log.Warning(e,"Folder");errors.Add(e.Message); }
                return (added,duplicates,errors);
            });
            State.Items.InsertRange(0,results.added);
            Save($"Imported {results.added.Count} · {results.duplicates} duplicates"+
                (results.errors.Count==0?"":$" · {results.errors.Count} failed. {results.errors[0]}"));
        } finally { importing=false; }
    }
    public async Task Command(JsonObject msg)
    {
        string action=msg["action"]!.GetValue<string>();
        string? id=(string?)msg["id"];
        var w=State.Items.Find(x=>x.Id==id);
        switch(action)
        {
            case "backup" or "restore" or "relocate" or "cache":await DataCommand(action);return;
            case "autosave":SaveDraft(msg);return;
            case "project":Project(msg);return;
            case "loadDraft":Send(new {draft=ReadDraft()});return;
            case "portable":await OpenPortable();return;
            case "export" when w?.Project!=null:await Export(w);return;
            case "ready": Refresh(); return;
            case "import":
                var dialog=new Microsoft.Win32.OpenFileDialog {Multiselect=true,Filter="Media and projects|*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp;*.svg;*.mp4;*.mov;*.webm;*.mkv;*.avi;*.htm;*.html;*.glb;*.gltf;*.mp3;*.wav;*.ogg;*.m4a"};
                if(dialog.ShowDialog()==true) await Import(dialog.FileNames);
                return;
            case "folder":
                var dir=new Microsoft.Win32.OpenFolderDialog();
                if(dir.ShowDialog()==true) await Import([dir.FolderName]);
                return;
            case "open":
                Process.Start(new ProcessStartInfo(w!=null?Store.Folder(w.Id):Store.Media){UseShellExecute=true}); return;
            case "favorite" when w!=null: w.Favorite=!w.Favorite; break;
            case "trash" when w!=null: w.Deleted=!w.Deleted; break;
            case "edit" when w!=null:
                w.Tags=(string?)msg["tags"]??"";
                w.Category=(string?)msg["category"]??"Custom";
                State.Items[State.Items.IndexOf(w)]=w with {Name=(string?)msg["name"]??w.Name};
                break;
            case "metadata" when w!=null:
                w.Width=(int)msg["width"]!; w.Height=(int)msg["height"]!;
                w.Duration=(double?)msg["duration"]??0;
                if((string?)msg["jpeg"] is {Length:<500000} jpeg)
                    File.WriteAllBytes(Store.Thumb(w.Id),Convert.FromBase64String(jpeg));
                Store.SaveItem(w); return;
            case "settings":
                var next=Json.Read<Preferences>(msg["value"]!.ToJsonString());
                SettingsChanged?.Invoke(next);
                State.Settings=next;
                break;
            default: await EngineCommand(action,msg,w); return;
        }
        Save();
    }

}
