# Workspace Grid (experimental source preview)

Target: Windows 11 26H2, OS build 26300.10251. **Not verified on this build.**

## Status
This is a source implementation, **not a tested portable executable**. It uses .NET 10 WinForms and an **optional** VirtualDesktopAccessor.dll bridge. No AutoHotkey. The bridge is necessary for direct desktop enumeration/switching and Follow. It is **not bundled** because compatibility with build 26300.10251 is unknown. Never assume a DLL tested on 25H2 is safe on 26H2.

## Build on Windows
Install .NET 10 SDK. From repository root:

```powershell
dotnet build src/WorkspaceGrid/WorkspaceGrid.csproj -c Release
dotnet run --project src/WorkspaceGrid/WorkspaceGrid.csproj
```

For a portable self-contained build:

```powershell
dotnet publish src/WorkspaceGrid/WorkspaceGrid.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false -o dist
```

Copy a **verified compatible** VirtualDesktopAccessor.dll alongside WorkspaceGrid.exe if available. This is a third-party native dependency; the portable EXE embeds .NET but not this optional bridge.

## Controls
Alt+Space toggles mode (may conflict with the Windows system menu). H/J/K/L or arrows navigate; Shift+H/J/K/L moves the remembered foreground window and follows; 1-9 jump; Esc/Enter exit. Tray right-click selects 2x2, 2x3, 3x2, 2x4, 4x2, 3x3. Edges hard-stop. No desktop creation or deletion.

## Important limitations before testing
- **Build 26300.10251 compatibility is unconfirmed.** A DLL failure may crash the process because it calls undocumented COM. Test only in a disposable Windows VM or after creating a restore point, and do not use production windows for initial trials.
- The app intentionally disables desktop operations if the DLL is absent. No native shortcut fallback is implemented because it cannot guarantee sync.
- Window focus restoration after Follow and unusual app windows require Windows testing. Foreground window is captured when mode is entered, so changing focus during the mode will not change the target window.
- This preview has no signed binaries, installer, CI, or automated Windows integration test suite. Do not distribute as stable.
- The low-level hook is process-local and exits with the app; tray Exit or Esc releases it. Alt+Space registration may fail when reserved.

## First validation
1. Run on Windows with **no DLL**: verify tray, mode disabled, and clean exit.
2. Validate the native bridge separately against build 26300.10251, using a disposable VM. Verify GetDesktopCount, GetCurrentDesktopNumber, GoToDesktopNumber, MoveWindowToDesktopNumber with Notepad.
3. With verified DLL, create 9 desktops manually. Test each layout and boundaries, external Task View switching, and Follow with Notepad.
4. Test rapid inputs, lock/unlock, Explorer restart, mixed-DPI displays and window types before distribution.

Reference: https://github.com/Ciantic/VirtualDesktopAccessor (MIT; include its license if distributing its DLL).
