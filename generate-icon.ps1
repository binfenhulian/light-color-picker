# Generates src/app.ico (a PNG-compressed icon) matching the runtime tray glyph:
# a rainbow disc with a white crosshair. Used as the exe's Win32 icon.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$size = 256
$bmp = New-Object System.Drawing.Bitmap $size, $size
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

$pad = 16
$rect = New-Object System.Drawing.Rectangle $pad, $pad, ($size - 2*$pad), ($size - 2*$pad)

$lg = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::Red), ([System.Drawing.Color]::Blue), 45.0
$blend = New-Object System.Drawing.Drawing2D.ColorBlend
$blend.Colors = @(
    [System.Drawing.Color]::Red,
    [System.Drawing.Color]::Yellow,
    [System.Drawing.Color]::Lime,
    [System.Drawing.Color]::Cyan,
    [System.Drawing.Color]::Blue,
    [System.Drawing.Color]::Magenta
)
$blend.Positions = @(0.0, 0.2, 0.4, 0.6, 0.8, 1.0)
$lg.InterpolationColors = $blend
$g.FillEllipse($lg, $rect)

$penW = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 16.0
$cx = $size / 2
$g.DrawLine($penW, $cx, ($pad + 30), $cx, ($size - $pad - 30))
$g.DrawLine($penW, ($pad + 30), $cx, ($size - $pad - 30), $cx)

$penEdge = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(60,60,60)), 4.0
$g.DrawEllipse($penEdge, $rect)
$g.Dispose()

# Save the bitmap as PNG into memory.
$ms = New-Object System.IO.MemoryStream
$bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
$png = $ms.ToArray()
$ms.Dispose(); $bmp.Dispose()

# Wrap the PNG in a single-entry ICO container (Vista+ supports PNG-compressed icons).
$out = Join-Path $PSScriptRoot 'src\app.ico'
$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0)      # reserved
$bw.Write([UInt16]1)      # type = icon
$bw.Write([UInt16]1)      # image count
$bw.Write([Byte]0)        # width  (0 => 256)
$bw.Write([Byte]0)        # height (0 => 256)
$bw.Write([Byte]0)        # palette
$bw.Write([Byte]0)        # reserved
$bw.Write([UInt16]1)      # color planes
$bw.Write([UInt16]32)     # bits per pixel
$bw.Write([UInt32]$png.Length)  # image size
$bw.Write([UInt32]22)     # offset (6 header + 16 entry)
$bw.Write($png)
$bw.Flush(); $bw.Close(); $fs.Close()
Write-Host "Wrote $out ($($png.Length) bytes PNG)"
