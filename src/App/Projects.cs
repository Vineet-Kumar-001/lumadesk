using System.IO;
using System.Text.Json.Nodes;
using System.IO.Compression;
using System.Windows;

namespace LumaDesk;

public partial class LibraryViewModel
{
    string Draft=>Path.Combine(Store.Root,"Projects","Autosave.json");
    JsonObject? ReadDraft()
    {
        if(!File.Exists(Draft))return null;
        try{return Json.Read<JsonObject>(File.ReadAllText(Draft));}catch{return null;}
    }
    void SaveDraft(JsonObject data)
    {
        File.WriteAllText(Draft+".new",data.ToJsonString());
        File.Move(Draft+".new",Draft,true);
    }
    void Project(JsonObject msg)
    {
        JsonObject doc=msg["value"]!.DeepClone().AsObject();
        string name=(string?)doc["projectName"]??"Studio";
        string? id=(string?)msg["id"];
        var w=State.Items.Find(i=>i.Id==id&&i.Kind=="Project");
        string key=w?.Id??Json.Id();
        Directory.CreateDirectory(Store.Folder(key));
        var project=(w??new Wallpaper(key,name,"Project","project.json",key,0)) with {
            Name=name,Project=doc,Bytes=System.Text.Encoding.UTF8.GetByteCount(doc.ToJsonString()),Width=(int)doc["width"]!,Height=(int)doc["height"]!,Duration=(double)doc["duration"]!
        };
        File.WriteAllText(Path.Combine(Store.Folder(key),"project.json"),doc.ToJsonString());
        if((string?)msg["jpeg"] is {Length:<500000} jpg)
            File.WriteAllBytes(Store.Thumb(key),Convert.FromBase64String(jpg));
        if(w==null)State.Items.Insert(0,project);
        else State.Items[State.Items.IndexOf(w)]=project;
        SaveDraft(new(){["id"]=key,["value"]=doc.DeepClone()});
        Save("Project saved");
        Send(new {savedProject=key});
    }
    async Task Export(Wallpaper w)
    {
        var dialog=new Microsoft.Win32.SaveFileDialog {FileName="Wallpaper.luma",Filter="Portable project|*.luma"};
        if(dialog.ShowDialog()!=true)return;
        var project=w.Project!.DeepClone();
        await Task.Run(()=>{
            using var file=File.Create(dialog.FileName);
            using var zip=new ZipArchive(file,ZipArchiveMode.Create);
            if(File.Exists(Store.Thumb(w.Id)))zip.CreateEntryFromFile(Store.Thumb(w.Id),"thumbnail.jpg");
            HashSet<string> exported=[];
            foreach(var layer in project["layers"]!.AsArray()){
                if((string?)layer!["asset"] is not {} asset)continue;
                string id=asset.Split('/')[0];
                if(!exported.Add(id))continue;
                string folder=Store.Folder(id);
                foreach(var path in Directory.EnumerateFiles(folder,"*",new EnumerationOptions{
                    RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint
                })){
                    if(!Storage.Asset(path))continue;
                    zip.CreateEntryFromFile(path,"assets/"+id+"/"+Path.GetRelativePath(folder,path).Replace('\\','/'),CompressionLevel.Fastest);
                }
            }
            using var writer=new StreamWriter(zip.CreateEntry("project.json").Open());
            writer.Write(project.ToJsonString());
        });
        Send(new {note="Portable project exported"});
    }
    async Task OpenPortable()
    {
        var dialog=new Microsoft.Win32.OpenFileDialog {Filter="Portable project|*.luma"};
        if(dialog.ShowDialog()!=true)return;
        var document=await Task.Run(()=>{
            using var zip=ZipFile.OpenRead(dialog.FileName);
            if(zip.Entries.Count>4096||zip.Entries.Sum(e=>e.Length)>16L*1024*1024*1024)throw new InvalidDataException("Project is too large.");
            var main=zip.GetEntry("project.json")??throw new InvalidDataException("Missing project.json");
            if(main.Length>2000000)throw new InvalidDataException("Project manifest too large.");
            using var reader=new StreamReader(main.Open());
            var doc=Json.Read<JsonObject>(reader.ReadToEnd());
            if((int)doc["width"]! is <16 or >8192||(int)doc["height"]! is <16 or >8192||doc["layers"]!.AsArray().Count>128)
                throw new InvalidDataException("Invalid project dimensions or layers");
            Dictionary<string,string> ids=[];
            foreach(var entry in zip.Entries){
                var path=entry.FullName.Split('/');
                if(path.Length<3||path[0]!="assets"||!Storage.Asset(entry.Name))continue;
                if(path.Any(part=>part is "" or "." or ".." || part.EndsWith('.') || part.EndsWith(' ') ||
                    part.IndexOfAny(Path.GetInvalidFileNameChars())>=0)) throw new InvalidDataException("Invalid project path");
                if(!ids.TryGetValue(path[1],out var key))ids[path[1]]=key=Json.Id();
                string dest=Path.Combine(Store.Folder(key),Path.Combine(path[2..]));
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                entry.ExtractToFile(dest);
            }
            foreach(var l in doc["layers"]!.AsArray()){
                if((string?)l!["asset"] is not {} asset)continue;
                var parts=asset.Split('/');
                if(parts.Length!=2||!ids.TryGetValue(parts[0],out var key)) throw new InvalidDataException("Missing asset");
                string name=Uri.UnescapeDataString(parts[1]);
                if(name!=Path.GetFileName(name)||!File.Exists(Path.Combine(Store.Folder(key),name)))throw new InvalidDataException("Missing asset");
                l["asset"]=key+"/"+Uri.EscapeDataString(name);
            }
            string? jpeg=null;
            if(zip.GetEntry("thumbnail.jpg") is {Length: < 350000} thumb){
                using var bytes=new MemoryStream();
                using var data=thumb.Open();
                data.CopyTo(bytes);
                jpeg=Convert.ToBase64String(bytes.ToArray());
            }
            return (doc,jpeg);
        });
        Project(new(){["value"]=document.doc,["jpeg"]=document.jpeg});
        Send(new{openProject=State.Items[0].Id});
    }
}
