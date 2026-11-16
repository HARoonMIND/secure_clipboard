# Generates the MSIX tile/logo images: blue tile + white padlock.
Add-Type -AssemblyName System.Drawing

$out = Join-Path $PSScriptRoot "Images"
New-Item -ItemType Directory -Force -Path $out | Out-Null

function New-Tile([int]$w, [int]$h, [string]$file) {
    $bmp = [System.Drawing.Bitmap]::new($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias

    # Dark canvas
    $bg = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(0x1E, 0x1E, 0x28))
    $g.FillRectangle($bg, 0, 0, $w, $h)
    $bg.Dispose()

    # Rounded accent tile, inset ~8%
    $m = [int]([Math]::Min($w, $h) * 0.08)
    $r = [int]([Math]::Min($w, $h) * 0.18)
    $rect = [System.Drawing.Rectangle]::new($m, $m, $w - 2 * $m, $h - 2 * $m)
    $tile = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $tile.AddArc($rect.X, $rect.Y, $r, $r, 180, 90)
    $tile.AddArc($rect.Right - $r, $rect.Y, $r, $r, 270, 90)
    $tile.AddArc($rect.Right - $r, $rect.Bottom - $r, $r, $r, 0, 90)
    $tile.AddArc($rect.X, $rect.Bottom - $r, $r, $r, 90, 90)
    $tile.CloseFigure()
    $accent = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(0x4C, 0x8D, 0xFF))
    $g.FillPath($accent, $tile)

    # Padlock centered, scaled to the tile
    $s = [Math]::Min($w, $h) / 100.0
    $cx = $w / 2.0; $cy = $h / 2.0
    $white = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
    $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::White, [single](7.0 * $s))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

    # shackle
    $g.DrawArc($pen, [single]($cx - 15 * $s), [single]($cy - 30 * $s),
               [single](30 * $s), [single](34 * $s), 180, 180)
    # body
    $g.FillRectangle($white, [single]($cx - 22 * $s), [single]($cy - 3 * $s),
                     [single](44 * $s), [single](32 * $s))
    # keyhole
    $hole = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(0x4C, 0x8D, 0xFF))
    $g.FillEllipse($hole, [single]($cx - 5 * $s), [single]($cy + 8 * $s),
                   [single](10 * $s), [single](10 * $s))

    $bmp.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    Write-Host "wrote $file"
}

New-Tile 50  50  (Join-Path $out "StoreLogo.png")
New-Tile 44  44  (Join-Path $out "Square44x44Logo.png")
New-Tile 150 150 (Join-Path $out "Square150x150Logo.png")
New-Tile 310 310 (Join-Path $out "Square310x310Logo.png")
New-Tile 310 150 (Join-Path $out "Wide310x150Logo.png")
New-Tile 620 300 (Join-Path $out "SplashScreen.png")
