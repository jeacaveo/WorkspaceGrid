# WorkspaceGrid

A lightweight Windows 11 utility that maps native virtual desktops onto a configurable **2D workspace grid**. Navigate with keyboard shortcuts and move the active window to another workspace while following it.

> **Status: experimental prototype.** The application uses Windows virtual desktop functionality exposed through an external native DLL. It has not been validated across Windows 11 builds, and the latest changes have not been independently compiled or integration-tested. Use at your own risk, especially before distributing it.

## Features

- Six layouts: **2×2, 2×3, 3×2, 2×4, 4×2, 3×3** (rows × columns).
- **2×2** on first launch; selected layout persists across restarts.
- Direct, non-modal keyboard navigation. No activation mode.
- Move the foreground window to an adjacent workspace **and follow it**.
- Hard stops at grid edges. No wraparound.
- Automatically uses the desktops Windows currently has. Unavailable grid cells are shown in parentheses and cannot be selected.
- A centered HUD on the monitor containing the mouse pointer, hidden **one second after the navigation arrow is released**.
- Layout selection and Exit from the system tray.

WorkspaceGrid does **not** modify Windows Task View, create or delete desktops, or rearrange their native order. It interprets Windows' existing linear desktop order as a row-major grid.

## Keyboard shortcuts

| Shortcut | Action |
| --- | --- |
| `Ctrl + Win + Left` | Move one cell left |
| `Ctrl + Win + Right` | Move one cell right |
| `Ctrl + Win + Up` | Move one cell up |
| `Ctrl + Win + Down` | Move one cell down |
| `Ctrl + Win + Shift + Arrow` | Move the foreground window in that direction **and follow** |

Windows 11 normally uses `Ctrl + Win + Left/Right` for linear virtual desktop switching. WorkspaceGrid installs a low-level keyboard hook to intercept those combinations for grid-aware navigation. If the app is not running, Windows' native behavior applies.

## How layouts work

Desktops are numbered from left to right, then top to bottom. For a **2×2** layout, the first row contains desktops 1 and 2, and the second contains 3 and 4. For **3×3**, the rows contain 1–3, 4–6, and 7–9.

If Windows has **four desktops** and you select **3×3**, desktops 1–4 remain available. Positions 5–9 are unavailable until you create more desktops in Windows. For example, Down from desktop 1 goes to desktop 4; Down from desktop 2 is blocked because desktop 5 does not exist. Switching layouts never creates or deletes desktops.

If you switch to a layout that excludes your current desktop (for example, switching to 2×2 while on desktop 7), navigation reports **Outside configured grid**. Switch to an included desktop using Windows Task View or select a larger layout.

## Change the startup layout

1. Right-click the **WorkspaceGrid** icon in the system tray (use the `^` hidden-icons menu if necessary).
2. Select one of the six layouts.
3. The choice is saved immediately and restored on the next launch.

Settings are stored in:

```text
%LocalAppData%\WorkspaceGrid\settings.json
```

Example:

```json
{
  "Rows": 3,
  "Columns": 3
}
```

If the file is missing or invalid, WorkspaceGrid falls back to 2×2. Delete the file to reset the startup layout.

## Requirements

- Windows 11, x64, with native virtual desktops.
- **.NET 10 SDK** to build from source.
- A compatible `VirtualDesktopAccessor.dll` placed next to the published executable for desktop detection, switching, and moving windows.

**Compatibility warning:** The project was developed against a Windows 11 **26H2 / build 26300.10251** use case, but the DLL's compatibility with that exact build has **not been verified**. A library using undocumented Windows COM interfaces may fail or crash after Windows updates. The DLL is not bundled in this repository.

Upstream DLL project: [Ciantic/VirtualDesktopAccessor](https://github.com/Ciantic/VirtualDesktopAccessor). If you redistribute its DLL, include its applicable license and copyright notices.

## Installation

1. Download the latest portable ZIP from GitHub Releases.
2. Extract it to a folder of your choice.
3. Run `WorkspaceGrid.exe`.

No installation or .NET runtime setup is required.

WorkspaceGrid runs in the system tray.
Right-click its icon to change layouts or exit.

**Compatibility:** Tested on Windows 11 26H2
(Build 26300.10251). Other builds are unverified.

**Note:** Windows SmartScreen may display a warning
because the executable is not code-signed.

## Build from source

From the repository root, using PowerShell on Windows:

```powershell
dotnet build src/WorkspaceGrid/WorkspaceGrid.csproj -c Release
```

Publish a portable, self-contained Windows x64 executable:

```powershell
dotnet publish src/WorkspaceGrid/WorkspaceGrid.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false -o dist
```

The output is under `dist/`. Copy a **verified compatible** `VirtualDesktopAccessor.dll` alongside `WorkspaceGrid.exe`, then launch the executable. The .NET runtime is bundled in the self-contained publish, but the virtual desktop DLL remains a separate native dependency.

## Creating a Release

1. Publish the application using the command above.
2. Package the executable and required runtime files.
3. Include VirtualDesktopAccessor.dll and its license notice.
4. Include LICENSE and README.md.
5. Create a versioned ZIP.
6. Create a GitHub Release with the matching version tag.
7. Upload the ZIP and mark the release as a pre-release.

Example:
- Tag: v0.1.0-beta
- Asset: WorkspaceGrid-v0.1.0-beta-win-x64.zip

## Exit

Right-click the system tray icon and select **Exit**. `Ctrl+C` in the shell does not necessarily stop this background Windows application.

If the tray is inaccessible, use Task Manager or:

```powershell
Stop-Process -Name WorkspaceGrid -Force
```

Prefer the tray Exit command so the keyboard hook is unregistered cleanly.

## Testing checklist

- [ ] Check all four directions and hard boundaries in 2×2.
- [ ] Try all six layouts with fewer desktops than grid cells.
- [ ] Create/remove a desktop in Task View and check that available cells update.
- [ ] Switch desktops in Task View, then navigate with WorkspaceGrid.
- [ ] Test `Ctrl + Win + Shift + Arrow` with Notepad and confirm Follow.
- [ ] Check that the HUD centers on the intended monitor and hides one second after release.
- [ ] Change layouts, restart the application, and verify the saved default.
- [ ] Test rapid shortcuts, multiple monitors, and sleep/resume.
- [ ] Confirm the tray Exit restores native Windows keyboard behavior.

## Known limitations

- Windows virtual desktop integration relies on undocumented interfaces via the native DLL; Windows build compatibility must be checked before release.
- Focus behavior after moving windows can vary by application and Windows version.
- The HUD uses the monitor containing the **mouse pointer**, which may differ from the monitor containing the active window.
- Some pinned, elevated, shell, or special application windows may not be movable.
- The current prototype has no installer, automatic updater, or signed release binary.

## License

MIT is the intended project license. Add the full MIT license text in a root `LICENSE` file before publishing; retain separate third-party notices when distributing third-party binaries.
