# LumaDesk

A local Windows 11 live wallpaper manager for ARM64 and x64. It uses WPF, Win32, SQLite and Microsoft Edge WebView2. The packaged builds include .NET 10 and the matching WebView2 loader. This PC already has the Evergreen WebView2 Runtime. No Steam, account, network service or subscription is required.

![LumaDesk on the test laptop](docs/evidence/home.png)

## Version 0.2.1 • Ultra video

The ARM64 build supports the original 4096 × 2304 HEVC source at its own cadence. With the manager exited, launching LumaDesk.exe with `--tray --apply-ultra "C:\path\video.mp4"` imports the file, sets its native source preference, 1× playback, looping, Ultra and a 60 FPS limit, then records a short local measurement in Logs/ultra-playback.jsonl. Subsequent ordinary launches restore the assignment. See [desktop measurements](docs/PERFORMANCE.md#ultra-on-the-active-desktop).

## Version 0.2 • 4K and adaptive playback

Use **Performance** to inspect the source, actual display surface, frame timing, decoder, application CPU, memory and GPU activity. **Settings** includes separate battery and saver limits plus per-effect quality. The first launch upgrades the global preference to 3840 × 2160, 60 FPS, High and adaptive. It changes the previous default pause on battery saver to a 24 FPS limit. Existing playback speed, media, assignments, monitor overrides and effects stay in the library. A slower source or playback speed yields fewer new frames.

The [test report](docs/PERFORMANCE.md) includes the measured ARM64 results and the [development status](docs/DEVELOPMENT_STATUS.md) tracks coverage. To activate a side-by-side update, exit the older copy from the notification area and open the updated LumaDesk shortcut. Closing the window alone keeps the engine in the tray.

## Start here

1. On the Snapdragon laptop, run [LumaDesk for ARM64](artifacts/win-arm64/LumaDesk.exe) in its extracted directory, or run [the per-user installer](artifacts/LumaDesk-Setup-win-arm64.exe). Keep the files together. The installer is unsigned. It installs under `%LOCALAPPDATA%\Programs\LumaDesk` and creates a Start menu shortcut.
2. Select **All displays**, **Span displays** or one display. Choose an included landscape and **Apply wallpaper**, or import your own files. A single HTML or glTF file imports supporting files from its containing directory. Give it a dedicated folder.
3. **Attached** means Explorer accepted the surface and the renderer signaled readiness. Reveal the desktop to check visibility on your shell. If the shell layout is unavailable, choose a card and **Preview**. The preview is a separate test window.
4. Close the manager to leave the renderer in the tray. Double-click the tray icon or launch the app again to reopen it. **Stop wallpaper** clears the active assignment. **Exit** stops LumaDesk and reveals Windows' original background.
5. Enable **Settings → Start with Windows** to restore the saved assignments at sign-in. Startup is opt-in. Sound is muted initially. Fullscreen pause is enabled initially.

## Library and creation

- Use **My Wallpapers** for type filters, names, favorites, tags and Trash. **Explore Local Library** filters by category. Use **Import folder** for batches or drop local files on the manager. A directory with index.html is treated as a web project.
- Open **Effects** on an item. Use **Preview changes**, then **Save changes**. Named presets are local. The original source stays unchanged.
- Under **Monitor Manager** select a screen in the arrangement. Returning to **All displays** or **Span displays** uses an independent assignment. Select the appropriate mode before starting a playlist.
- In **Playlists**, add tracks with durations in seconds. Drag rows or use the arrow buttons. Use any number of clock rules, including 06:00, 12:00, 18:00 and 22:00. A rule holds until the next one. Solar rules take latitude and longitude and use Windows local time. Matching light/dark rules take priority.
- In **Wallpaper Studio**, add library assets or generated layers. Select a layer, set properties, then add a key. Scrub, change the properties and add a second key. Save creates a reusable library item. Reopen it through **Edit in Studio**. **Export** creates a portable .luma archive. Import it with **Open .luma**. The audio visualizer uses an explicitly imported file. There is no microphone or desktop recording.
- **Settings → Local storage** can copy the library or designate a trusted previous backup for the next launch. Exit from the tray before reopening. To remove an installation, turn off sign-in startup, exit, then remove the installed application directory and any LumaDesk shortcuts. Your library is separate.

## Build and test

Use Windows with the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). The helper uses the workspace SDK when present. The first restore requires NuGet packages. Subsequent application use is offline.

```powershell
.\scripts\dev.ps1 build
.\scripts\dev.ps1 run --project tests
node tests/scene.cjs
node tests/pacing.cjs
node tests/effects.cjs
.\scripts\publish.ps1
```

The optional interactive Windows test runs a Debug build in an isolated library, changes its live surface temporarily and kills its own renderer to test recovery. Close existing instances first. Run `scripts/smoke.ps1` with the workspace SDK. It uses a separate test-only FFmpeg executable under .tools/testcodec when present. Without it the video and animated fixtures are skipped. The installer can verify extraction with `--verify`. Set `LUMADESK_RELEASE_CHECK=1` before publishing to exercise both installed-format apps with temporary libraries.

The bundled Three.js viewer is already built. To rebuild it, install three 0.180.0 and esbuild 0.25.12 under .tools/studio, point NODE_PATH to that node_modules directory and bundle scripts/models.mjs to src/View/Player/models.js in IIFE format. The MIT license is beside the bundle.

See [development status and test evidence](docs/DEVELOPMENT_STATUS.md), [architecture](docs/ARCHITECTURE.md), [storage](docs/DATABASE.md), [rendering](docs/RENDERING.md) and [security](docs/SECURITY.md).
