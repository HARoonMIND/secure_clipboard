# Secure Clipboard

A Windows clipboard manager (like `Win+V`) with a secure section — a C#/WPF
system-tray app, no external dependencies.

## Features

- Global hotkey (default **Ctrl+Alt+V**) opens a clipboard-history popup near
  your cursor, styled like the built-in `Win+V` panel
- Captures **text and images** automatically; newest items stack on top
- Click an item (or press Enter) to paste it into the app you were using
- **Lock** any item to move it into the secure section:
  - masked in the list (`••••••••••`) — use **Show/Hide** to reveal
  - text encrypted in `history.json`, images stored as `.enc` files
  - encryption uses Windows DPAPI (tied to your Windows user, no master
    password needed)
- **Secure** tab shows only locked items
- Pin items to keep them; Clear removes everything unpinned
- Search/filter box, settings window (hotkey, autostart, history limit)
- Lives in the system tray; right-click the icon for Open / Settings / Clear / Exit
- Portable mode self-registers: first run adds a **Start-menu shortcut** and an
  **Uninstall** entry (Settings → Apps → Installed apps) — all per-user, no
  admin needed. MSIX installs get both from Windows automatically.

## Install (MSIX)

Grab `SecureClipboard.msix` and `SecureClipboard.cer` from the latest
[release](https://github.com/HARoonMIND/secure_clipboard/releases). The package
is self-signed, so Windows needs to trust the certificate once (admin prompt):

```powershell
Import-Certificate -FilePath .\SecureClipboard.cer `
    -CertStoreLocation Cert:\LocalMachine\TrustedPeople
Add-AppxPackage .\SecureClipboard.msix
```

Then launch **Secure Clipboard** from the Start menu — it sits in the system
tray and starts with Windows (toggle via Task Manager → Startup apps).

Prefer no installer? The self-contained `SecureClipboard.exe` from the same
release runs standalone.

## Build & run

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows\SecureClipboard.exe
```

Or during development:

```powershell
dotnet run
```

## Publish a single .exe

Fully self-contained single file, native libs bundled and compressed
(~78 MB, works on any Win10/11 x64 machine):

```powershell
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true --self-contained true -o publish
```

Output: `publish\SecureClipboard.exe`

Framework-dependent (needs .NET 10 Desktop Runtime installed):

```powershell
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained false
```

```powershell
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained true
```

## Distribution

- `docs/` — GitHub Pages showcase site (features, screenshots, download
  button). Enable **Settings → Pages → Deploy from branch → main → /docs**.
- `pack_msix_sideload.ps1` — builds `SecureClipboard.msix` +
  `SecureClipboard.cer` signed with a self-signed cert for GitHub-release
  installs.
- `pack_msix.ps1` — builds the unsigned MSIX for Store upload (needs the
  Partner Center identity filled into `Package.appxmanifest`).
- See `STORE.md` for the Microsoft Store submission walkthrough.

## Data location

`%LOCALAPPDATA%\SecureClipboard\`

- `history.json` — item metadata; locked text is stored DPAPI-encrypted
- `images\` — `.png` for normal clips, `.enc` for locked ones
- `settings.json` — hotkey, autostart, limits

## Using Win+V instead of Ctrl+Alt+V

Windows reserves `Win+V` for its own clipboard. To reclaim it for this app:

1. `reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced" /v DisabledHotkeys /t REG_SZ /d "V"`
2. Restart Explorer (or sign out/in)
3. In the app's Settings, click the hotkey box and press **Win+V**

To restore the built-in clipboard, delete the `DisabledHotkeys` value and
restart Explorer again.

## Project layout

| File | Purpose |
|---|---|
| `App.xaml.cs` | Entry point, single-instance mutex, tray icon, hotkey wiring |
| `MessageWindow.cs` | Hidden window receiving `WM_CLIPBOARDUPDATE` + `WM_HOTKEY` |
| `ClipboardHistory.cs` | The item stack: add/dedupe/pin/lock/trim |
| `StorageService.cs` | JSON + image persistence, DPAPI at rest |
| `Dpapi.cs` | CryptProtectData/CryptUnprotectData wrappers |
| `ClipboardIo.cs` | Clipboard read/write with retry |
| `MainWindow.*` | The popup (history list, tabs, search, item actions) |
| `SettingsWindow.*` | Hotkey capture, autostart, history limit |
