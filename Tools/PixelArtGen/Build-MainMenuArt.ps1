# Build-MainMenuArt.ps1
# Generates Dark Dungeon Pixel Art UI assets for MainMenu and builds preview_mainmenu_art.png.

$ErrorActionPreference = 'Stop'

$scriptDir   = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent (Split-Path -Parent $scriptDir)
$menuArtDir  = Join-Path $projectRoot 'Assets\_Project\Art\UI\MainMenu'
$outputDir   = Join-Path $scriptDir 'Output'

. (Join-Path $scriptDir 'PaletteTokens.ps1')
. (Join-Path $scriptDir 'PixelArtCore.ps1')
. (Join-Path $scriptDir 'Generate-MainMenuArt.ps1')

$tokens = Get-PaletteTokens
$art    = New-MainMenuArtSet -Tokens $tokens

function Assert-NoForbiddenColors {
    param([System.Drawing.Bitmap]$Bmp, [string]$Name)
    $forbidden = 0
    for ($y = 0; $y -lt $Bmp.Height; $y++) {
        for ($x = 0; $x -lt $Bmp.Width; $x++) {
            $c = $Bmp.GetPixel($x, $y)
            if ($c.A -gt 0 -and (($c.R -eq 0 -and $c.G -eq 0 -and $c.B -eq 0) -or ($c.R -eq 255 -and $c.G -eq 255 -and $c.B -eq 255))) {
                $forbidden++
            }
        }
    }
    if ($forbidden -gt 0) {
        throw "[FAIL] $Name contains $forbidden forbidden pure #000000/#FFFFFF pixels!"
    }
    Write-Host "[PASS] $Name ($($Bmp.Width)x$($Bmp.Height)) forbidden_colors=0"
}

try {
    Save-PngLossless -Bitmap $art.Background   -Path (Join-Path $menuArtDir 'MainMenu_Background.png')
    Save-PngLossless -Bitmap $art.LogoFrame    -Path (Join-Path $menuArtDir 'MainMenu_LogoFrame.png')
    Save-PngLossless -Bitmap $art.BtnPrimary   -Path (Join-Path $menuArtDir 'MainMenu_BtnPrimary.png')
    Save-PngLossless -Bitmap $art.BtnSecondary -Path (Join-Path $menuArtDir 'MainMenu_BtnSecondary.png')
    Save-PngLossless -Bitmap $art.PanelFrame   -Path (Join-Path $menuArtDir 'MainMenu_PanelFrame.png')

    Assert-NoForbiddenColors -Bmp $art.Background   -Name 'MainMenu_Background'
    Assert-NoForbiddenColors -Bmp $art.LogoFrame    -Name 'MainMenu_LogoFrame'
    Assert-NoForbiddenColors -Bmp $art.BtnPrimary   -Name 'MainMenu_BtnPrimary'
    Assert-NoForbiddenColors -Bmp $art.BtnSecondary -Name 'MainMenu_BtnSecondary'
    Assert-NoForbiddenColors -Bmp $art.PanelFrame   -Name 'MainMenu_PanelFrame'

    # Build combined visual mockup preview (left: 2x full menu mockup 360x640; right: 3x UI kit showcase)
    $pw = 720
    $ph = 680
    $preview = New-PixelCanvas -Width $pw -Height $ph
    $g = [System.Drawing.Graphics]::FromImage($preview)
    $bgBrush   = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 18, 16, 28))
    $txtBrush  = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 234, 232, 244))
    $goldBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 252, 236, 152))
    $darkBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 28, 22, 36))
    $fontTitle = New-Object System.Drawing.Font("Consolas", 18, [System.Drawing.FontStyle]::Bold)
    $fontBtn   = New-Object System.Drawing.Font("Consolas", 12, [System.Drawing.FontStyle]::Bold)
    $fontSmall = New-Object System.Drawing.Font("Consolas", 10, [System.Drawing.FontStyle]::Bold)

    try {
        $g.FillRectangle($bgBrush, 0, 0, $pw, $ph)
        $g.DrawString("MAIN MENU MOCKUP (2x)            UI 9-SLICE KIT (3x)", $fontSmall, $txtBrush, 20, 8)

        # Left mockup at (20, 28) -> 360x640
        Draw-ScaledNearest -Graphics $g -Source $art.Background -DestX 20 -DestY 28 -Scale 2
        # Logo crest centered near top
        Draw-ScaledNearest -Graphics $g -Source $art.LogoFrame -DestX 72 -DestY 62 -Scale 2
        $g.DrawString("PROJECT D", $fontTitle, $goldBrush, 130, 92)
        # Mockup buttons near bottom
        Draw-ScaledNearest -Graphics $g -Source $art.BtnPrimary -DestX 104 -DestY 482 -Scale 3
        $g.DrawString("BAT DAU", $fontBtn, $darkBrush, 164, 506)
        Draw-ScaledNearest -Graphics $g -Source $art.BtnSecondary -DestX 104 -DestY 562 -Scale 3
        $g.DrawString("CAI DAT", $fontBtn, $txtBrush, 164, 586)

        # Right side: individual UI frames
        Draw-ScaledNearest -Graphics $g -Source $art.LogoFrame -DestX 410 -DestY 44 -Scale 2
        $g.DrawString("LogoFrame (128x44)", $fontSmall, $txtBrush, 410, 140)

        Draw-ScaledNearest -Graphics $g -Source $art.BtnPrimary -DestX 410 -DestY 175 -Scale 3
        $g.DrawString("BtnPrimary (64x24)", $fontSmall, $txtBrush, 410, 255)

        Draw-ScaledNearest -Graphics $g -Source $art.BtnSecondary -DestX 410 -DestY 290 -Scale 3
        $g.DrawString("BtnSecondary (64x24)", $fontSmall, $txtBrush, 410, 370)

        Draw-ScaledNearest -Graphics $g -Source $art.PanelFrame -DestX 410 -DestY 405 -Scale 3
        $g.DrawString("PanelFrame (64x64)", $fontSmall, $txtBrush, 410, 606)

        Save-PngLossless -Bitmap $preview -Path (Join-Path $outputDir 'preview_mainmenu_art.png')
    }
    finally {
        $fontSmall.Dispose()
        $fontBtn.Dispose()
        $fontTitle.Dispose()
        $darkBrush.Dispose()
        $goldBrush.Dispose()
        $txtBrush.Dispose()
        $bgBrush.Dispose()
        $g.Dispose()
        $preview.Dispose()
    }

    Write-Host "ALL_OK = True (5 MainMenu pixel-art assets built)"
}
finally {
    $art.Background.Dispose()
    $art.LogoFrame.Dispose()
    $art.BtnPrimary.Dispose()
    $art.BtnSecondary.Dispose()
    $art.PanelFrame.Dispose()
}
