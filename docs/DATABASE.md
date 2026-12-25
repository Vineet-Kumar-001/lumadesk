# Storage

The default library is `%LOCALAPPDATA%\LumaDesk`. Settings/location.txt can point at a local copy. Each installation can share this per-user location. Windows' native winsqlite3 library is loaded by SQLitePCLRaw.provider.winsqlite3 and Microsoft.Data.Sqlite.Core. No external server runs.

The five SQLite tables have a text key and a JSON payload. Writes that change the whole session use one transaction. Thumbnail metadata updates affect one wallpaper. This is a denormalized model for a single-user library. Large collections will incur more serialization work during session saves.

| Table | Contents |
| --- | --- |
| Wallpaper | Name, entry file, type, bytes, duplicate digest, dimensions, duration, category, tags, favorite, added and last used dates, soft-delete flag, effects and optional project |
| UserSettings | Appearance, display mode and target, playback, performance migration version, preferred source size, FPS and quality, separate battery and saver caps, per-effect quality, shortcuts, presets and startup preference |
| MonitorAssignment | Monitor interface path or shared mode key, wallpaper, disabled state, quality, volume and FPS overrides |
| Playlist | Ordered items with duration, order mode, repeat, active target, index, shuffle bag and next due time |
| Schedule | Local start time or event, target, wallpaper or playlist, manual coordinates |

Project layers include asset references and keyframes. They live inside the wallpaper record and in Wallpapers/<id>/project.json. The last editor draft is Projects/Autosave.json. Assets are local copies under Wallpapers/<id>. Thumbnails are JPEGs under Thumbnails. Browser profile data is in Cache and rolling manager logs are under Logs. Deleting moves an item to logical Trash. This preserves files referenced by existing projects. Duplicates in Trash can be restored.

**Backup** takes a session snapshot and copies Wallpapers, Thumbnails, Projects and Presets. Finish imports before copying and avoid editing during the copy. Cache, logs and the Windows sign-in registry entry are excluded. Switching location takes effect after Exit. Keep the old copy until the new one has been checked. If a drive is disconnected, reconnect it or remove Settings/location.txt in the default library to return to the original location.
