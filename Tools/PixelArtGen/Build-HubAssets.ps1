# Build-HubAssets.ps1
# Orchestrator: generates Gold Coin, Blacksmith NPC (Idle 4f + Hammer), and Dungeon Gate (Idle 4f),
# runs full Pixel Audit QA, verifies diff_px == 0, builds single preview PNG and QA report.

$ErrorActionPreference = 'Stop'

$scriptDir   = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent (Split-Path -Parent $scriptDir)
$artRoot     = Join-Path $projectRoot 'Assets\_Project\Art'
$outputDir   = Join-Path $scriptDir 'Output'

. (Join-Path $scriptDir 'PaletteTokens.ps1')
. (Join-Path $scriptDir 'PixelArtCore.ps1')
. (Join-Path $scriptDir 'Generate-GoldCoin.ps1')
. (Join-Path $scriptDir 'Generate-Blacksmith.ps1')
. (Join-Path $scriptDir 'Generate-DungeonGate.ps1')

$tokens = Get-PaletteTokens

$coin  = New-GoldCoinAsset -Tokens $tokens
$smith = New-BlacksmithAsset -Tokens $tokens
$gate  = New-DungeonGateAsset -Tokens $tokens

$auditResults = New-Object 'System.Collections.Generic.List[object]'
$syncChecks   = New-Object 'System.Collections.Generic.List[string]'

try {
    # 1. Save Gold Coin
    $coinDir = Join-Path $artRoot 'UI\Currency'
    Save-PngLossless -Bitmap $coin.Icon -Path (Join-Path $coinDir 'GoldCoin_icon.png')
    Write-AssetMetadata -Path (Join-Path $coinDir 'gold_coin_metadata.json') -Metadata $coin.Metadata
    $auditResults.Add((Test-PixelAudit -Bitmap $coin.Icon -Name 'GoldCoin_icon' -ExpectedGroundY $null))

    # 2. Save Blacksmith NPC
    $smithDir = Join-Path $artRoot 'Characters\NPCs\Blacksmith'
    Save-PngLossless -Bitmap $smith.Idle01 -Path (Join-Path $smithDir 'Blacksmith_idle_01.png')
    Save-PngLossless -Bitmap $smith.Strip  -Path (Join-Path $smithDir 'Blacksmith_idle_strip.png')
    Save-PngLossless -Bitmap $smith.Hammer -Path (Join-Path $smithDir 'Blacksmith_hammer.png')
    Write-AssetMetadata -Path (Join-Path $smithDir 'blacksmith_metadata.json') -Metadata $smith.Metadata

    for ($i = 0; $i -lt $smith.Frames.Count; $i++) {
        $auditResults.Add((Test-PixelAudit -Bitmap $smith.Frames[$i] -Name ("Blacksmith_idle_0" + ($i + 1)) -ExpectedGroundY 29))
    }
    $auditResults.Add((Test-PixelAudit -Bitmap $smith.Hammer -Name 'Blacksmith_hammer' -ExpectedGroundY 29))

    $smithDiff = Compare-BitmapPixels -A $smith.Idle01 -B $smith.Strip -BOffsetX 0 -BOffsetY 0
    $syncChecks.Add("Blacksmith_idle_01 vs Blacksmith_idle_strip[0]: diff_px = $smithDiff")
    if ($smithDiff -ne 0) { throw "Sync mismatch on Blacksmith: diff_px = $smithDiff" }

    # 3. Save Dungeon Gate
    $gateDir = Join-Path $artRoot 'Props\DungeonGate'
    Save-PngLossless -Bitmap $gate.Idle01 -Path (Join-Path $gateDir 'DungeonGate_idle_01.png')
    Save-PngLossless -Bitmap $gate.Strip  -Path (Join-Path $gateDir 'DungeonGate_idle_strip.png')
    Write-AssetMetadata -Path (Join-Path $gateDir 'dungeon_gate_metadata.json') -Metadata $gate.Metadata

    for ($i = 0; $i -lt $gate.Frames.Count; $i++) {
        $auditResults.Add((Test-PixelAudit -Bitmap $gate.Frames[$i] -Name ("DungeonGate_idle_0" + ($i + 1)) -ExpectedGroundY 44))
    }

    $gateDiff = Compare-BitmapPixels -A $gate.Idle01 -B $gate.Strip -BOffsetX 0 -BOffsetY 0
    $syncChecks.Add("DungeonGate_idle_01 vs DungeonGate_idle_strip[0]: diff_px = $gateDiff")
    if ($gateDiff -ne 0) { throw "Sync mismatch on DungeonGate: diff_px = $gateDiff" }

    # 4. Build Single Combined Preview Sheet (preview_hub_assets_4x.png)
    $previewW = 920
    $previewH = 740
    $preview = New-PixelCanvas -Width $previewW -Height $previewH
    $g = [System.Drawing.Graphics]::FromImage($preview)
    $bgBrush     = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 34, 32, 46))
    $panelBrush  = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 44, 42, 60))
    $groundBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 86, 74, 68))
    $groundLine  = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 118, 102, 92), 2)
    $cellPen     = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 68, 66, 88), 1)
    $textBrush   = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 224, 222, 236))
    $font        = New-Object System.Drawing.Font("Consolas", 11, [System.Drawing.FontStyle]::Bold)

    $grayCoin  = ConvertTo-GrayscaleBitmap -Source $coin.Icon
    $graySmith = ConvertTo-GrayscaleBitmap -Source $smith.Idle01
    $grayGate  = ConvertTo-GrayscaleBitmap -Source $gate.Idle01

    try {
        $g.FillRectangle($bgBrush, 0, 0, $previewW, $previewH)

        # Section 1: 6x Scale Lineup on shared ground line
        $g.DrawString("1. SCALE LINEUP (6x on shared Ground Y) - Gold Coin | Blacksmith (32x32) | Dungeon Gate (48x48)", $font, $textBrush, 20, 12)
        $g.FillRectangle($panelBrush, 20, 36, 880, 290)
        $sharedGroundY = 304 # pixel y in preview where ground_y lands
        $g.FillRectangle($groundBrush, 20, $sharedGroundY, 880, 22)
        $g.DrawLine($groundLine, 20, $sharedGroundY, 900, $sharedGroundY)

        # Coin 6x floating nicely above ground
        Draw-ScaledNearest -Graphics $g -Source $coin.Icon -DestX 60 -DestY ($sharedGroundY - 192 - 12) -Scale 6
        # Blacksmith 6x: ground_y=29 -> bottom of pixel 29 is (30 * 6 = 180) from top of cell
        Draw-ScaledNearest -Graphics $g -Source $smith.Idle01 -DestX 280 -DestY ($sharedGroundY - (30 * 6)) -Scale 6
        # Dungeon Gate 6x: ground_y=44 -> bottom of pixel 44 is (45 * 6 = 270) from top of cell
        Draw-ScaledNearest -Graphics $g -Source $gate.Idle01 -DestX 530 -DestY ($sharedGroundY - (45 * 6)) -Scale 6

        # Section 2: Blacksmith Idle 4x + Hammer 4x + Gold Coin 4x + Grayscale 2x
        $g.DrawString("2. BLACKSMITH IDLE (4x, 5 FPS) + HAMMER (4x) + GOLD COIN (4x) + GRAYSCALE (2x)", $font, $textBrush, 20, 340)
        $yRow2 = 364
        for ($i = 0; $i -lt 4; $i++) {
            $cx = 20 + ($i * 136)
            $g.FillRectangle($panelBrush, $cx, $yRow2, 128, 128)
            $g.DrawRectangle($cellPen, $cx, $yRow2, 128, 128)
            Draw-ScaledNearest -Graphics $g -Source $smith.Frames[$i] -DestX $cx -DestY $yRow2 -Scale 4
        }
        # Hammer 4x
        $g.FillRectangle($panelBrush, 564, $yRow2, 128, 128)
        $g.DrawRectangle($cellPen, 564, $yRow2, 128, 128)
        Draw-ScaledNearest -Graphics $g -Source $smith.Hammer -DestX 564 -DestY $yRow2 -Scale 4

        # Coin 4x
        $g.FillRectangle($panelBrush, 700, $yRow2, 128, 128)
        $g.DrawRectangle($cellPen, 700, $yRow2, 128, 128)
        Draw-ScaledNearest -Graphics $g -Source $coin.Icon -DestX 700 -DestY $yRow2 -Scale 4

        # Grayscale 2x (Coin + Smith stacked)
        $g.FillRectangle($panelBrush, 836, $yRow2, 64, 128)
        $g.DrawRectangle($cellPen, 836, $yRow2, 64, 128)
        Draw-ScaledNearest -Graphics $g -Source $grayCoin -DestX 836 -DestY $yRow2 -Scale 2
        Draw-ScaledNearest -Graphics $g -Source $graySmith -DestX 836 -DestY ($yRow2 + 64) -Scale 2

        # Section 3: Dungeon Gate Idle 4x + Grayscale 2x
        $g.DrawString("3. DUNGEON GATE IDLE (4x, 5 FPS, 48x48) + GRAYSCALE (2x)", $font, $textBrush, 20, 506)
        $yRow3 = 530
        for ($i = 0; $i -lt 4; $i++) {
            $cx = 20 + ($i * 198)
            $g.FillRectangle($panelBrush, $cx, $yRow3, 192, 192)
            $g.DrawRectangle($cellPen, $cx, $yRow3, 192, 192)
            Draw-ScaledNearest -Graphics $g -Source $gate.Frames[$i] -DestX $cx -DestY $yRow3 -Scale 4
        }
        # Grayscale Gate 2x
        $g.FillRectangle($panelBrush, 812, $yRow3, 96, 96)
        $g.DrawRectangle($cellPen, 812, $yRow3, 96, 96)
        Draw-ScaledNearest -Graphics $g -Source $grayGate -DestX 812 -DestY $yRow3 -Scale 2

        Save-PngLossless -Bitmap $preview -Path (Join-Path $outputDir 'preview_hub_assets_4x.png')
    }
    finally {
        $grayCoin.Dispose()
        $graySmith.Dispose()
        $grayGate.Dispose()
        $font.Dispose()
        $textBrush.Dispose()
        $cellPen.Dispose()
        $groundLine.Dispose()
        $groundBrush.Dispose()
        $panelBrush.Dispose()
        $bgBrush.Dispose()
        $g.Dispose()
        $preview.Dispose()
    }

    # 5. Write QA Report & print summary
    $qaPath = Join-Path $outputDir 'pixel_audit_report.md'
    Write-QaReport -Path $qaPath -AuditResults $auditResults.ToArray() -SyncChecks $syncChecks.ToArray()

    $failed = @($auditResults | Where-Object { -not $_.AllOk })
    foreach ($r in $auditResults) {
        $st = if ($r.AllOk) { "PASS" } else { "FAIL ($($r.Issues -join '; '))" }
        Write-Host ("[{0}] {1} ({2}x{3}) clip={4} comps={5} stray={6} colors={7} yMax={8}" -f $st, $r.Name, $r.Width, $r.Height, $r.Clip, $r.Comps, $r.Stray, $r.ColorCount, $r.YMax)
    }

    if ($failed.Count -gt 0) {
        throw "Pixel Audit FAILED on $($failed.Count) frame(s). See $qaPath"
    }

    Write-Host "ALL_OK = True ($($auditResults.Count) frames audited, diff_px == 0 verified)"
}
finally {
    $coin.Icon.Dispose()
    $smith.Idle01.Dispose()
    $smith.Strip.Dispose()
    $smith.Hammer.Dispose()
    foreach ($f in $smith.Frames) { $f.Dispose() }
    $gate.Idle01.Dispose()
    $gate.Strip.Dispose()
    foreach ($f in $gate.Frames) { $f.Dispose() }
}
