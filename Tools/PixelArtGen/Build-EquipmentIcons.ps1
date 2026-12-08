# Build-EquipmentIcons.ps1
# Builds all 12 equipment icons (Sword, Armor, Boots x Common, Rare, Epic, Legendary),
# audits all 12 frames, and outputs preview_equipment_tiers_4x.png.

$ErrorActionPreference = 'Stop'

$scriptDir   = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent (Split-Path -Parent $scriptDir)
$equipDir    = Join-Path $projectRoot 'Assets\_Project\Art\UI\Equipment'
$outputDir   = Join-Path $scriptDir 'Output'

. (Join-Path $scriptDir 'PaletteTokens.ps1')
. (Join-Path $scriptDir 'PixelArtCore.ps1')
. (Join-Path $scriptDir 'Generate-EquipmentIcons.ps1')

$tokens = Get-PaletteTokens
$tierSets = New-TieredEquipmentIcons -Tokens $tokens
$auditResults = New-Object 'System.Collections.Generic.List[object]'

$tierMeta = @{
    'Common'    = @{ Label = "COMMON (50G)";    Color = [System.Drawing.Color]::FromArgb(255, 226, 228, 236) }
    'Rare'      = @{ Label = "RARE (100G)";     Color = [System.Drawing.Color]::FromArgb(255, 86, 180, 255) }
    'Epic'      = @{ Label = "EPIC (200G)";     Color = [System.Drawing.Color]::FromArgb(255, 192, 116, 255) }
    'Legendary' = @{ Label = "LEGENDARY (500G)";Color = [System.Drawing.Color]::FromArgb(255, 255, 210, 76) }
}

try {
    foreach ($set in $tierSets) {
        $t = $set.Tier
        Save-PngLossless -Bitmap $set.Sword -Path (Join-Path $equipDir "Equip_Sword_$t.png")
        Save-PngLossless -Bitmap $set.Armor -Path (Join-Path $equipDir "Equip_Armor_$t.png")
        Save-PngLossless -Bitmap $set.Boots -Path (Join-Path $equipDir "Equip_Boots_$t.png")

        # Keep backward-compatible base files aligned with Common
        if ($t -eq 'Common') {
            Save-PngLossless -Bitmap $set.Sword -Path (Join-Path $equipDir 'Equip_Sword.png')
            Save-PngLossless -Bitmap $set.Armor -Path (Join-Path $equipDir 'Equip_Armor.png')
            Save-PngLossless -Bitmap $set.Boots -Path (Join-Path $equipDir 'Equip_Boots.png')
        }

        $auditResults.Add((Test-PixelAudit -Bitmap $set.Sword -Name "Equip_Sword_$t" -ExpectedGroundY $null))
        $auditResults.Add((Test-PixelAudit -Bitmap $set.Armor -Name "Equip_Armor_$t" -ExpectedGroundY $null))
        $auditResults.Add((Test-PixelAudit -Bitmap $set.Boots -Name "Equip_Boots_$t" -ExpectedGroundY $null))
    }

    # Build combined 4x3 preview grid (preview_equipment_tiers_4x.png)
    $previewW = 640
    $previewH = 650
    $preview = New-PixelCanvas -Width $previewW -Height $previewH
    $g = [System.Drawing.Graphics]::FromImage($preview)
    $bgBrush    = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 28, 26, 40))
    $panelBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 40, 38, 56))
    $textBrush  = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 230, 228, 240))
    $font       = New-Object System.Drawing.Font("Consolas", 10, [System.Drawing.FontStyle]::Bold)

    try {
        $g.FillRectangle($bgBrush, 0, 0, $previewW, $previewH)
        $g.DrawString("EQUIPMENT TIERS (12 x 32x32 @ 4x)  |  SWORD  |  ARMOR  |  BOOTS", $font, $textBrush, 16, 12)

        for ($r = 0; $r -lt $tierSets.Count; $r++) {
            $set = $tierSets[$r]
            $meta = $tierMeta[$set.Tier]
            $rowY = 44 + ($r * 148)

            $tierBrush = New-Object System.Drawing.SolidBrush($meta.Color)
            $tierPen   = New-Object System.Drawing.Pen($meta.Color, 2)
            try {
                $g.DrawString($meta.Label, $font, $tierBrush, 16, $rowY + 56)

                $bmps = @($set.Sword, $set.Armor, $set.Boots)
                for ($c = 0; $c -lt 3; $c++) {
                    $cx = 180 + ($c * 148)
                    $g.FillRectangle($panelBrush, $cx, $rowY, 128, 128)
                    $g.DrawRectangle($tierPen, $cx, $rowY, 128, 128)
                    Draw-ScaledNearest -Graphics $g -Source $bmps[$c] -DestX $cx -DestY $rowY -Scale 4
                }
            }
            finally {
                $tierBrush.Dispose()
                $tierPen.Dispose()
            }
        }

        Save-PngLossless -Bitmap $preview -Path (Join-Path $outputDir 'preview_equipment_tiers_4x.png')
    }
    finally {
        $font.Dispose()
        $textBrush.Dispose()
        $panelBrush.Dispose()
        $bgBrush.Dispose()
        $g.Dispose()
        $preview.Dispose()
    }

    $failed = @($auditResults | Where-Object { -not $_.AllOk })
    foreach ($r in $auditResults) {
        $st = if ($r.AllOk) { "PASS" } else { "FAIL ($($r.Issues -join '; '))" }
        Write-Host ("[{0}] {1} ({2}x{3}) clip={4} comps={5} stray={6} colors={7}" -f $st, $r.Name, $r.Width, $r.Height, $r.Clip, $r.Comps, $r.Stray, $r.ColorCount)
    }

    if ($failed.Count -gt 0) {
        throw "Equipment Tiers Pixel Audit FAILED on $($failed.Count) icon(s)."
    }

    Write-Host "ALL_OK = True (12 tiered equipment icons audited)"
}
finally {
    foreach ($set in $tierSets) {
        $set.Sword.Dispose()
        $set.Armor.Dispose()
        $set.Boots.Dispose()
    }
}
