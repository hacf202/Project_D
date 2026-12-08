# Generate-Blacksmith.ps1
# Generates 32x32 Outlineless Hue-Shifted Blacksmith NPC (Ground Y=29, Idle 4 frames + Hammer).

function New-BlacksmithAsset {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][hashtable]$Tokens
    )

    # All palette keys are case-insensitive unique (A-Z, 0-9)
    $charMap = @{
        'K' = $Tokens['SKIN_HI']
        'S' = $Tokens['SKIN']
        '1' = $Tokens['SKIN_SH']
        'E' = $Tokens['EYES']
        'R' = $Tokens['BEARD_HI']
        'B' = $Tokens['BEARD']
        'D' = $Tokens['BEARD_SH']
        'A' = $Tokens['LEATHER_HI']
        'L' = $Tokens['LEATHER']
        'N' = $Tokens['LEATHER_SH']
        'C' = $Tokens['SHIRT']
        '2' = $Tokens['SHIRT_SH']
        'O' = $Tokens['BOOT_DARK']
        'H' = $Tokens['GOLD_HI']
        'G' = $Tokens['GOLD']
        '3' = $Tokens['GOLD_SH']
        'T' = $Tokens['STEEL_BRIGHT']
        '4' = $Tokens['STEEL_MID']
        'M' = $Tokens['STEEL_DARK']
        'W' = $Tokens['WOOD']
        '5' = $Tokens['WOOD_SH']
    }

    # Legs & boots anchored at y=26..29 (OffsetX=10, OffsetY=26) -> y_max = 29
    $legsRows = @(
        ".NN..NN..",
        ".OO..OO..",
        ".OO..OO..",
        ".OOO.OOO."
    )

    # Upper body: Head (y=11..18), Beard (y=16..19), Torso + Leather Apron (y=19..26), Right arm + Hammer
    # Placed at OffsetX=9, OffsetY=(11 + upperDy) - 3/4 Right-facing (eyes shifted right)
    $upperBaseRows = @(
        "....KKSS..........", # y=11: crown
        "...BKKSSSB........", # y=12: brow & side hair
        "...BSSSSSS..TTT4..", # y=13: forehead + wider hammer head top
        "...BSSESES..TT44M.", # y=14: eyes 1x2 right-shifted + hammer head
        "...RSSESES..444MM.", # y=15: eyes 1x2 right-shifted + hammer head bottom
        "...RBRRRBR...W5...", # y=16: mustache / upper beard + handle
        "...BBBBBBD...W5...", # y=17: thick beard + handle
        "....BDDDB....W5...", # y=18: beard bottom + handle
        "..CCAALACC..SS5...", # y=19: shoulders + forearm gripping handle
        ".CSSAALLCSSSS5....", # y=20: muscular arms + apron bib
        ".2SSLALLCSS1W.....", # y=21: arms + apron + handle bottom
        "..21LLLLN22.5.....", # y=22: apron waist
        "...NLLGGNN........", # y=23: belt & gold buckle
        "...NLL33NN........", # y=24: apron skirt
        "...NLLLLNN........", # y=25: apron hem
        "...NNNNNNN........"  # y=26: connects cleanly to legs
    )

    # Frame 3 glint variant: bright glint on hammer head and gold buckle
    $upperGlintRows = @(
        "....KKSS..........",
        "...BKKSSSB........",
        "...BSSSSSS..TTTT..",
        "...BSSESES..TTT44.",
        "...RSSESES..T44MM.",
        "...RBRRRBR...W5...",
        "...BBBBBBD...W5...",
        "....BDDDB....W5...",
        "..CCAALACC..SS5...",
        ".CSSAALLCSSSS5....",
        ".2SSLALLCSS1W.....",
        "..21LLLLN22.5.....",
        "...NLLHHNN........",
        "...NLLGGNN........",
        "...NLLLLNN........",
        "...NNNNNNN........"
    )

    # Frame 4 subtle apron highlight shift during breath down
    $upperBreathAltRows = @(
        "....KKSS..........",
        "...BKKSSSB........",
        "...BSSSSSS..TTT4..",
        "...BSSESES..TT44M.",
        "...RSSESES..444MM.",
        "...RBRRRBR...W5...",
        "...BBBBBBD...W5...",
        "....BDDDB....W5...",
        "..CCAALACC..SS5...",
        ".CSSLALLCSSSS5....",
        ".2SSLLALCSS1W.....",
        "..21LLLLN22.5.....",
        "...NLLGGNN........",
        "...NLL33NN........",
        "...NLLLLNN........",
        "...NNNNNNN........"
    )

    $frameConfigs = @(
        @{ UpperDy = 0; Rows = $upperBaseRows },
        @{ UpperDy = 1; Rows = $upperBaseRows },
        @{ UpperDy = 0; Rows = $upperGlintRows },
        @{ UpperDy = 1; Rows = $upperBreathAltRows }
    )

    $frames = New-Object 'System.Collections.Generic.List[System.Drawing.Bitmap]'
    foreach ($cfg in $frameConfigs) {
        $bmp = New-PixelCanvas -Width 32 -Height 32
        Draw-AsciiLayer -Canvas $bmp -Rows $legsRows -CharMap $charMap -OffsetX 10 -OffsetY 26
        Draw-AsciiLayer -Canvas $bmp -Rows $cfg.Rows -CharMap $charMap -OffsetX 9 -OffsetY (11 + $cfg.UpperDy)
        $frames.Add($bmp)
    }

    # Separate part: Blacksmith Hammer (32x32, ground_y = 29)
    $hammerRows = @(
        ".TTTT4..",
        "TTT44MM.",
        "T444MMM.",
        ".44MMM..",
        "...W5...",
        "...W5...",
        "...W5...",
        "...W5...",
        "...W5...",
        "...W5...",
        "...W5...",
        "...W5...",
        "...W5...",
        "...W5...",
        "...G5...",
        "...35..."
    )
    $hammerBmp = New-PixelCanvas -Width 32 -Height 32
    Draw-AsciiLayer -Canvas $hammerBmp -Rows $hammerRows -CharMap $charMap -OffsetX 12 -OffsetY 14

    $idle01 = New-PixelCanvas -Width 32 -Height 32
    Draw-AsciiLayer -Canvas $idle01 -Rows $legsRows -CharMap $charMap -OffsetX 10 -OffsetY 26
    Draw-AsciiLayer -Canvas $idle01 -Rows $upperBaseRows -CharMap $charMap -OffsetX 9 -OffsetY 11

    $strip = Join-SpriteStrip -Frames $frames.ToArray()

    $metadata = @{
        name              = "Blacksmith"
        description       = "Outlineless 32x32 Blacksmith NPC with thick beard, leather apron, gold buckle and forging hammer (Ground Y=29)"
        cell_size_px      = @(32, 32)
        ground_y          = 29
        recommended_scale = 6
        animations        = @{
            idle = @{
                row    = 0
                frames = 4
                fps    = 5
                loop   = $true
            }
        }
        separate_parts    = @{
            hammer = "Blacksmith_hammer.png (32x32, groundY=29)"
        }
    }

    return [PSCustomObject]@{
        Slug     = "blacksmith"
        Prefix   = "Blacksmith"
        Idle01   = $idle01
        Frames   = $frames.ToArray()
        Strip    = $strip
        Hammer   = $hammerBmp
        Metadata = $metadata
    }
}
