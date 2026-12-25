using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace LumaDesk;

public sealed class Storage(string root)
{
    static Storage() => SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
    public string Root => root;
    public string Media => Path.Combine(root, "Wallpapers");
    public string Folder(string id) => Guid.TryParseExact(id,"N",out _) ? Path.Combine(Media,id)
        : throw new InvalidDataException("Invalid item identifier.");
    public string Thumb(string id) => Path.Combine(root,"Thumbnails", Path.GetFileName(Folder(id))+".jpg");

    SqliteConnection Connect()
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource = Path.Combine(root,"library.db"), Pooling = false
        }.ConnectionString);
        db.Open();
        return db;
    }
    static readonly string[] Tables = ["Wallpaper","UserSettings","MonitorAssignment","Playlist","Schedule"];
    public Session Load()
    {
        foreach(var name in new[]{"Wallpapers","Projects","Cache","Thumbnails","Logs","Presets","Settings"})
            Directory.CreateDirectory(Path.Combine(root,name));
        using var db=Connect();
        using var cmd=db.CreateCommand();
        cmd.CommandText="PRAGMA journal_mode=WAL;"+string.Concat(Tables.Select(t=>
            $"CREATE TABLE IF NOT EXISTS {t}(Id TEXT PRIMARY KEY, Data TEXT NOT NULL);"));
        cmd.ExecuteNonQuery();
        Dictionary<string,T> Rows<T>(string table)
        {
            cmd.CommandText=$"SELECT Id,Data FROM {table} ORDER BY rowid";
            using var rows=cmd.ExecuteReader();
            Dictionary<string,T> result=[];
            while(rows.Read()) result.Add(rows.GetString(0),Json.Read<T>(rows.GetString(1)));
            return result;
        }
        return new Session {
            Items=Rows<Wallpaper>("Wallpaper").Values.ToList(),
            Settings=Rows<Preferences>("UserSettings").GetValueOrDefault("user")??new(),
            Assignments=Rows<Assignment>("MonitorAssignment"),
            Playlists=Rows<Playlist>("Playlist").Values.ToList(),
            Schedules=Rows<Rule>("Schedule").Values.ToList()
        };
    }
    public void SaveItem(Wallpaper item)
    {
        using var db=Connect();
        using var cmd=db.CreateCommand();
        cmd.CommandText="UPDATE Wallpaper SET Data=$data WHERE Id=$id";
        cmd.Parameters.AddWithValue("$data",Json.Pack(item));
        cmd.Parameters.AddWithValue("$id",item.Id);
        cmd.ExecuteNonQuery();
    }
    public void Save(Session state)
    {
        using var db=Connect();
        using var tx=db.BeginTransaction();
        using var cmd=db.CreateCommand();
        cmd.Transaction=tx;
        cmd.CommandText=string.Concat(Tables.Select(t=>$"DELETE FROM {t};"));
        cmd.ExecuteNonQuery();
        cmd.Parameters.Add("$id",SqliteType.Text);
        cmd.Parameters.Add("$data",SqliteType.Text);
        void Insert<T>(string table,string key,T value)
        {
            cmd.CommandText=$"INSERT INTO {table} VALUES($id,$data)";
            cmd.Parameters[0].Value=key;
            cmd.Parameters[1].Value=Json.Pack(value);
            cmd.ExecuteNonQuery();
        }
        foreach(var w in state.Items) Insert("Wallpaper",w.Id,w);
        Insert("UserSettings","user",state.Settings);
        foreach(var (id,a) in state.Assignments) Insert("MonitorAssignment",id,a);
        foreach(var p in state.Playlists) Insert("Playlist",p.Id,p);
        for(int i=0;i<state.Schedules.Count;i++) Insert("Schedule",i.ToString(),state.Schedules[i]);
        tx.Commit();
    }

    public static string? Kind(string file) => Path.GetExtension(file).ToLowerInvariant() switch {
        ".png" or ".jpg" or ".jpeg" or ".bmp" or ".svg" => "Image",
        ".gif" or ".webp" => "Animation",
        ".mp4" or ".webm" or ".mov" or ".avi" or ".mkv" => "Video",
        ".html" or ".htm" => "Web",
        ".glb" or ".gltf" => "Model",
        ".mp3" or ".wav" or ".ogg" or ".m4a" => "Audio",
        _ => null
    };
    public static bool Asset(string file) => Kind(file)!=null || Path.GetExtension(file).ToLowerInvariant() is
        ".json" or ".bin" or ".css" or ".js" or ".mjs" or ".woff" or ".woff2" or ".ttf" or ".wasm" or ".avif" or ".hdr" or ".ktx2";

    public static IEnumerable<string> Files(string path)
    {
        if(File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) yield break;
        if(!Directory.Exists(path)){ if(Kind(path)!=null) yield return path; yield break; }
        string index=Path.Combine(path,"index.html");
        if(File.Exists(index)){yield return index; yield break;}
        foreach(var entry in Directory.EnumerateFileSystemEntries(path))
            foreach(var file in Files(entry)) yield return file;
    }

    public Wallpaper? Import(string path, HashSet<string> hashes)
    {
        path=Path.GetFullPath(path);
        string kind=Kind(path) ?? throw new InvalidDataException("Unsupported media type.");
        string parent=Path.GetDirectoryName(path)!;
        string id=Json.Id(), folder=Folder(id), name=Path.GetFileNameWithoutExtension(path);
        bool bundle=kind=="Web" || path.EndsWith(".gltf",StringComparison.OrdinalIgnoreCase);
        if(bundle && ((parent.Equals(root,StringComparison.OrdinalIgnoreCase)||parent.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)) ||
            root.StartsWith(parent+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Import a dedicated project directory outside the LumaDesk data folder.");
        if(File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Links cannot be imported.");
        if(bundle && name.Equals("index",StringComparison.OrdinalIgnoreCase)) name=Path.GetFileName(parent);
        var files=bundle ? Directory.EnumerateFiles(parent,"*",new EnumerationOptions{
            RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.System,
            IgnoreInaccessible=false
        }).Where(Asset).Order(StringComparer.Ordinal).Take(4097).ToArray() : [path];
        if(files.Length>4096) throw new IOException("Choose a smaller project directory.");
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long bytes=0;
        if(bundle) hash.AppendData(Encoding.UTF8.GetBytes(Path.GetFileName(path)));
        var buffer=new byte[128*1024];
        bool keep=false;
        try
        {
            foreach(string file in files)
            {
                string relative=Path.GetRelativePath(parent,file);
                if(bundle) hash.AppendData(Encoding.UTF8.GetBytes(relative+"\0"));
                var target=Path.Combine(folder,relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                using var source=File.OpenRead(file);
                using var copy=File.Open(target,FileMode.CreateNew,FileAccess.Write);
                if(bundle) hash.AppendData(BitConverter.GetBytes(source.Length));
                int count;
                while((count=source.Read(buffer))>0)
                {
                    hash.AppendData(buffer,0,count);
                    copy.Write(buffer,0,count);
                    bytes+=count;
                }
            }
            if(!File.Exists(Path.Combine(folder,Path.GetFileName(path)))||bytes==0)
                throw new InvalidDataException("Empty or unavailable file.");
            string digest=Convert.ToHexString(hash.GetHashAndReset());
            if(!hashes.Add(digest)) return null;
            var wallpaper=new Wallpaper(id,name,kind,Path.GetFileName(path),digest,bytes);
            string manifest=Path.Combine(folder,"wallpaper.json");
            if(kind=="Web"&&File.Exists(manifest)&&new FileInfo(manifest).Length<=65536){
                try{
                    var meta=Json.Read<JsonObject>(File.ReadAllText(manifest));
                    if(meta["name"] is JsonValue title&&title.TryGetValue<string>(out var text))wallpaper=wallpaper with {Name=text};
                    if(meta["properties"] is JsonObject properties) wallpaper.Effects=properties.DeepClone().AsObject();
                }catch(System.Text.Json.JsonException){ /* optional metadata */ }
            }
            keep=true;
            return wallpaper;
        }
        finally { if(!keep && Directory.Exists(folder)) Directory.Delete(folder,true); }
    }
}
