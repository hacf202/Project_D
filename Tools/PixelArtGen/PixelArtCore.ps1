# PixelArtCore.ps1
# Core pixel-art rendering, strip assembly, QA pixel auditing, metadata and preview generation.
# Uses native .NET System.Drawing for lossless RGBA PNG output on Windows PowerShell 5.1.

Add-Type -AssemblyName System.Drawing

function New-PixelCanvas {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][ValidateRange(1, 2048)][int]$Width,
        [Parameter(Mandatory)][ValidateRange(1, 2048)][int]$Height
    )

    $bmp = New-Object System.Drawing.Bitmap($Width, $Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.Clear([System.Drawing.Color]::FromArgb(0, 0, 0, 0))
    }
    finally {
        $g.Dispose()
    }
    return $bmp
}

function Draw-AsciiLayer {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][System.Drawing.Bitmap]$Canvas,
        [Parameter(Mandatory)][string[]]$Rows,
        [Parameter(Mandatory)][hashtable]$CharMap,
        [int]$OffsetX = 0,
        [int]$OffsetY = 0
    )

    $w = $Canvas.Width
    $h = $Canvas.Height

    for ($ry = 0; $ry -lt $Rows.Count; $ry++) {
        $line = $Rows[$ry]
        if ([string]::IsNullOrEmpty($line)) { continue }
        $py = $ry + $OffsetY
        if ($py -lt 0 -or $py -ge $h) { continue }

        for ($rx = 0; $rx -lt $line.Length; $rx++) {
            $ch = [string]$line[$rx]
            if ($ch -eq '.' -or $ch -eq ' ') { continue }

            $px = $rx + $OffsetX
            if ($px -lt 0 -or $px -ge $w) { continue }

            if (-not $CharMap.ContainsKey($ch)) {
                throw "Unknown palette char '$ch' at row $ry, col $rx."
            }
            $Canvas.SetPixel($px, $py, $CharMap[$ch])
        }
    }
}

function Save-PngLossless {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][System.Drawing.Bitmap]$Bitmap,
        [Parameter(Mandatory)][string]$Path
    )

    $dir = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
    $Bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
}

function Join-SpriteStrip {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][System.Drawing.Bitmap[]]$Frames
    )

    if ($Frames.Count -eq 0) {
        throw "Frames array cannot be empty."
    }

    $cellW = $Frames[0].Width
    $cellH = $Frames[0].Height
    $strip = New-PixelCanvas -Width ($cellW * $Frames.Count) -Height $cellH

    for ($i = 0; $i -lt $Frames.Count; $i++) {
        $f = $Frames[$i]
        if ($f.Width -ne $cellW -or $f.Height -ne $cellH) {
            $strip.Dispose()
            throw "Frame $i size ($($f.Width)x$($f.Height)) does not match cell size ($($cellW)x$($cellH))."
        }
        $xOff = $i * $cellW
        for ($y = 0; $y -lt $cellH; $y++) {
            for ($x = 0; $x -lt $cellW; $x++) {
                $c = $f.GetPixel($x, $y)
                if ($c.A -gt 0) {
                    $strip.SetPixel($xOff + $x, $y, $c)
                }
            }
        }
    }

    return $strip
}

function Compare-BitmapPixels {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][System.Drawing.Bitmap]$A,
        [Parameter(Mandatory)][System.Drawing.Bitmap]$B,
        [int]$BOffsetX = 0,
        [int]$BOffsetY = 0
    )

    $diff = 0
    for ($y = 0; $y -lt $A.Height; $y++) {
        for ($x = 0; $x -lt $A.Width; $x++) {
            $ca = $A.GetPixel($x, $y)
            $cb = $B.GetPixel($x + $BOffsetX, $y + $BOffsetY)
            if ($ca.ToArgb() -ne $cb.ToArgb()) {
                $diff++
            }
        }
    }
    return $diff
}

function Test-PixelAudit {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][System.Drawing.Bitmap]$Bitmap,
        [Parameter(Mandatory)][string]$Name,
        [Nullable[int]]$ExpectedGroundY = $null,
        [int]$MaxColors = 19
    )

    $w = $Bitmap.Width
    $h = $Bitmap.Height

    $opaque = New-Object 'bool[,]' $w, $h
    $visited = New-Object 'bool[,]' $w, $h
    $colorSet = New-Object 'System.Collections.Generic.HashSet[int]'

    $clip = 0
    $forbidden = 0
    $pixelCount = 0
    $yMin = $h
    $yMax = -1
    $xMin = $w
    $xMax = -1

    for ($y = 0; $y -lt $h; $y++) {
        for ($x = 0; $x -lt $w; $x++) {
            $c = $Bitmap.GetPixel($x, $y)
            if ($c.A -gt 0) {
                $opaque[$x, $y] = $true
                $pixelCount++
                if ($x -eq 0 -or $y -eq 0 -or $x -eq ($w - 1) -or $y -eq ($h - 1)) {
                    $clip++
                }
                if (($c.R -eq 0 -and $c.G -eq 0 -and $c.B -eq 0) -or ($c.R -eq 255 -and $c.G -eq 255 -and $c.B -eq 255)) {
                    $forbidden++
                }
                $rgb = ($c.R -shl 16) -bor ($c.G -shl 8) -bor $c.B
                [void]$colorSet.Add($rgb)
                if ($y -lt $yMin) { $yMin = $y }
                if ($y -gt $yMax) { $yMax = $y }
                if ($x -lt $xMin) { $xMin = $x }
                if ($x -gt $xMax) { $xMax = $x }
            }
        }
    }

    # 8-connected component analysis via BFS
    $comps = 0
    $stray = 0
    $queue = New-Object 'System.Collections.Generic.Queue[int]'

    for ($y = 0; $y -lt $h; $y++) {
        for ($x = 0; $x -lt $w; $x++) {
            if ($opaque[$x, $y] -and -not $visited[$x, $y]) {
                $comps++
                $compSize = 0
                $visited[$x, $y] = $true
                $queue.Enqueue(($y * $w) + $x)

                while ($queue.Count -gt 0) {
                    $idx = $queue.Dequeue()
                    $cx = $idx % $w
                    $cy = [int][Math]::Floor($idx / $w)
                    $compSize++

                    for ($dy = -1; $dy -le 1; $dy++) {
                        for ($dx = -1; $dx -le 1; $dx++) {
                            if ($dx -eq 0 -and $dy -eq 0) { continue }
                            $nx = $cx + $dx
                            $ny = $cy + $dy
                            if ($nx -ge 0 -and $nx -lt $w -and $ny -ge 0 -and $ny -lt $h) {
                                if ($opaque[$nx, $ny] -and -not $visited[$nx, $ny]) {
                                    $visited[$nx, $ny] = $true
                                    $queue.Enqueue(($ny * $w) + $nx)
                                }
                            }
                        }
                    }
                }

                if ($compSize -le 2) {
                    $stray++
                }
            }
        }
    }

    $issues = New-Object 'System.Collections.Generic.List[string]'
    if ($pixelCount -eq 0) { $issues.Add("Empty frame (0 opaque pixels)") }
    if ($clip -gt 0) { $issues.Add("clip=$clip (must be 0)") }
    if ($comps -ne 1) { $issues.Add("comps=$comps (must be 1)") }
    if ($stray -gt 0) { $issues.Add("stray=$stray (must be 0)") }
    if ($forbidden -gt 0) { $issues.Add("forbidden_colors=$forbidden (#000000 or #FFFFFF found)") }
    if ($colorSet.Count -gt $MaxColors) { $issues.Add("colors=$($colorSet.Count) (max $MaxColors)") }
    if ($null -ne $ExpectedGroundY -and $yMax -ne $ExpectedGroundY) {
        $issues.Add("y_max=$yMax (expected ground_y=$ExpectedGroundY)")
    }

    return [PSCustomObject]@{
        Name            = $Name
        Width           = $w
        Height          = $h
        PixelCount      = $pixelCount
        Clip            = $clip
        Comps           = $comps
        Stray           = $stray
        ForbiddenColors = $forbidden
        ColorCount      = $colorSet.Count
        BBox            = "$xMin..$xMax, $yMin..$yMax"
        YMax            = $yMax
        ExpectedGroundY = $ExpectedGroundY
        AllOk           = ($issues.Count -eq 0)
        Issues          = $issues.ToArray()
    }
}

function ConvertTo-GrayscaleBitmap {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][System.Drawing.Bitmap]$Source
    )

    $dst = New-PixelCanvas -Width $Source.Width -Height $Source.Height
    for ($y = 0; $y -lt $Source.Height; $y++) {
        for ($x = 0; $x -lt $Source.Width; $x++) {
            $c = $Source.GetPixel($x, $y)
            if ($c.A -gt 0) {
                $lum = [int][Math]::Round((0.299 * $c.R) + (0.587 * $c.G) + (0.114 * $c.B))
                $lum = [Math]::Max(1, [Math]::Min(254, $lum))
                $dst.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($c.A, $lum, $lum, $lum))
            }
        }
    }
    return $dst
}

function Draw-ScaledNearest {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][System.Drawing.Graphics]$Graphics,
        [Parameter(Mandatory)][System.Drawing.Bitmap]$Source,
        [int]$DestX,
        [int]$DestY,
        [int]$Scale
    )

    $Graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
    $Graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
    $Graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
    $Graphics.DrawImage($Source, $DestX, $DestY, $Source.Width * $Scale, $Source.Height * $Scale)
}

function Write-Utf8NoBom {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Path,
        [Parameter(Mandatory)][string]$Content
    )

    $dir = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
    $enc = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($Path, $Content, $enc)
}

function Write-AssetMetadata {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Path,
        [Parameter(Mandatory)][hashtable]$Metadata
    )

    $json = $Metadata | ConvertTo-Json -Depth 6
    Write-Utf8NoBom -Path $Path -Content $json
}

function Write-QaReport {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Path,
        [Parameter(Mandatory)][object[]]$AuditResults,
        [Parameter(Mandatory)][string[]]$SyncChecks
    )

    $timestamp = Get-Date -Format "HH:mm:ss d/M/yyyy"
    $failed = @($AuditResults | Where-Object { -not $_.AllOk })

    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine("# BAO CAO KIEM TRA SPRITE (PIXEL ART PIPELINE QA)")
    [void]$sb.AppendLine("Thoi gian: $timestamp")
    [void]$sb.AppendLine("Tong so frame quet: $($AuditResults.Count)")
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("## 1. CAC ANH CO CANH BAO / LOI KY THUAT TU DONG")

    if ($failed.Count -eq 0) {
        [void]$sb.AppendLine("- Khong phat hien loi pixel tu dong nao (ALL_OK = True).")
    }
    else {
        foreach ($f in $failed) {
            [void]$sb.AppendLine("- **$($f.Name)**: $($f.Issues -join '; ')")
        }
    }

    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("## 2. BANG CHI TIET AUDIT TUNG FRAME")
    [void]$sb.AppendLine("| Frame | Size | Clip | Comps | Stray | Colors | YMax | Status |")
    [void]$sb.AppendLine("| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |")
    foreach ($r in $AuditResults) {
        $st = if ($r.AllOk) { "PASS" } else { "FAIL" }
        $ym = if ($null -ne $r.ExpectedGroundY) { "$($r.YMax)/$($r.ExpectedGroundY)" } else { "$($r.YMax)" }
        [void]$sb.AppendLine("| $($r.Name) | $($r.Width)x$($r.Height) | $($r.Clip) | $($r.Comps) | $($r.Stray) | $($r.ColorCount) | $ym | $st |")
    }

    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("## 3. KIEM TRA DONG BO (diff_px == 0)")
    foreach ($chk in $SyncChecks) {
        [void]$sb.AppendLine("- $chk")
    }

    Write-Utf8NoBom -Path $Path -Content $sb.ToString()
}
