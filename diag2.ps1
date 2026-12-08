Add-Type @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public class W32 {
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern uint SendInput(uint n, INPUT[] p, int cb);
  public struct RECT { public int Left, Top, Right, Bottom; }
  [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public INPUTUNION u; }
  [StructLayout(LayoutKind.Explicit)] public struct INPUTUNION { [FieldOffset(0)] public KEYBDINPUT ki; }
  [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort vk; public ushort scan; public uint flags; public uint time; public IntPtr extra; }
  public static INPUT Key(ushort vk, bool up) {
    var i = new INPUT(); i.type = 1;
    i.u.ki.vk = vk; i.u.ki.scan = 0; i.u.ki.flags = up ? 2u : 0u; i.u.ki.time = 0; i.u.ki.extra = IntPtr.Zero;
    return i;
  }
}
'@

function List-Win($pid0) {
  $lines = New-Object System.Collections.Generic.List[string]
  $cb = { param($h,$l)
    $sb = New-Object System.Text.StringBuilder 256; [W32]::GetWindowText($h,$sb,256) | Out-Null
    $cn = New-Object System.Text.StringBuilder 256; [W32]::GetClassName($h,$cn,256) | Out-Null
    $vis = [W32]::IsWindowVisible($h)
    $p = 0; [W32]::GetWindowThreadProcessId($h,[ref]$p) | Out-Null
    $r = New-Object W32+RECT; [W32]::GetWindowRect($h,[ref]$r) | Out-Null
    $lines.Add("$h pid=$p vis=$vis rect=$($r.Left),$($r.Top),$($r.Right),$($r.Bottom) title='$($sb.ToString())' class='$($cn.ToString())'") | Out-Null
    return $true }
  [W32]::EnumWindows($cb, [IntPtr]::Zero) | Out-Null
  $lines | Where-Object { $_ -match "pid=$pid0 " }
}

$proc = Get-Process SecureClipboard -ErrorAction SilentlyContinue
if (-not $proc) { Start-Process "D:\workspace\experiments\secure_clipboard\publish\SecureClipboard.exe"; Start-Sleep 6; $proc = Get-Process SecureClipboard }
Write-Host "pid: $($proc.Id)"

Write-Host "--- before ---"
List-Win $proc.Id | ForEach-Object { Write-Host $_ }

[U32]::SetCursorPos(960, 500) | Out-Null
$keys = @([W32]::Key(0x11,$false), [W32]::Key(0x12,$false), [W32]::Key(0x56,$false),
          [W32]::Key(0x56,$true),  [W32]::Key(0x12,$true),  [W32]::Key(0x11,$true))
[W32]::SendInput($keys.Count, $keys, [System.Runtime.InteropServices.Marshal]::SizeOf([type][W32+INPUT])) | Out-Null
Start-Sleep -Seconds 2

Write-Host "--- after ---"
List-Win $proc.Id | ForEach-Object { Write-Host $_ }
