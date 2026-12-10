# Renders Images\appicon.ico — the app icon (exe, taskbar, Start-menu
# shortcut, windows). Same blue-tile + padlock design as make_icons.ps1
# but on a transparent background. PNG-compressed frames (Vista+).
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot "Images"

function New-LogoPng([int]$size) {
    $bmp = [System.Drawing.Bitmap]::new($size, $size)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias

    # Rounded accent tile
    $m = [int]($size * 0.04)
    $r = [int]($size * 0.22)
    $rect = [System.Drawing.Rectangle]::new($m, $m, $size - 2 * $m, $size - 2 * $m)
    $tile = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $tile.AddArc($rect.X, $rect.Y, $r, $r, 180, 90)
    $tile.AddArc($rect.Right - $r, $rect.Y, $r, $r, 270, 90)
    $tile.AddArc($rect.Right - $r, $rect.Bottom - $r, $r, $r, 0, 90)
    $tile.AddArc($rect.X, $rect.Bottom - $r, $r, $r, 90, 90)
    $tile.CloseFigure()
    $accent = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(0x4C, 0x8D, 0xFF))
    $g.FillPath($accent, $tile)

    # Padlock
    $s = $size / 100.0
    $cx = $size / 2.0; $cy = $size / 2.0 + 2 * $s
    $white = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
    $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::White, [single](7.0 * $s))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawArc($pen, [single]($cx - 15 * $s), [single]($cy - 30 * $s),
               [single](30 * $s), [single](34 * $s), 180, 180)
    $g.FillRectangle($white, [single]($cx - 22 * $s), [single]($cy - 3 * $s),
                     [single](44 * $s), [single](32 * $s))
    $hole = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(0x4C, 0x8D, 0xFF))
    $g.FillEllipse($hole, [single]($cx - 5 * $s), [single]($cy + 8 * $s),
                   [single](10 * $s), [single](10 * $s))

    $ms = [System.IO.MemoryStream]::new()
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    return ,$ms.ToArray()
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$frames = @()
foreach ($s in $sizes) { $frames += , (New-LogoPng $s) }

$ms = [System.IO.MemoryStream]::new()
$bw = [System.IO.BinaryWriter]::new($ms)
$bw.Write([uint16]0)                      # reserved
$bw.Write([uint16]1)                      # type: icon
$bw.Write([uint16]$frames.Count)          # image count
$offset = 6 + 16 * $frames.Count
for ($i = 0; $i -lt $frames.Count; $i++) {
    $dim = [byte]$(if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] })
    $bw.Write($dim)                       # width
    $bw.Write($dim)                       # height
    $bw.Write([byte]0)                    # palette
    $bw.Write([byte]0)                    # reserved
    $bw.Write([uint16]1)                  # planes
    $bw.Write([uint16]32)                 # bpp
    $bw.Write([uint32]$frames[$i].Length) # data size
    $bw.Write([uint32]$offset)            # data offset
    $offset += $frames[$i].Length
}
foreach ($f in $frames) { $bw.Write($f) }
$bw.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $out "appicon.ico"), $ms.ToArray())
$bw.Dispose()
Write-Host "wrote $out\appicon.ico ($($ms.Length) bytes)"
