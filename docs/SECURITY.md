# Local content boundaries

Only the packaged management document at https://ui.invalid/index.html receives the command bridge. Navigation and popups are restricted. Additional file objects are accepted for drag-and-drop. The separate player has no host objects or WebMessage bridge. Each imported HTML project uses its own WebView2 profile. Only the project folder is mapped for untrusted web content. Imported HTML cannot navigate to a different top-level URL, spawn a new WebView, download files, start external protocols or request device permissions.

The host supplies the entry document with a restrictive content security policy and filters resource requests. The project origin is https://project.invalid. Keep scripts, styles, texture files, fonts and other assets local. Bundle dependencies that normally load from CDNs. Frames, workers, plugins, form posts and external connections are blocked by policy. Browser and OS components may independently perform their normal servicing. These safeguards do not constitute a hardened VM. Avoid malicious projects and keep WebView2 updated. JavaScript can still consume resources. Pausing arbitrary pages cooperatively throttles animation frames and media. Other timers or custom audio graphs may continue.

For local web projects use a dedicated folder containing index.html. An optional wallpaper.json file can specify defaults.

```json
{"name":"My local scene","properties":{"color":"#ad9bff","intensity":40,"speed":20,"text":"Evening"}}
```

Read `window.luma.properties` and listen for the `lumachange` event. The event detail includes properties, fps, paused, speed and volume. Read normalized pointer positions from mousemove events. No host database path or desktop keystrokes are supplied.

The importer skips reparse points and only copies recognized media and web asset extensions. Keep HTML and glTF in folders containing only the resources you intend to share with that project. Source folders can contain unrelated allowed assets. A portable project ZIP stores relative asset paths. Import validates paths, assigns new folder IDs and limits archive size. Open only trusted libraries when restoring backups. A backup is a full local database, not a sandboxed import.

Manager-to-host communication uses randomly named current-user-only named pipes, bounded frames, command validation and timeouts. Running arbitrary code as the same Windows user is outside the threat model. The optional Windows startup entry is under the current user Run key. LumaDesk has no general-purpose shell execution endpoint or internet service.
