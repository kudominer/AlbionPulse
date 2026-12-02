param(
    [Parameter(Mandatory = $true)]
    [string]$SourceImage,

    [Parameter(Mandatory = $true)]
    [string]$OutputDir
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing

function New-RoundedRectPath {
    param([float]$X, [float]$Y, [float]$W, [float]$H, [float]$Radius)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $Radius * 2.0
    $path.AddArc($X, $Y, $d, $d, 180, 90)
    $path.AddArc($X + $W - $d, $Y, $d, $d, 270, 90)
    $path.AddArc($X + $W - $d, $Y + $H - $d, $d, $d, 0, 90)
    $path.AddArc($X, $Y + $H - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Resize-PngBytes {
    param([System.Drawing.Bitmap]$MasterBitmap, [int]$Size)
    $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        try {
            $g.Clear([System.Drawing.Color]::Transparent)
            $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $g.DrawImage($MasterBitmap, 0, 0, $Size, $Size)
        }
        finally {
            $g.Dispose()
        }

        $ms = New-Object System.IO.MemoryStream
        try {
            $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
            return $ms.ToArray()
        }
        finally {
            $ms.Dispose()
        }
    }
    finally {
        $bmp.Dispose()
    }
}

function Write-BigEndianUInt32 {
    param([System.IO.BinaryWriter]$Writer, [uint32]$Value)
    $bytes = [BitConverter]::GetBytes($Value)
    if ([BitConverter]::IsLittleEndian) {
        [Array]::Reverse($bytes)
    }
    $Writer.Write($bytes)
}

if (-not (Test-Path $SourceImage)) {
    throw "Source image not found: $SourceImage"
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

$src = New-Object System.Drawing.Bitmap($SourceImage)
try {
    # Detect bounding box of the gold rounded-square frame so we crop away the dark outer margin
    $minX = $src.Width
    $minY = $src.Height
    $maxX = 0
    $maxY = 0

    for ($y = 0; $y -lt $src.Height; $y++) {
        for ($x = 0; $x -lt $src.Width; $x++) {
            $c = $src.GetPixel($x, $y)
            if ($c.R -gt 130 -and ($c.R - $c.B) -gt 45) {
                if ($x -lt $minX) { $minX = $x }
                if ($x -gt $maxX) { $maxX = $x }
                if ($y -lt $minY) { $minY = $y }
                if ($y -gt $maxY) { $maxY = $y }
            }
        }
    }

    if ($maxX -le $minX -or $maxY -le $minY) {
        $minX = 0; $minY = 0; $maxX = $src.Width - 1; $maxY = $src.Height - 1
    }

    $boxW = $maxX - $minX + 1
    $boxH = $maxY - $minY + 1
    $side = [Math]::Max($boxW, $boxH)
    $cx = ($minX + $maxX) / 2.0
    $cy = ($minY + $maxY) / 2.0
    $cropX = [int][Math]::Max(0, [Math]::Round($cx - $side / 2.0))
    $cropY = [int][Math]::Max(0, [Math]::Round($cy - $side / 2.0))
    $side = [int][Math]::Min($side, [Math]::Min($src.Width - $cropX, $src.Height - $cropY))

    $cornerRatio = 0.205
    Write-Host ("Detected frame: ({0},{1}) {2}x{2}, cornerRatio={3:F3}" -f $cropX, $cropY, $side, $cornerRatio)

    $masterSize = 512
    # Scale cropped frame first, then fill rounded path via TextureBrush for smooth anti-aliased alpha corners
    $scaled = New-Object System.Drawing.Bitmap($masterSize, $masterSize, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $master = New-Object System.Drawing.Bitmap($masterSize, $masterSize, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $gs = [System.Drawing.Graphics]::FromImage($scaled)
        try {
            $gs.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
            $gs.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $gs.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
            $gs.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $destRect = New-Object System.Drawing.Rectangle(0, 0, $masterSize, $masterSize)
            $srcRect = New-Object System.Drawing.Rectangle($cropX, $cropY, $side, $side)
            $gs.DrawImage($src, $destRect, $srcRect, [System.Drawing.GraphicsUnit]::Pixel)
        }
        finally {
            $gs.Dispose()
        }

        $g = [System.Drawing.Graphics]::FromImage($master)
        try {
            $g.Clear([System.Drawing.Color]::Transparent)
            $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

            $radius = [float]($masterSize * $cornerRatio)
            $clipPath = New-RoundedRectPath -X 2 -Y 2 -W ($masterSize - 4) -H ($masterSize - 4) -Radius $radius
            $brush = New-Object System.Drawing.TextureBrush($scaled)
            try {
                $g.FillPath($brush, $clipPath)
            }
            finally {
                $brush.Dispose()
                $clipPath.Dispose()
            }
        }
        finally {
            $g.Dispose()
        }

        # 1. Save 512x512 PNG
        $pngPath = Join-Path $OutputDir 'albionpulse.png'
        $master.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
        Write-Host "Saved PNG: $pngPath"

        # 2. Save multi-size Windows ICO (embedded PNG frames)
        $icoSizes = @(16, 24, 32, 48, 64, 128, 256)
        $icoFrames = @()
        foreach ($sz in $icoSizes) {
            $icoFrames += ,@($sz, (Resize-PngBytes -MasterBitmap $master -Size $sz))
        }

        $icoPath = Join-Path $OutputDir 'albionpulse.ico'
        $fsIco = [System.IO.File]::Create($icoPath)
        try {
            $bw = New-Object System.IO.BinaryWriter($fsIco)
            $bw.Write([uint16]0) # Reserved
            $bw.Write([uint16]1) # Icon type
            $bw.Write([uint16]$icoFrames.Count)

            $offset = [uint32](6 + 16 * $icoFrames.Count)
            foreach ($frame in $icoFrames) {
                $sz = [int]$frame[0]
                [byte[]]$data = $frame[1]
                $dimByte = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
                $bw.Write($dimByte) # Width
                $bw.Write($dimByte) # Height
                $bw.Write([byte]0)  # Color palette
                $bw.Write([byte]0)  # Reserved
                $bw.Write([uint16]1)  # Color planes
                $bw.Write([uint16]32) # Bits per pixel
                $bw.Write([uint32]$data.Length)
                $bw.Write($offset)
                $offset += [uint32]$data.Length
            }

            foreach ($frame in $icoFrames) {
                [byte[]]$data = $frame[1]
                $bw.Write($data)
            }
            $bw.Flush()
        }
        finally {
            $fsIco.Dispose()
        }
        Write-Host "Saved ICO: $icoPath"

        # 3. Save Apple ICNS (embedded PNG chunks)
        $icnsEntries = @(
            @('icp4', 16),
            @('icp5', 32),
            @('icp6', 64),
            @('ic07', 128),
            @('ic08', 256),
            @('ic09', 512)
        )
        $icnsChunks = @()
        $totalLength = [uint32]8
        foreach ($entry in $icnsEntries) {
            $code = [string]$entry[0]
            $sz = [int]$entry[1]
            [byte[]]$pngBytes = Resize-PngBytes -MasterBitmap $master -Size $sz
            $icnsChunks += ,@($code, $pngBytes)
            $totalLength += [uint32](8 + $pngBytes.Length)
        }

        $icnsPath = Join-Path $OutputDir 'albionpulse.icns'
        $fsIcns = [System.IO.File]::Create($icnsPath)
        try {
            $bw = New-Object System.IO.BinaryWriter($fsIcns)
            $bw.Write([System.Text.Encoding]::ASCII.GetBytes('icns'))
            Write-BigEndianUInt32 -Writer $bw -Value $totalLength
            foreach ($chunk in $icnsChunks) {
                $code = [string]$chunk[0]
                [byte[]]$data = $chunk[1]
                $bw.Write([System.Text.Encoding]::ASCII.GetBytes($code))
                Write-BigEndianUInt32 -Writer $bw -Value ([uint32](8 + $data.Length))
                $bw.Write($data)
            }
            $bw.Flush()
        }
        finally {
            $fsIcns.Dispose()
        }
        Write-Host "Saved ICNS: $icnsPath"
    }
    finally {
        $scaled.Dispose()
        $master.Dispose()
    }
}
finally {
    $src.Dispose()
}
