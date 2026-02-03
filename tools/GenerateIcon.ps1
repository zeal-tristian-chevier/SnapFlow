# SnapFlow Icon Generator
# Run this script to generate the application icon

Add-Type -AssemblyName System.Drawing

function Create-SnapFlowIcon {
    param (
        [int]$Size = 256
    )

    $bitmap = New-Object System.Drawing.Bitmap($Size, $Size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)

    # Enable anti-aliasing
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.Clear([System.Drawing.Color]::Transparent)

    # Scale factor
    $scale = $Size / 32.0

    # Colors
    $primaryColor = [System.Drawing.Color]::FromArgb(0, 122, 204)
    $zoneColor = [System.Drawing.Color]::FromArgb(220, 255, 255, 255)

    # Background
    $bgBrush = New-Object System.Drawing.SolidBrush($primaryColor)
    $radius = [int](6 * $scale)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $rect = New-Object System.Drawing.Rectangle(0, 0, ($Size - 1), ($Size - 1))

    # Rounded rectangle for background
    $path.AddArc($rect.X, $rect.Y, $radius * 2, $radius * 2, 180, 90)
    $path.AddArc($rect.Right - $radius * 2, $rect.Y, $radius * 2, $radius * 2, 270, 90)
    $path.AddArc($rect.Right - $radius * 2, $rect.Bottom - $radius * 2, $radius * 2, $radius * 2, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $radius * 2, $radius * 2, $radius * 2, 90, 90)
    $path.CloseFigure()
    $graphics.FillPath($bgBrush, $path)

    # Zone rectangles
    $zoneBrush = New-Object System.Drawing.SolidBrush($zoneColor)
    $zoneRadius = [int](2 * $scale)
    $padding = [int](4 * $scale)
    $gap = [int](2 * $scale)

    # Top-left zone
    $zoneWidth = [int](11 * $scale)
    $zoneHeight = [int](11 * $scale)
    Draw-RoundedRect $graphics $zoneBrush $padding $padding $zoneWidth $zoneHeight $zoneRadius

    # Top-right zone
    $topRightX = $padding + $zoneWidth + $gap
    Draw-RoundedRect $graphics $zoneBrush $topRightX $padding $zoneWidth $zoneHeight $zoneRadius

    # Bottom zone (full width)
    $bottomY = $padding + $zoneHeight + $gap
    $bottomWidth = [int](24 * $scale)
    Draw-RoundedRect $graphics $zoneBrush $padding $bottomY $bottomWidth $zoneHeight $zoneRadius

    # Cleanup
    $graphics.Dispose()
    $bgBrush.Dispose()
    $zoneBrush.Dispose()
    $path.Dispose()

    return $bitmap
}

function Draw-RoundedRect {
    param (
        $graphics,
        $brush,
        [int]$x,
        [int]$y,
        [int]$width,
        [int]$height,
        [int]$radius
    )

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($x, $y, $radius * 2, $radius * 2, 180, 90)
    $path.AddArc($x + $width - $radius * 2, $y, $radius * 2, $radius * 2, 270, 90)
    $path.AddArc($x + $width - $radius * 2, $y + $height - $radius * 2, $radius * 2, $radius * 2, 0, 90)
    $path.AddArc($x, $y + $height - $radius * 2, $radius * 2, $radius * 2, 90, 90)
    $path.CloseFigure()
    $graphics.FillPath($brush, $path)
    $path.Dispose()
}

# Generate icons at multiple sizes
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$outputDir = Join-Path $scriptDir "..\src\SnapFlow\Assets"
$docsDir = Join-Path $scriptDir "..\docs\images"

# Create directories if they don't exist
if (!(Test-Path $outputDir)) { New-Item -ItemType Directory -Path $outputDir -Force }
if (!(Test-Path $docsDir)) { New-Item -ItemType Directory -Path $docsDir -Force }

# Generate PNG for docs
$logoBitmap = Create-SnapFlowIcon -Size 256
$logoPath = Join-Path $docsDir "logo.png"
$logoBitmap.Save($logoPath, [System.Drawing.Imaging.ImageFormat]::Png)
Write-Host "Created: $logoPath"
$logoBitmap.Dispose()

# Generate ICO file with multiple sizes
$sizes = @(16, 32, 48, 256)
$bitmaps = @()

foreach ($size in $sizes) {
    $bitmaps += Create-SnapFlowIcon -Size $size
}

# Save as ICO
$icoPath = Join-Path $outputDir "icon.ico"

# Create ICO file manually
$ms = New-Object System.IO.MemoryStream

# ICO Header
$writer = New-Object System.IO.BinaryWriter($ms)
$writer.Write([Int16]0)  # Reserved
$writer.Write([Int16]1)  # Type: 1 = ICO
$writer.Write([Int16]$bitmaps.Count)  # Number of images

# Calculate offsets
$headerSize = 6 + (16 * $bitmaps.Count)
$offset = $headerSize

$imageData = @()
foreach ($bmp in $bitmaps) {
    $imgMs = New-Object System.IO.MemoryStream
    $bmp.Save($imgMs, [System.Drawing.Imaging.ImageFormat]::Png)
    $imageData += ,$imgMs.ToArray()
    $imgMs.Dispose()
}

# Write directory entries
for ($i = 0; $i -lt $bitmaps.Count; $i++) {
    $bmp = $bitmaps[$i]
    $data = $imageData[$i]

    $width = if ($bmp.Width -ge 256) { 0 } else { $bmp.Width }
    $height = if ($bmp.Height -ge 256) { 0 } else { $bmp.Height }

    $writer.Write([Byte]$width)
    $writer.Write([Byte]$height)
    $writer.Write([Byte]0)  # Color palette
    $writer.Write([Byte]0)  # Reserved
    $writer.Write([Int16]1)  # Color planes
    $writer.Write([Int16]32) # Bits per pixel
    $writer.Write([Int32]$data.Length)
    $writer.Write([Int32]$offset)

    $offset += $data.Length
}

# Write image data
foreach ($data in $imageData) {
    $writer.Write($data)
}

# Save to file
$fileStream = [System.IO.File]::Create($icoPath)
$ms.WriteTo($fileStream)
$fileStream.Close()
$ms.Dispose()
$writer.Dispose()

Write-Host "Created: $icoPath"

# Cleanup
foreach ($bmp in $bitmaps) {
    $bmp.Dispose()
}

Write-Host ""
Write-Host "Icon generation complete!"
Write-Host "To use the icon, update SnapFlow.csproj to include:"
Write-Host '  <ApplicationIcon>Assets\icon.ico</ApplicationIcon>'
