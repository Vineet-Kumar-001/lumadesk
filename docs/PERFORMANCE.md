# LumaDesk 0.2.1 • ARM64 playback report

## Ultra on the active desktop

The original **4096 × 2304** HEVC Main MP4 ran at **1× speed, Ultra, 60 FPS** with automatic looping, mute and adaptive power control. Its managed copy matched the source file digest. The direct compositor used a **2880 × 1620** surface on the 120 Hz internal panel. WebView2 reported VDAVideoDecoder with the platform flag set. The process group's GPU video-decode engine averaged 39.85% utilization.

Across [18 live samples](evidence/ultra-4096.csv), the submitted frame count advanced by 1,032 over 17.20 seconds of presentation time. That gives **60.00 FPS** and **16.67 ms** mean frame time. Browser drops stayed at zero. Normalized CPU averaged 2.06% and summed working sets averaged 838 MiB including instrumentation and WebView2. This short on-battery measurement reports video submissions to the compositor. Physical scanout and extended stability were not measured for this source.

The adaptive controller detected memory pressure. Unfiltered video has no intermediate scaling canvas, so it retained Ultra while WebView2 used the lower memory target. The separate preflight test also averaged 60.00 FPS. The current desktop sample replaces the earlier VP9 results for this assignment.

## Earlier 0.2.0 comparison

On this Snapdragon X Elite laptop the release build presented a **3840 × 2160 H.264 source at 59.98 FPS** at fixed High quality. The wallpaper surface was **2880 × 1620**, matching the internal display. WebView2 reported **D3D11VideoDecoder** with the platform flag set. The Adreno GPU's video decode engine was active. The 60 FPS preference corresponds to a 16.67 ms budget. Frames were counted at browser submission to the compositor. Verifying every physical panel scan would require independent display instrumentation.

## Measured results on battery

| Workload | Rate / s | Mean ms | Drops / frames | CPU | Working MiB | GPU |
|---|---:|---:|---:|---:|---:|---:|
| Old H.264 canvas · High | 59.94 | 16.68 | 1 / 1393 | 2.90% | 912.2 | 48.36% |
| H.264 direct · High, first run | 59.98 | 16.67 | 0 / 1396 | 2.07% | 809.9 | 48.73% |
| H.264 adaptive · five minutes | 59.95 | 16.68 | 6 / 17960 | 1.54% | 376.8 | 48.55% |
| H.264 direct · High, release | 59.98 | 16.67 | 6 / 1413 | 1.99% | 813.7 | 49.01% |
| VP9 · 0.6×, zoom before fix | 34.83 | 28.71 | 30 / 531 | 2.80% | 708.6 | 26.04% |
| H.264 software · 640 × 360 | 30.03 | 33.30 | 0 / 272 | 2.59% | 537.0 | 1.90% |
| H.264 adaptive · release | 60.00 | 16.67 | 5 / 1424 | 1.86% | 711.8 | 48.58% |
| Fullscreen geometry · paused | — | — | — | 1.06% | 316.1 | 6.36% |
| Fullscreen return | 60.00 | 16.67 | 0 / 183 | 1.53% | 495.4 | 49.60% |
| Sleep flag · paused | — | — | — | 0.94% | 502.7 | 8.28% |
| Wake flag · return | 47.29 | 21.15 | 14 / 65 | 3.92% | 487.1 | 63.87% |
| 24 FPS limit · canvas | 23.83 | 41.97 | 206 / 343 | 1.20% | 474.4 | 41.33% |
| 4K PNG · held | — | — | — | 0.54% | 269.4 | 0.02% |
| WebP · 640 × 360 | 28.97 | 34.52 | — | 2.01% | 689.6 | 3.06% |
| Local HTML | 60.00 | 16.67 | — | 1.44% | 447.9 | 4.47% |
| WebGL2 | 60.00 | 16.67 | — | 2.68% | 569.0 | 16.25% |
| VP9 WebM · 1920 × 1080 | 60.00 | 16.67 | 8 / 577 | 2.05% | 517.2 | 13.80% |
| VP9 · 1×, zoom before fix | 38.81 | 25.76 | 208 / 590 | 2.58% | 767.2 | 29.29% |
| VP9 · 1×, no effects | 59.79 | 16.73 | 3 / 850 | 1.99% | 786.8 | 28.27% |
| VP9 · 1×, zoom repeat before fix | 46.04 | 21.72 | 250 / 848 | 2.95% | 730.8 | 28.14% |
| VP9 · 0.6× after fix | 36.02 | 27.77 | 0 / 510 | 1.91% | 585.1 | 20.16% |
| VP9 · 1× after fix | 60.00 | 16.67 | 0 / 870 | 2.21% | 733.0 | 26.17% |

Rates for direct video are presented frames. The old renderer, the capped canvas and animated WebP count draws. HTML and WebGL count page animation callbacks. These fixtures animate a transform or clear a WebGL2 surface. Their callback rate cannot establish the cost of complex shaders or verify physical presentation. Timing fluctuations around sample boundaries can produce a measured rate just above nominal. The still image has no animation loop. A dash indicates an inapplicable or unavailable value.

### What changed

The original renderer drew a full video frame into a canvas on each callback. The new direct path lets WebView2 handle presentation and aspect fitting. The older comparison used the previous player and effects files in the same measurement harness. It counted canvas submissions, so its timing describes a different stage of the pipeline. Both short comparisons targeted 60 FPS on High. Average normalized CPU fell from **2.90% to 1.99%**, and the summed working set from **912 to 814 MiB**. The average of reported P95 intervals moved from **25.15 to 17.16 ms**. The busiest app GPU engine stayed near **49%**. Video decode remains the largest measured GPU cost.

These sequential runs sampled different foreground loads. System CPU averaged 38.6% in the baseline and 25.8% during the final High run. Changes in system pressure and caching affect the numbers. The earlier direct run recorded 0 additional video drops. The final High run recorded 6 additional drops and 12 cumulatively including startup. The evidence does not establish a reduction in drop count. A lower presentation limit can intentionally skip frames and leave native-rate decode work active.

### The selected VP9 wallpaper

The local 4K/60 file was tested muted with the saved slow zoom effect. At 0.6× playback, the natural cadence is about 36 FPS. The initial zoom run averaged **34.83 FPS** with 30 browser drops in 531 frames. At normal speed the first test with zoom fell to 38.82 FPS as available memory reached 724 MiB. A second comparison on the installed build gave **59.79 FPS** without effects and **46.04 FPS** with zoom. Both averaged about 91–92% system RAM use. This exposed a problem with transforming the full video surface.

Adaptive mode now suspends those transforms under severe pressure. It also detects persistent slow playback with zoom relative to source rate and playback speed. The dashboard signals when motion effects are held. In the installed build, with zoom still configured at 39 and motion held under pressure, **0.6× achieved 36.02 FPS** with 0 additional drops in 510 frames. At **1× the same VP9 clip achieved 60.00 FPS** with 0 additional drops in 870 frames. Both runs used D3D11VideoDecoder, Medium effective quality and a 60 FPS target. These are short post-warmup samples. They do not guarantee a constant 60 FPS with all effects active. These runs used a separate library. The live assignment, zoom and playback speed were left alone. For full-speed motion, use **Settings → Playback → Playback speed → 1.0**. The **Performance** page explains the effective target and any temporary reduction.

### Five-minute adaptive run

A 300-second loop test of the optimized 4K H.264 path recorded 293 samples over 299.38 seconds. The meter reset once between samples. The analysis skips that boundary and counts 17,827 submitted frames across 297.35 seconds of valid intervals. The mean was **59.95 FPS**, or **16.68 ms**. Browser counters increased by 6 drops in 17,960 frames, from 12 at the first sample to 18 at the last. The sample included the laptop's normal background workload. System memory use averaged 92.74%. The effective setting was Medium for the entire sample under pressure, while direct video retained the native surface and 60 FPS limit.

| Process group | High CPU | High working MiB | Adaptive CPU | Adaptive working MiB |
|---|---:|---:|---:|---:|
| Manager | 0.673% | 185.6 | 0.426% | 122.1 |
| Wallpaper host | 0.149% | 63.3 | 0.039% | 59.9 |
| WebView2 | 1.168% | 564.7 | 1.079% | 194.8 |

Working sets declined from 716.33 to 327.90 MiB, with a 791.03 MiB peak. Private bytes grew from 550.73 to 576.47 MiB, an increase of **25.74 MiB**. Memory pressure can trim resident pages while private allocations grow. This short soak cannot establish long-term memory stability or battery life. It preceded final refinements to rolling statistics, source-rate estimation and effect handling. The High and adaptive runs were repeated separately. The last change only affects video motion effects. The selected zoom wallpaper and the dashboard were retested in the installed build.

## Other checks and limits

- The controller identified the Qualcomm Adreno X1-85 through ANGLE with Direct3D 11. WebGL2 used that adapter. The WebGL query cannot certify each browser compositing or CSS operation. Both 4K video formats selected the platform D3D11 decoder. A small H.264 fixture with hardware decode disabled only for the test process selected FFmpegVideoDecoder with the platform flag false. No external codec is needed by the app. Software 4K/60 and hardware-independent 3D rendering remain unverified.
- The hidden monitor-sized window triggered suspension in all four fullscreen samples. Media time and video counters held during the pause. After return the sample averaged 60.00 FPS. The sleep flag also suspended the controller in three of three samples. The brief wake phase averaged only 47.29 FPS during 92.55% system CPU utilization. It covered just two samples. Physical sleep, an actual fullscreen game, a second display, mixed DPI, extended thermal behavior and energy consumption were not exercised. Sleep and wake in this report refer to injected application policy flags. The laptop stayed awake and on battery. Saver preferences and recovery hysteresis passed automated tests.
- The 4K still was retained on an idle image layer. The wallpaper host averaged 0.00% CPU, WebView2 averaged 0.155%, and the instrumented manager averaged 0.388%. The profiler continues polling while measuring. In the tray, the normal engine skips idle load sampling when no recovery is pending.
- The manager uses a separate process group for WebView2, including its renderer and GPU processes. CPU is normalized over all logical processors. Working memory sums working sets and may count shared pages repeatedly. Private bytes are separately recorded. GPU is the highest active PDH engine summed over the measured process IDs at each sample. GPU figures are independent of system-wide percentages. Do not add individual GPU engine percentages.
- Tests ran on a Windows 11 ARM64 Snapdragon X Elite X1E78100 with 16 GB RAM, one 2880 × 1620 120 Hz display and Adreno X1-85. The existing wallpaper and foreground apps were left running. Test windows used a separate desktop surface and private data root. The existing app contributes to system load and is excluded from the test process totals. An early trial responded to the manager wake message and switched content mid-test. That trial was discarded. The test process now ignores those messages and validates the wallpaper ID throughout each phase.
- Native PE checks verified the ARM64 app, host, WebView2 loader, runtime, D3D11, DXGI, Media Foundation, Windows SQLite and PDH. JavaScript assets run inside WebView2. The separate x64 FFmpeg fixture generator is absent from the runtime and installers. Both unsigned installers passed extraction and payload checks. See [hashes](evidence/installers.txt).

## Evidence and reproduction

See the [dashboard capture](evidence/dashboard.png), [per-sample CSV](evidence/samples.csv), [summary data](evidence/performance.json), [changed files](CHANGES-0.2.md), [rendering design](RENDERING.md) and [development status](DEVELOPMENT_STATUS.md). Raw data excludes user file names, paths and process identifiers. The rate uses cumulative frame and time differences within continuous segments. Drop counts use differences between the first and last samples, excluding startup. The reported P95 column in the JSON averages sampled P95 values, so it is distinct from a single percentile over the whole recording.

Use PowerShell from the project directory with the workspace SDK and a test-only FFmpeg executable in .tools/testcodec. The test surface runs on the desktop. Run each profile separately. The dashboard test creates an unshown WebView2 controller. The optional user profile takes a local media path in LUMADESK_LOCAL_PROBE and imports a test copy. The summary accepts optional labels before an equals sign.

~~~powershell
.\scripts\publish.ps1
.\scripts\perf-fixtures.ps1
foreach ($mode in 'baseline','video','soak','suite','software','dashboard') {
    .\scripts\measure.ps1 -Mode $mode
}
# Supply the printed profile directories for a new report.
node scripts/summarize.cjs artifacts/profile-baseline-EXAMPLE artifacts/profile-video-EXAMPLE
~~~
