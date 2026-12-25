# LumaDesk architecture

The Windows session owns one WPF application. Closing its window hides the manager and releases its WebView. A tray service, SQLite repository, policy timer and process supervisor remain running until Exit. A CommunityToolkit view model publishes immutable snapshots to a bundled WebView2 view. Only the trusted management document may send commands. Dialogs, shell integration and state transitions live in C#. The library, editor and renderer run without HTTP servers.

One child process per active target runs a WinForms native child window and WebView2. This isolates renderer crashes and allows independent DPI, playback and profile settings. Commands use private, randomly named, current-user-only pipes. A watchdog reconciles intended assignments with live displays. A stopped process cannot strand a persistent change to Windows wallpaper settings. A separate preview window is available if Explorer hosting fails.

On this Windows 11 build we found Progman with WS_EX_NOREDIRECTIONBITMAP, a layered SHELLDLL_DefView with SysListView32, and a child WorkerW. Insert our layered child below the icon view and above WorkerW. Older shells may use a following top-level WorkerW. Check placement and first frame separately. Never infer actual screen visibility from a successful SetParent. See [shell layout discussion](https://github.com/lively-community/lively/issues/2074).

Use Windows SQLite through Microsoft.Data.Sqlite.Core and the winsqlite3 provider. Explicit SQL keeps transactions and schema upgrades visible. Store file-backed media separately from database metadata. Use isolated origins for imported projects, allow only permitted assets and disable privileged bridges. Follow [Microsoft WebView2 security guidance](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/security).

Target .NET 10 LTS and win-arm64 first. Ship self-contained, including one matching WebView2 loader per architecture. Use the installed Evergreen Runtime. Validate PE headers and actual playback on the target machine. Avoid a separate native decoder distribution unless codec testing warrants one.
