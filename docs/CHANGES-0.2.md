# LumaDesk 0.2 changed files

ARM64 0.2.1 adds src/App/Ultra.cs, updates the tray, display policy, profile runner, adaptive controller, tests and measurement script, and adds docs/evidence/ultra-4096.csv. Unfiltered video retains Ultra under memory pressure.

| Location | Files added or updated | Purpose |
|---|---|---|
| Root | Directory.Build.props, README.md | Release version, configuration and activation |
| src/Core | Adaptive.cs, Models.cs, Protocol.cs | Load and power policy, one-time preferences, renderer telemetry |
| src/App | Displays.cs, GpuCounters.cs, LibraryViewModel.cs, Policies.cs, Program.cs, Resources.cs, Supervisor.cs, Tray.cs | Physical surfaces, CPU and GPU samples, process attribution, manager lifetime, host reuse and power events |
| src/App | DashboardProbe.cs, ProfileRun.cs, Smoke.cs | Isolated dashboard, performance profiles and integration checks |
| src/Host | Desktop.cs, Program.cs, Telemetry.cs, Web.cs | Desktop positioning, suspension, media events, WebGL diagnostics and HTML scheduling |
| src/View | controls.js, desk.js, index.html, performance.css, performance.js, power.js, studio.js | Dashboard, thumbnail loading, adaptive limits, individual effect controls and Studio settings |
| src/View/Player | effects.js, pacing.js, player.html, player.js, projects.js, scene.js | Direct video presentation, frame statistics, capped canvas, effect cost, scene and media lifetime |
| tests | Program.cs, pacing.cjs, effects.cjs, legacy/effects.js, legacy/player.js | Migration, controller, timing and reference renderer checks |
| scripts | install-update.ps1, measure.ps1, perf-fixtures.ps1, summarize.cjs | Per-user deployment, reproducible benchmarks and summaries |
| docs | CHANGES-0.2.md, DATABASE.md, DEVELOPMENT_STATUS.md, PERFORMANCE.md, RENDERING.md | Design, results, limitations and reproduction |
| docs/evidence | dashboard.png, pages.json, installers.txt, effects.txt, pacing.txt, performance.json, samples.csv, studio.txt, unit.txt, win-arm64-architecture.txt, win-x64-architecture.txt | Local test evidence and release checks |

The ARM64 and x64 app folders, archives and installers are generated under artifacts. Temporary media, test libraries, the reference player and external fixture generator are excluded from release payloads.
