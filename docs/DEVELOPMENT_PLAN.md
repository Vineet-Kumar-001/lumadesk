# Development plan

1. Inspect Windows and dependencies. Build the local repository, WPF manager, trusted view, import flow and tests.
2. Attach an isolated renderer behind the icon view. Check visible pixels, pause, playback, tray lifetime and restoration.
3. Extend playback to animations, isolated web projects and adjustable effects.
4. Reconcile stable monitor assignments, span and mirroring against current geometry.
5. Add power and fullscreen policies, measurements and host recovery.
6. Add persisted sequences, randomization and local clock rules.
7. Share the renderer with a layer, keyframe and particle editor. Bundle local 3D support.
8. Publish both architectures, inspect binaries, exercise Windows integration and document outstanding checks.

Build and run relevant tests at each gate. Keep the Windows shell, startup entries and existing user wallpaper intact during testing. Track measured results separately from implementation in DEVELOPMENT_STATUS.md.
