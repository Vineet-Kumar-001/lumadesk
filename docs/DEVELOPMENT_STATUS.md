# LumaDesk 0.2.1 development status

**Active ARM64 update.** The running desktop used the original 4096 × 2304 HEVC source at 1× speed, Ultra quality and a 60 FPS limit. The installed renderer reported 1,032 presentations over 17.20 seconds with zero video drops. The surface measured 2880 × 1620. See [Ultra measurements](PERFORMANCE.md#ultra-on-the-active-desktop). The updated manager and host started from the verified per-user ARM64 installation. The x64 release remains at 0.2.0.

**Personal ARM64 release.** See the [performance report](PERFORMANCE.md), [sample log](evidence/samples.csv), [dashboard](evidence/dashboard.png) and [measured summaries](evidence/performance.json). The 0.2 tests were run on the Snapdragon laptop with the previous application still active. Earlier functional checks are preserved in the [0.1 test log](evidence/windows-test.txt). Tested means the specific check in the row ran. Implemented and In progress identify gaps.

## Acceptance checklist

| # | Feature | Status | Evidence and known limitations |
|---|---|---|---|
| 1 | Windows 11 installation | Tested | Both unsigned installers extracted successfully. The ARM64 release was installed alongside the previous version. All 515 files and three existing or requested shortcuts were verified. The 0.2.1 update replaced the previous active manager after a library backup. |
| 2 | No Steam | Tested | Both standalone apps started directly. |
| 3 | Offline operation | Implemented | Local assets, packages and SQLite. No network-disconnected test. |
| 4 | Local images | Tested | SVG import, generated JPEG thumbnails, 2880 × 1620 frame and grayscale output. Other formats use browser decoders. |
| 5 | MP4 and WebM | Tested | 4K/60 H.264 and VP9 MP4, 1080p60 VP9 WebM, pause and resume, forced software H.264 at 360p. MOV, AVI and MKV depend on installed support. |
| 6 | GIF and WebP | Tested | Separate animated fixtures decoded to distinct rendered frames with nonzero frame counters. |
| 7 | Behind desktop icons | Tested | Native ordering and DWM-composed Progman preview contained the test wallpaper. Normal app windows covered the direct desktop sample. |
| 8 | Clickable desktop icons | In progress | All 90 targeted child-window hit tests reached SysListView32. No physical icon launch or Start menu interaction. |
| 9 | Pause and resume | Tested | Media time remained constant during pause and advanced again. Imported JS is cooperative. |
| 10 | Continues after closing manager | Tested | The Windows run released the WPF view before testing playback and recovery. |
| 11 | Reboot restoration | Implemented | Assignment round trip tested. Startup registration is optional. No reboot or user logoff performed. |
| 12 | HTML wallpapers | Tested | Local index.html loaded a separate JS file that changed the rendered background to the expected RGB. No external content needed. |
| 13 | Multiple monitors | Implemented | Single monitor detected at actual physical bounds, refresh rate and DPI. Additional screens and spanning require physical checks. |
| 14 | Individual assignments | Implemented | Database round trip tested. Disconnect, docking and reconnect behavior unverified. |
| 15 | Playlists | Tested | Timed switching, sequential stop and shuffle tested. Random mode and drag reordering need interactive checks. |
| 16 | Scheduling | Tested | Midnight rollover, approximate solar calculation and local clock rule. Theme changes and polar regions need checks. |
| 17 | Fullscreen pause | In progress | A hidden monitor-sized HWND passed native geometry checks. The engine suspended and resumed. Foreground game entry, exclusive fullscreen and anti-cheat compatibility remain untested. |
| 18 | Adjustable FPS | Tested | 60 FPS target and 24 FPS paced canvas tested. Decoder frequency, script timers and physical presentation can differ. |
| 19 | Monitoring | Tested | Real WebView2 dashboard loaded all eight views. Measured manager, host and WebView2 groups, timing, drops, GPU engines, decoder, native output and quality changes. No discharge-rate reading. |
| 20 | Custom projects | Tested | Created and hosted a Studio shape and particle scene with a key. See editor limits below. |
| 21 | Save and reopen | Tested | Studio saved a project, then a new database connection loaded both layers. Cross-machine .luma transfer needs manual verification. |
| 22 | Tray controls | Implemented | Tray lifetime exercised. Individual menu actions and global hotkey conflicts were not all exercised. |
| 23 | No required online service | Implemented | No login, server or cloud API. Preinstalled WebView2 runtime required. |
| 24 | ARM64 build | Tested | ARM64 manager and host ran natively. Both 0.2 packages passed PE checks and extraction. The x64 interactive launch check belongs to 0.1. |
| 25 | Automated tests | Tested | 29 .NET checks, [pacing assertions](evidence/pacing.txt), [transform adaptation](evidence/effects.txt), Node animation tests and Windows profiles. |

## Remaining feature checks

| Area | Status | Details |
|---|---|---|
| UI and library | Tested | All [eight views](evidence/pages.json) produced content. Interactive drag and drop, tag changes, soft-delete restore and theme round trips need further validation. |
| Effect presets | Implemented | Separate per-effect quality ceilings, intensity, preview and presets. Optional heavy filters are curtailed under load. The zoom path was tested with a 4K source. Weather and lens filters need further visual checks. |
| Timeline | Tested | Position, camera and color interpolation, endpoints, seven easing functions and serialization. Manual key placement, scrub and undo workflows need interactive review. |
| 3D and materials | In progress | Rendered a test glTF triangle with an external binary buffer. The viewer supports glTF/GLB assets, embedded materials and textures, transforms, light, spin, shadows and camera controls. No advanced material editor, external compression codecs or environment-map UI. |
| Audio | In progress | Optional local file spectrum, waveform, band response, color sync and particle sync. Live sound and synchronization not tested. No system audio capture. |
| Power management | In progress | Actual battery samples, simulated sleep and wake flags, automatic memory reduction and unit-tested saver limits. No forced physical sleep, power changes or battery life estimates. |
| Recovery | Tested | Deliberately killed one test host and observed a new ready host. Actual Explorer restart and display changes were not forced. |
| Backup, cache and relocation | Implemented | Copy and switch on restart. Only restore trusted local app backups. Manual restore test outstanding. |
| GPU utilization and VRAM telemetry | Tested | Windows GPU engine counters scoped to the app and system, ANGLE on Adreno D3D11, D3D11VideoDecoder for the tested 4K clips and FFmpegVideoDecoder on a small software fixture. |
| Installer servicing | Not started | No signing certificate, automatic updater or registered uninstaller. Manual removal instructions are in the README. |

## Hardware and previous tests

Windows 11 Home Single Language, build 26300, native ARM64, Snapdragon X Elite X1E78100, Adreno X1-85 driver 31.0.137.0. One internal 2880 × 1620 display at 120 Hz and 192 DPI. SDK 10.0.405, .NET runtime 10.0.16, Evergreen WebView2 159.0.4402.78 installed. Windows winsqlite3 and the installed browser executable and pdh.dll all reported ARM64 PE headers. The publish script checks native and platform-specific PE files in both app directories. FFmpeg is an x64 test-fixture generator running separately under emulation. It is absent from the application and installers.

The 0.1 integration log includes deliberate delays, browser startup, file copying, IPC polling, frame capture and a controlled RGB compositor probe. Its original CPU and working set figures exclude browser subprocesses. See [0.2 measurements](PERFORMANCE.md) for the current process scope and timing methodology.

### Historical 0.1 functional run

- The test runner first inspected the loaded management view at 3.94 seconds, after an explicit 3.5 second delay. The manager and host CPU sample was 0% with 241 MiB working set at that instant. This single idle sample excludes Edge processes and cannot predict battery life.
- The grayscale probe detected 19 gray levels. The test surface used RGB (22, 173, 147). Explorer's compositor preview matched 2,635 of 3,600 sample points. All 90 desktop hit tests routed to the icon list. Foreground applications covered all direct screen samples.
- The test submitted MP4 playback at 25.365 seconds and logged a ready frame at 28.430 seconds. This 3.065 second interval includes 1.2 seconds of deliberate wait and polling. Playback time remained 2.2713 seconds across a pause and advanced to 3.8911 seconds after resume. The last sampled presentation rate was 24.4 FPS on the 24 FPS fixture.
- The [ARM64 launch](evidence/win-arm64-check.txt) and [x64 launch](evidence/win-x64-check.txt) logs are historical. Updated 0.2 checks cover [unit tests](evidence/unit.txt), [Studio](evidence/studio.txt), [installer hashes](evidence/installers.txt), [ARM64 binaries](evidence/win-arm64-architecture.txt) and [x64 binaries](evidence/win-x64-architecture.txt).

## Further Windows acceptance checks

1. Apply an image, reveal the desktop, open an icon and open Start. Verify taskbar, shell transparency and behavior after switching desktops.
2. Opt into startup, sign out and back in and check the assignment. Test Explorer restart only when ready to interrupt the shell.
3. Connect a second screen. Assign different wallpapers, mirror, span, rotate, rescale, disconnect and reconnect. Check negative coordinates and audio.
4. Play a video, enter a fullscreen game, return, lock, suspend and resume. Compare CPU, GPU engine, power consumption and decoding with Task Manager on AC and battery.
5. Back up the library. Open a portable project in a spare location and confirm media paths and settings before relying on restoration.
