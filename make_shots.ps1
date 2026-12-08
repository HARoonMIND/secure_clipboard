# Capture screenshots of the SecureClipboard popup for sharing.
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class U32 {
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
  public struct RECT { public int Left, Top, Right, Bottom; }
}
"@

function Click-At([int]$x, [int]$y) {
  [U32]::SetCursorPos($x, $y) | Out-Null
  Start-Sleep -Milliseconds 120
  [U32]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)  # left down
  Start-Sleep -Milliseconds 60
  [U32]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)  # left up
}

function Get-PopupHwnd([uint32]$targetPid) {
  $found = [IntPtr]::Zero
  $cb = { param($h,$l)
    $p = 0
    [U32]::GetWindowThreadProcessId($h, [ref]$p) | Out-Null
    if ($p -eq $targetPid -and [U32]::IsWindowVisible($h)) {
      $r = New-Object U32+RECT
      [U32]::GetWindowRect($h, [ref]$r) | Out-Null
      $w = $r.Right - $r.Left; $hh = $r.Bottom - $r.Top
      if ($w -gt 300 -and $w -lt 800 -and $hh -gt 400 -and $hh -lt 1000) {
        $script:found = $h
      }
    }
    return $true
  }
  $foundVar = $null
  [U32]::EnumWindows($cb, [IntPtr]::Zero) | Out-Null
  return $script:found
}

function Get-WinRect($hwnd) {
  $r = New-Object U32+RECT
  [U32]::GetWindowRect($hwnd, [ref]$r) | Out-Null
  return $r
}

function Shot-Window($hwnd, $path, [int]$pad = 30) {
  $r = Get-WinRect $hwnd
  $w = $r.Right - $r.Left + $pad * 2
  $h = $r.Bottom - $r.Top + $pad * 2
  $bmp = New-Object System.Drawing.Bitmap $w, $h
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.CopyFromScreen($r.Left - $pad, $r.Top - $pad, 0, 0, $bmp.Size)
  $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose(); $bmp.Dispose()
  Write-Host "saved $path ($w x $h)"
}

# 1. fresh start: kill old instance and wipe the demo data dir
Get-Process SecureClipboard -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
$dataDir = Join-Path $env:LOCALAPPDATA "SecureClipboard"
if (Test-Path $dataDir) { Remove-Item $dataDir -Recurse -Force }

$exe = Join-Path $PSScriptRoot "publish_demo\SecureClipboard.exe"
$env:SC_DEMO = "1"
Start-Process $exe
$proc = $null
foreach ($i in 1..30) {
  Start-Sleep -Seconds 1
  $proc = Get-Process SecureClipboard -ErrorAction SilentlyContinue
  if ($proc) { break }
}
if (-not $proc) { throw "app did not start" }
Start-Sleep -Seconds 4   # let the clipboard listener fully initialize

# 2. feed the clipboard some demo items (each copy -> history entry)
Set-Clipboard "Team standup moved to 9:30am tomorrow"
Start-Sleep -Milliseconds 900
Set-Clipboard 'Invoice #4471 - $1,240 due Friday'
Start-Sleep -Milliseconds 900

# an image item
$img = New-Object System.Drawing.Bitmap 260, 120
$g = [System.Drawing.Graphics]::FromImage($img)
$g.Clear([System.Drawing.Color]::FromArgb(30, 60, 114))
$f = New-Object System.Drawing.Font("Segoe UI", 14)
$g.DrawString("Screenshot", $f, [System.Drawing.Brushes]::White, 20, 20)
$g.DrawString("captured image", $f, [System.Drawing.Brushes]::LightGray, 20, 60)
[System.Windows.Forms.Clipboard]::SetImage($img)
$g.Dispose()
Start-Sleep -Milliseconds 900

Set-Clipboard "don't forget to submit the timesheet"
Start-Sleep -Milliseconds 900
Set-Clipboard "Tr0ub4dor!xQ9"   # password-shaped -> suggestion banner
Start-Sleep -Milliseconds 900

# 3. open the popup: move cursor mid-screen then press real Ctrl+Alt+V
[U32]::SetCursorPos(960, 500) | Out-Null
[U32]::keybd_event(0x11, 0, 0, [UIntPtr]::Zero)  # Ctrl down
[U32]::keybd_event(0x12, 0, 0, [UIntPtr]::Zero)  # Alt down
[U32]::keybd_event(0x56, 0, 0, [UIntPtr]::Zero)  # V down
Start-Sleep -Milliseconds 80
[U32]::keybd_event(0x56, 0, 2, [UIntPtr]::Zero)  # V up
[U32]::keybd_event(0x12, 0, 2, [UIntPtr]::Zero)  # Alt up
[U32]::keybd_event(0x11, 0, 2, [UIntPtr]::Zero)  # Ctrl up
Start-Sleep -Seconds 2
$popup = Get-PopupHwnd ([uint32]$proc.Id)
if ($popup -eq [IntPtr]::Zero) { throw "popup window not found" }
Write-Host "popup hwnd: $popup"

# 3b. drop a solid-color backdrop right under the popup for clean edges
$r0 = Get-WinRect $popup
$bd = New-Object System.Windows.Forms.Form
$bd.FormBorderStyle = 'None'
$bd.ShowInTaskbar = $false
$bd.BackColor = [System.Drawing.Color]::FromArgb(24, 24, 34)
$bd.StartPosition = 'Manual'
$bd.Bounds = New-Object System.Drawing.Rectangle(($r0.Left - 60), ($r0.Top - 60),
  ($r0.Right - $r0.Left + 120), ($r0.Bottom - $r0.Top + 120))
$bd.Show()
Start-Sleep -Milliseconds 300
[U32]::SetWindowPos($bd.Handle, $popup, 0, 0, 0, 0, 0x0001 -bor 0x0002) | Out-Null
Start-Sleep -Milliseconds 300

# 4. screenshot 1: popup with suggestion banner
Shot-Window $popup (Join-Path $PSScriptRoot "screenshots\1_popup.png") -pad 55

# 5. click "Save as secret" in the banner -> item becomes locked/masked
$r = Get-WinRect $popup
$scale = ($r.Right - $r.Left) / 440.0
# banner is ~4th row; "Save as secret" sits right side of it
$bx = $r.Left + [int](310 * $scale)
$by = $r.Top  + [int](140 * $scale)
Click-At $bx $by
Start-Sleep -Seconds 1

# 6. screenshot 2: secret item masked in the list
Shot-Window $popup (Join-Path $PSScriptRoot "screenshots\2_secret.png") -pad 55

# 7. click the Secure tab (lock icon, second chip at top)
$tx = $r.Left + [int](62 * $scale)
$ty = $r.Top + [int](62 * $scale)
Click-At $tx $ty
Start-Sleep -Milliseconds 700
Shot-Window $popup (Join-Path $PSScriptRoot "screenshots\3_secure_tab.png") -pad 55

# 8. done - close app and backdrop
$bd.Close()
$proc.Kill()
Write-Host "done"
