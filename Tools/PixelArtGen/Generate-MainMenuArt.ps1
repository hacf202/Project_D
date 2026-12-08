# Generate-MainMenuArt.ps1
# Generates Dark Dungeon Pixel Art assets for MainMenu (9:16 portrait background, logo crest frame,
# 9-slice primary/secondary buttons, and 9-slice modal panel frame).
# Strict Outlineless/Hue-Shifted palette (no pure #000000 or #FFFFFF).

function Set-PxSafe {
    param([System.Drawing.Bitmap]$Bmp, [int]$X, [int]$Y, [System.Drawing.Color]$Color)
    if ($X -ge 0 -and $X -lt $Bmp.Width -and $Y -ge 0 -and $Y -lt $Bmp.Height) {
        $Bmp.SetPixel($X, $Y, $Color)
    }
}

function Fill-RectPx {
    param([System.Drawing.Bitmap]$Bmp, [int]$X, [int]$Y, [int]$W, [int]$H, [System.Drawing.Color]$Color)
    for ($py = $Y; $py -lt ($Y + $H); $py++) {
        for ($px = $X; $px -lt ($X + $W); $px++) {
            Set-PxSafe -Bmp $Bmp -X $px -Y $py -Color $Color
        }
    }
}

function New-MainMenuBackground {
    param([hashtable]$Tokens)

    $w = 180
    $h = 320
    $bmp = New-PixelCanvas -Width $w -Height $h

    $cDeep     = $Tokens['INDIGO_DEEP']
    $cMid      = $Tokens['INDIGO_MID']
    $cLight    = $Tokens['INDIGO_LIGHT']
    $cStoneHi  = $Tokens['STONE_HI']
    $cStoneMid = $Tokens['STONE_MID']
    $cStoneSh  = $Tokens['STONE_SH']
    $cStoneDp  = $Tokens['STONE_DEEP']
    $cMoss     = $Tokens['MOSS']
    $cMossSh   = $Tokens['MOSS_SH']
    $cVoidDp   = $Tokens['VOID_DEEP']
    $cVoidMid  = $Tokens['VOID_MID']
    $cVoidBr   = $Tokens['VOID_BRIGHT']
    $cVoidGlow = $Tokens['VOID_GLOW']
    $cFireHi   = $Tokens['FIRE_HI']
    $cFireMid  = $Tokens['FIRE_MID']
    $cFireDk   = $Tokens['FIRE_DARK']
    $cGold     = $Tokens['GOLD']
    $cGoldSh   = $Tokens['GOLD_SH']

    # 1. Base stone brick wall (calm dark indigo tones so UI text/buttons pop cleanly)
    Fill-RectPx -Bmp $bmp -X 0 -Y 0 -W $w -H $h -Color $cDeep

    for ($row = 0; $row -lt 20; $row++) {
        $by = $row * 16
        $shift = if ($row % 2 -eq 0) { 0 } else { 14 }
        # Subtle stone block fill in mid-section (y=48..240)
        if ($by -ge 48 -and $by -lt 240) {
            for ($col = -1; $col -lt 7; $col++) {
                $bx = ($col * 28) + $shift
                $brickCol = if ((($row + $col) % 3) -eq 0) { $cMid } else { $cDeep }
                Fill-RectPx -Bmp $bmp -X ($bx + 1) -Y ($by + 1) -W 26 -H 14 -Color $brickCol
                # Subtle top highlight on select bricks
                if ((($row * 5 + $col * 3) % 4) -eq 0) {
                    Fill-RectPx -Bmp $bmp -X ($bx + 2) -Y ($by + 1) -W 24 -H 1 -Color $cLight
                }
            }
        }
    }

    # 2. Floor terrace + stepped stone stairs (y=210..319)
    Fill-RectPx -Bmp $bmp -X 0 -Y 210 -W $w -H 110 -Color $cMid
    # Floor perspective tiles
    for ($fy = 212; $fy -lt 316; $fy += 14) {
        Fill-RectPx -Bmp $bmp -X 20 -Y $fy -W 140 -H 1 -Color $cDeep
    }
    # Dark vignette bottom area for crisp button contrast
    Fill-RectPx -Bmp $bmp -X 0 -Y 242 -W $w -H 78 -Color $cDeep
    for ($y = 228; $y -lt 242; $y++) {
        for ($x = 0; $x -lt $w; $x++) {
            if ((($x + $y) % 2) -eq 0) {
                Set-PxSafe -Bmp $bmp -X $x -Y $y -Color $cDeep
            }
        }
    }

    # Central carpet path leading down from portal
    Fill-RectPx -Bmp $bmp -X 66 -Y 208 -W 48 -H 34 -Color $cVoidDp
    Fill-RectPx -Bmp $bmp -X 68 -Y 208 -W 2 -H 34 -Color $cGoldSh
    Fill-RectPx -Bmp $bmp -X 110 -Y 208 -W 2 -H 34 -Color $cGoldSh

    # 3. Left & Right ancient stone pillars
    # Left pillar (x=0..22), Right pillar (x=157..179)
    Fill-RectPx -Bmp $bmp -X 0 -Y 0 -W 22 -H $h -Color $cStoneDp
    Fill-RectPx -Bmp $bmp -X 16 -Y 0 -W 4 -H $h -Color $cStoneSh
    Fill-RectPx -Bmp $bmp -X 20 -Y 0 -W 2 -H $h -Color $cStoneMid

    Fill-RectPx -Bmp $bmp -X 158 -Y 0 -W 22 -H $h -Color $cStoneDp
    Fill-RectPx -Bmp $bmp -X 160 -Y 0 -W 4 -H $h -Color $cStoneSh
    Fill-RectPx -Bmp $bmp -X 158 -Y 0 -W 2 -H $h -Color $cStoneMid

    # Horizontal stone bands on pillars
    for ($py = 24; $py -lt 300; $py += 36) {
        Fill-RectPx -Bmp $bmp -X 0 -Y $py -W 24 -H 3 -Color $cStoneSh
        Fill-RectPx -Bmp $bmp -X 0 -Y ($py + 3) -W 24 -H 1 -Color $cDeep
        Fill-RectPx -Bmp $bmp -X 156 -Y $py -W 24 -H 3 -Color $cStoneSh
        Fill-RectPx -Bmp $bmp -X 156 -Y ($py + 3) -W 24 -H 1 -Color $cDeep
    }

    # Top ceiling arch shadow (quiet space for PROJECT D logo)
    Fill-RectPx -Bmp $bmp -X 0 -Y 0 -W $w -H 12 -Color $cStoneDp
    Fill-RectPx -Bmp $bmp -X 0 -Y 12 -W $w -H 2 -Color $cStoneSh

    # 4. Grand Center Dungeon Portal (cx=90, y=96..210)
    $cx = 90
    $portalTopY = 100
    $portalBotY = 208

    # Soft purple stepped ambient aura behind portal
    for ($py = 88; $py -le 216; $py++) {
        for ($px = 36; $px -le 144; $px++) {
            $dx = ($px - $cx) / 48.0
            $dy = ($py - 154) / 60.0
            $d2 = ($dx * $dx) + ($dy * $dy)
            if ($d2 -lt 1.0 -and $d2 -gt 0.55) {
                if ((($px + $py) % 2) -eq 0) {
                    Set-PxSafe -Bmp $bmp -X $px -Y $py -Color $cVoidDp
                }
            }
        }
    }

    # Outer stone archway
    for ($py = $portalTopY; $py -le $portalBotY; $py++) {
        for ($px = 46; $px -le 134; $px++) {
            $inArch = $false
            $inInner = $false
            if ($py -ge 144) {
                $inArch = ($px -ge 50 -and $px -le 130)
                $inInner = ($px -ge 62 -and $px -le 118)
            }
            else {
                $dx = $px - $cx
                $dy = $py - 144
                $dist = [Math]::Sqrt(($dx * $dx) + ($dy * $dy))
                $inArch = ($dist -le 40.5)
                $inInner = ($dist -le 28.5)
            }

            if ($inInner) {
                # Swirling void energy layers
                $ndx = ($px - $cx) / 28.0
                $ndy = ($py - 158) / 46.0
                $r = [Math]::Sqrt(($ndx * $ndx) + ($ndy * $ndy))
                if ($r -lt 0.22) {
                    Set-PxSafe -Bmp $bmp -X $px -Y $py -Color $cVoidGlow
                }
                elseif ($r -lt 0.46) {
                    Set-PxSafe -Bmp $bmp -X $px -Y $py -Color $cVoidBr
                }
                elseif ($r -lt 0.72) {
                    $band = (($px + $py) % 6 -lt 2)
                    Set-PxSafe -Bmp $bmp -X $px -Y $py -Color $(if ($band) { $cVoidBr } else { $cVoidMid })
                }
                else {
                    Set-PxSafe -Bmp $bmp -X $px -Y $py -Color $cVoidDp
                }
            }
            elseif ($inArch) {
                # Lit stone arch (lighter on top-left, shadowed right)
                if ($px -lt ($cx - 22) -and $py -lt 155) {
                    Set-PxSafe -Bmp $bmp -X $px -Y $py -Color $cStoneHi
                }
                elseif ($px -lt ($cx + 12)) {
                    Set-PxSafe -Bmp $bmp -X $px -Y $py -Color $cStoneMid
                }
                else {
                    Set-PxSafe -Bmp $bmp -X $px -Y $py -Color $cStoneSh
                }
                # Stone block seam lines
                if (($py % 12) -eq 0 -and $py -ge 144) {
                    Set-PxSafe -Bmp $bmp -X $px -Y $py -Color $cStoneDp
                }
            }
        }
    }

    # Portal keystone & glowing rune at top center
    Fill-RectPx -Bmp $bmp -X 83 -Y 96 -W 14 -H 12 -Color $cStoneHi
    Fill-RectPx -Bmp $bmp -X 85 -Y 98 -W 10 -H 8 -Color $cStoneMid
    Fill-RectPx -Bmp $bmp -X 88 -Y 100 -W 4 -H 4 -Color $cVoidGlow

    # Moss accents on arch
    Fill-RectPx -Bmp $bmp -X 52 -Y 124 -W 6 -H 4 -Color $cMoss
    Fill-RectPx -Bmp $bmp -X 54 -Y 128 -W 4 -H 3 -Color $cMossSh
    Fill-RectPx -Bmp $bmp -X 122 -Y 182 -W 6 -H 5 -Color $cMoss
    Fill-RectPx -Bmp $bmp -X 124 -Y 187 -W 4 -H 3 -Color $cMossSh

    # Portal base steps
    Fill-RectPx -Bmp $bmp -X 44 -Y 204 -W 92 -H 4 -Color $cStoneHi
    Fill-RectPx -Bmp $bmp -X 40 -Y 208 -W 100 -H 4 -Color $cStoneMid
    Fill-RectPx -Bmp $bmp -X 36 -Y 212 -W 108 -H 4 -Color $cStoneSh

    # 5. Twin Wall Torches on Pillars (warm glow contrasting purple portal)
    $torchXs = @(26, 153)
    foreach ($tx in $torchXs) {
        # Warm stepped fire halo
        for ($py = 112; $py -le 152; $py++) {
            for ($px = ($tx - 18); $px -le ($tx + 18); $px++) {
                $dx = $px - $tx
                $dy = $py - 130
                $dist = [Math]::Sqrt(($dx * $dx) + ($dy * $dy))
                if ($dist -lt 16 -and $dist -gt 6 -and ((($px + $py) % 2) -eq 0)) {
                    Set-PxSafe -Bmp $bmp -X $px -Y $py -Color $cFireDk
                }
            }
        }
        # Torch bracket & wood handle
        Fill-RectPx -Bmp $bmp -X ($tx - 2) -Y 136 -W 5 -H 14 -Color $cStoneDp
        Fill-RectPx -Bmp $bmp -X ($tx - 3) -Y 135 -W 7 -H 3 -Color $cGoldSh
        Fill-RectPx -Bmp $bmp -X ($tx - 2) -Y 134 -W 5 -H 2 -Color $cGold
        # Layered pixel flame
        Fill-RectPx -Bmp $bmp -X ($tx - 3) -Y 127 -W 7 -H 7 -Color $cFireDk
        Fill-RectPx -Bmp $bmp -X ($tx - 2) -Y 124 -W 5 -H 9 -Color $cFireMid
        Fill-RectPx -Bmp $bmp -X ($tx - 1) -Y 122 -W 3 -H 8 -Color $cFireHi
        Set-PxSafe -Bmp $bmp -X $tx -Y 120 -Color $cFireHi
    }

    # Subtle floating arcane dust particles (clean 2x2 clusters, no 1px noisy static)
    $dustSpots = @(
        @(42, 74), @(138, 68), @(58, 92), @(124, 96), @(72, 198), @(108, 196)
    )
    foreach ($pt in $dustSpots) {
        Fill-RectPx -Bmp $bmp -X $pt[0] -Y $pt[1] -W 2 -H 2 -Color $cVoidBr
        Set-PxSafe -Bmp $bmp -X $pt[0] -Y $pt[1] -Color $cVoidGlow
    }

    return $bmp
}

function New-NineSliceFrame {
    param(
        [int]$W,
        [int]$H,
        [System.Drawing.Color]$OuterBorder,
        [System.Drawing.Color]$GoldRim,
        [System.Drawing.Color]$GoldHi,
        [System.Drawing.Color]$FillTop,
        [System.Drawing.Color]$FillMid,
        [System.Drawing.Color]$FillBot,
        [bool]$WithCornerRivets = $true
    )

    $bmp = New-PixelCanvas -Width $W -Height $H

    # Chamfered pixel-art rectangle (leaves 1px corner notch transparent for crisp silhouette)
    for ($y = 0; $y -lt $H; $y++) {
        for ($x = 0; $x -lt $W; $x++) {
            $isCorner = (($x -eq 0 -or $x -eq ($W - 1)) -and ($y -eq 0 -or $y -eq ($H - 1)))
            if ($isCorner) { continue }

            $isOuter = ($x -eq 0 -or $x -eq ($W - 1) -or $y -eq 0 -or $y -eq ($H - 1))
            $isRim   = ($x -eq 1 -or $x -eq ($W - 2) -or $y -eq 1 -or $y -eq ($H - 2))
            $isInnerRim = ($x -eq 2 -or $x -eq ($W - 3) -or $y -eq 2 -or $y -eq ($H - 3))

            if ($isOuter) {
                $bmp.SetPixel($x, $y, $OuterBorder)
            }
            elseif ($isRim) {
                $c = if ($y -eq 1 -or $x -eq 1) { $GoldHi } else { $GoldRim }
                $bmp.SetPixel($x, $y, $c)
            }
            elseif ($isInnerRim) {
                $bmp.SetPixel($x, $y, $OuterBorder)
            }
            else {
                if ($y -le 4) {
                    $bmp.SetPixel($x, $y, $FillTop)
                }
                elseif ($y -ge ($H - 5)) {
                    $bmp.SetPixel($x, $y, $FillBot)
                }
                else {
                    $bmp.SetPixel($x, $y, $FillMid)
                }
            }
        }
    }

    if ($WithCornerRivets) {
        $rivets = @(
            @(4, 4), @(($W - 6), 4), @(4, ($H - 6)), @(($W - 6), ($H - 6))
        )
        foreach ($r in $rivets) {
            Fill-RectPx -Bmp $bmp -X $r[0] -Y $r[1] -W 2 -H 2 -Color $GoldRim
            Set-PxSafe -Bmp $bmp -X $r[0] -Y $r[1] -Color $GoldHi
        }
    }

    return $bmp
}

function New-MainMenuLogoFrame {
    param([hashtable]$Tokens)

    $bmp = New-NineSliceFrame `
        -W 128 -H 44 `
        -OuterBorder $Tokens['INDIGO_DEEP'] `
        -GoldRim $Tokens['GOLD_SH'] `
        -GoldHi $Tokens['GOLD_HI'] `
        -FillTop $Tokens['INDIGO_LIGHT'] `
        -FillMid $Tokens['INDIGO_MID'] `
        -FillBot $Tokens['INDIGO_DEEP'] `
        -WithCornerRivets $true

    # Arcane purple diamond crest centered at top rim
    $cx = 64
    Fill-RectPx -Bmp $bmp -X ($cx - 5) -Y 0 -W 10 -H 6 -Color $Tokens['GOLD_SH']
    Fill-RectPx -Bmp $bmp -X ($cx - 4) -Y 1 -W 8 -H 4 -Color $Tokens['GOLD_HI']
    Fill-RectPx -Bmp $bmp -X ($cx - 2) -Y 1 -W 4 -H 4 -Color $Tokens['VOID_BRIGHT']
    Fill-RectPx -Bmp $bmp -X ($cx - 1) -Y 2 -W 2 -H 2 -Color $Tokens['VOID_GLOW']

    # Bottom subtle gold accent bar
    Fill-RectPx -Bmp $bmp -X 42 -Y 41 -W 44 -H 2 -Color $Tokens['GOLD']
    Fill-RectPx -Bmp $bmp -X 52 -Y 41 -W 24 -H 1 -Color $Tokens['GOLD_HI']

    return $bmp
}

function New-MainMenuArtSet {
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Tokens)

    $bg = New-MainMenuBackground -Tokens $Tokens
    $logoFrame = New-MainMenuLogoFrame -Tokens $Tokens

    # Primary Gold CTA button (BẮT ĐẦU)
    $btnPrimary = New-NineSliceFrame `
        -W 64 -H 24 `
        -OuterBorder $Tokens['INDIGO_DEEP'] `
        -GoldRim $Tokens['GOLD_DEEP'] `
        -GoldHi $Tokens['GOLD_HI'] `
        -FillTop $Tokens['GOLD_HI'] `
        -FillMid $Tokens['GOLD'] `
        -FillBot $Tokens['GOLD_SH'] `
        -WithCornerRivets $true

    # Secondary Dark Stone + Gold Trim button (CÀI ĐẶT / THOÁT)
    $btnSecondary = New-NineSliceFrame `
        -W 64 -H 24 `
        -OuterBorder $Tokens['INDIGO_DEEP'] `
        -GoldRim $Tokens['GOLD_SH'] `
        -GoldHi $Tokens['GOLD'] `
        -FillTop $Tokens['INDIGO_LIGHT'] `
        -FillMid $Tokens['INDIGO_MID'] `
        -FillBot $Tokens['INDIGO_DEEP'] `
        -WithCornerRivets $true

    # Modal Panel Frame (Settings / Shop / Inventory)
    $panelFrame = New-NineSliceFrame `
        -W 64 -H 64 `
        -OuterBorder $Tokens['INDIGO_DEEP'] `
        -GoldRim $Tokens['GOLD_SH'] `
        -GoldHi $Tokens['GOLD'] `
        -FillTop $Tokens['INDIGO_MID'] `
        -FillMid $Tokens['INDIGO_DEEP'] `
        -FillBot $Tokens['INDIGO_DEEP'] `
        -WithCornerRivets $true

    return [PSCustomObject]@{
        Background   = $bg
        LogoFrame    = $logoFrame
        BtnPrimary   = $btnPrimary
        BtnSecondary = $btnSecondary
        PanelFrame   = $panelFrame
    }
}
