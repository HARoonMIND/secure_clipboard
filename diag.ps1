Add-Type @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public class W32 {
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr parent, EnumProc cb, IntPtr l);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
}
'@
$target = (Get-Process SecureClipboard -ErrorAction SilentlyContinue).Id
Write-Host "SecureClipboard pid: $target"
$lines = New-Object System.Collections.Generic.List[string]
$cb = { param($h,$l)
  $sb = New-Object System.Text.StringBuilder 256
  [W32]::GetWindowText($h, $sb, 256) | Out-Null
  $cn = New-Object System.Text.StringBuilder 256
  [W32]::GetClassName($h, $cn, 256) | Out-Null
  [W32]::IsWindowVisible($h) | Out-Null
  $vis = [W32]::IsWindowVisible($h)
  $procId = 0
  [W32]::GetWindowThreadProcessId($h, [ref]$procId) | Out-Null
  $lines.Add("$h pid=$procId vis=$vis title='$($sb.ToString())' class='$($cn.ToString())'") | Out-Null
  return $true
}
[W32]::EnumWindows($cb, [IntPtr]::Zero) | Out-Null
$lines | Where-Object { $_ -match "pid=$target " } | ForEach-Object { Write-Host "TOP: $_" }
