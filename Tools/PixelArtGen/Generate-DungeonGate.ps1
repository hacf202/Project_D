# Generate-DungeonGate.ps1
# Generates 48x48 Outlineless Hue-Shifted Ancient Stone Dungeon Gate with animated void portal core (Ground Y=44, Idle 4 frames).

function New-DungeonGateAsset {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][hashtable]$Tokens
    )

    # All palette keys are case-insensitive unique (A-Z, 0-9)
    $charMap = @{
        'H' = $Tokens['STONE_HI']
        'M' = $Tokens['STONE_MID']
        'S' = $Tokens['STONE_SH']
        'D' = $Tokens['STONE_DEEP']
        'R' = $Tokens['MOSS']
        '1' = $Tokens['MOSS_SH']
        'V' = $Tokens['VOID_DEEP']
        'P' = $Tokens['VOID_MID']
        'B' = $Tokens['VOID_BRIGHT']
        'G' = $Tokens['VOID_GLOW']
    }

    # Archway & Stone Frame (36 cols x 38 rows) placed at OffsetX=6, OffsetY=7 -> x=6..41, y=7..44 (ground_y=44)
    $frameRows = @(
        "...............HHMMSS...............", # y=7  keystone top
        ".............HHHMBMMSSS.............", # y=8  keystone + rune
        "..........HHHMMMDMMMSSSDDD..........", # y=9  upper arch
        "........HHMMMHHHMMMSSSMMSSDD........", # y=10
        ".......HMMMHHMMDDDDDDMMSSSMDD.......", # y=11
        "......RRMMHHMD........DMSSMMDD......", # y=12 moss left
        ".....1RRMHMD............DMSSSDD.....", # y=13
        "....H1RRHMD..............DMSSSDD....", # y=14
        "....HHMMMD................DMSSSD....", # y=15
        "...HHMMMD..................DMSSSD...", # y=16
        "...HHMMD....................DMSSD...", # y=17
        "...HMMDD....................DMSSD...", # y=18
        "...HMMMD....................DMSSD...", # y=19
        "...HHMMD....................DMSSD...", # y=20
        "...HHMMD....................DMSSD...", # y=21
        "...HMMDD....................DMSSD...", # y=22
        "...HMMMD....................DMSSD...", # y=23
        "...HHMMD....................DMSSD...", # y=24
        "...HHMMD....................DMSSD...", # y=25
        "...HMMDD....................DMSSD...", # y=26
        "...HMMMD....................DMSSD...", # y=27
        "...HHMMD....................DMSSD...", # y=28
        "...HHMMD....................DMSSD...", # y=29
        "...HMMDD....................DMSSD...", # y=30
        "...HMMMD....................DMRSD...", # y=31 moss right lower pillar
        "...HHMMD....................DRR1D...", # y=32
        "...HHMMD....................DR1SD...", # y=33
        "...HMMDD....................DMSSD...", # y=34
        "...HMMMD....................DMSSD...", # y=35
        "..HHHMMD....................DMSSDD..", # y=36 pillar base flare
        "..HHMMMD....................DMSSDD..", # y=37
        "..HMMSSD....................DMSSDD..", # y=38
        "..HHMMMD....................DMSSDD..", # y=39
        "..HMMSSDDDDDDDDDDDDDDDDDDDDDDMSSDD..", # y=40 inner threshold
        ".HHHMMHHHHHHHHHHHHHHHHHHHHHHHHMSSDD.", # y=41 top step
        ".HHMMMMMMMMMMMMMMMMMMMMMMMMMMMMSSDD.", # y=42 mid step
        "HHMMSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSDD", # y=43 lower step
        "DDSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSDD"  # y=44 ground_y=44
    )

    # Keystone glow overlay for Frame 3 peak energy (OffsetX=20, OffsetY=8)
    $keystoneGlowRows = @(
        "..GGBB..",
        "...BB..."
    )

    # Void portal core (20 cols x 28 rows) placed at OffsetX=14, OffsetY=12 -> x=14..33, y=12..39
    $coreF1 = @(
        "......VVVVVVVV......",
        "....VVVPPPPPPVVV....",
        "...VVPPBBBBBBPPVV...",
        "..VVPPBPPVVPPBPPVV..",
        ".VVPPBPVPPPPVBPBVV..",
        ".VPPBPVPPBBPPVPBPPV.",
        "VPPBPVPPBGGBPPVPBPPV",
        "VPPBPVPPBGGBPPVPBPPV",
        "VPBPPVPPBGGBPPVPBPPV",
        "VPBPPVPBBGGBBPVPBPPV",
        "VPBPPVPBGGGGBPVPBPPV",
        "VPBPPVPBGGGGBPVPBPPV",
        "VPBPPVPBBGGBBPVPBPPV",
        "VPBPPVPPBBBBPPVPBPPV",
        "VPPBPVPPBBBBPPVPBPPV",
        "VPPBPVPPPBBPPPVPBPPV",
        "VPPBPPVPPBBPPVPPBPPV",
        "VVPBPPVPPBBPPVPPBPVV",
        "VVPPBPVPPPBPPVPBPPVV",
        "VVPPBPPVPPPPVPPBPPVV",
        "VVVPPBPVPPPPVBPBVVV.",
        "VVVPPBPPVVVVPPBPPVVV",
        "VVVVPPBPPPPPPBPPVVVV",
        "VVVVVPPBBBBBBPPVVVVV",
        "VVVVVVPPPPPPPPVVVVVV",
        "VVVVVVVPPPPPPVVVVVVV",
        "VVVVVVVVVVVVVVVVVVVV",
        "VVVVVVVVVVVVVVVVVVVV"
    )

    # F2: Energy wave rises +1px, bright core shifts upward
    $coreF2 = @(
        "......VVPPPPVV......",
        "....VVPPBBBBPPVV....",
        "...VVPBBPPPPBBPVV...",
        "..VVPBPVVPPVVPBPVV..",
        ".VVPBPVVPBBPVVPBPVV.",
        ".VPBPPVPBGGBPVPBPPV.",
        "VPBPPVPBGGGGBPVPBPPV",
        "VPBPPVPBGGGGBPVPBPPV",
        "VPBPPVPBBGGBBPVPBPPV",
        "VPPBPVPPBBBBPPVPBPPV",
        "VPPBPVPPBGGBPPVPBPPV",
        "VPPBPVPPBGGBPPVPBPPV",
        "VPBPPVPPBBBBPPVPBPPV",
        "VPBPPVPPPBBPPPVPBPPV",
        "VPBPPVPPPBBPPPVPBPPV",
        "VPPBPVPPBBBBPPVPBPPV",
        "VPPBPPVPPBBPPVPPBPPV",
        "VVPBPPVPPPBPPVPPBPVV",
        "VVPPBPVPPPPPPVPBPPVV",
        "VVPPBPPVVPPVVPPBPPVV",
        "VVVPPBPVPPPPVPBPPVVV",
        "VVVPPBPPVVVVPPBPPVVV",
        "VVVVPPBBPPPPBBPPVVVV",
        "VVVVVPPPBBBBPPPVVVVV",
        "VVVVVVVPPPPPPVVVVVVV",
        "VVVVVVVVPPPPVVVVVVVV",
        "VVVVVVVVVVVVVVVVVVVV",
        "VVVVVVVVVVVVVVVVVVVV"
    )

    # F3: Peak pulse - expanded glow + brighter rim
    $coreF3 = @(
        "......VPPBBPPV......",
        "....VVPBBGGBBPVV....",
        "...VVPBBPPPPBBPVV...",
        "..VVPBPPVBBVPBPPVV..",
        ".VVPBPVPPBGGBPVBPPV.",
        ".VPBPPVPBGGGGBPBPPV.",
        "VPBPPVPBGGGGGBVPBPPV",
        "VPBPPVPBGGGGGBVPBPPV",
        "VPBPPVPBGGGGGBVPBPPV",
        "VPBPPVPBGGGGGBVPBPPV",
        "VPBPPVPBBGGGBBVPBPPV",
        "VPBPPVPPBGGBPPVPBPPV",
        "VPBPPVPPBBBBPPVPBPPV",
        "VPPBPVPPBBBBPPVPBPPV",
        "VPPBPVPPBBBBPPVPBPPV",
        "VPPBPPVPPBBPPVPPBPPV",
        "VPPBPPVPPBBPPVPPBPPV",
        "VVPBPPVPPBBPPVPPBPVV",
        "VVPPBPVPPBBPPVPBPPVV",
        "VVPPBPPVPPPPVPPBPPVV",
        "VVVPPBPVPPPPVPBPPVVV",
        "VVVPPBPPVPPVPPBPPVVV",
        "VVVVPPBBPPPPBBPPVVVV",
        "VVVVVPPBBBBBBPPVVVVV",
        "VVVVVVPPPPPPPPVVVVVV",
        "VVVVVVVPPPPPPVVVVVVV",
        "VVVVVVVVPPPPVVVVVVVV",
        "VVVVVVVVVVVVVVVVVVVV"
    )

    # F4: Settling transition back to F1
    $coreF4 = @(
        "......VVVVVVVV......",
        "....VVVPPPPPPVVV....",
        "...VVPPBBBBBBPPVV...",
        "..VVPBPPVVVVPPBPVV..",
        ".VVPBPVPPPPPPVPBPVV.",
        ".VPPBPVPPBBPPVPBPPV.",
        "VPPBPVPPBBBBPPVPBPPV",
        "VPPBPVPPBGGBPPVPBPPV",
        "VPBPPVPBBGGBBPVPBPPV",
        "VPBPPVPBGGGGBPVPBPPV",
        "VPBPPVPBBGGBBPVPBPPV",
        "VPBPPVPPBGGBPPVPBPPV",
        "VPBPPVPPBGGBPPVPBPPV",
        "VPBPPVPPBBBBPPVPBPPV",
        "VPPBPVPPPBBPPPVPBPPV",
        "VPPBPVPPPBBPPPVPBPPV",
        "VPPBPPVPPBBPPVPPBPPV",
        "VVPBPPVPPPPPPVPPBPVV",
        "VVPPBPVPPPPPPVPBPPVV",
        "VVPPBPPVVPPVVPPBPPVV",
        "VVVPPBPVPPPPVPBPPVVV",
        "VVVPPBPPVVVVPPBPPVVV",
        "VVVVPPBPPPPPPBPPVVVV",
        "VVVVVPPPBBBBPPPVVVVV",
        "VVVVVVPPPPPPPPVVVVVV",
        "VVVVVVVPPPPPPVVVVVVV",
        "VVVVVVVVVVVVVVVVVVVV",
        "VVVVVVVVVVVVVVVVVVVV"
    )

    $coreList = @($coreF1, $coreF2, $coreF3, $coreF4)
    $frames = New-Object 'System.Collections.Generic.List[System.Drawing.Bitmap]'

    for ($i = 0; $i -lt $coreList.Count; $i++) {
        $bmp = New-PixelCanvas -Width 48 -Height 48
        # Draw void core first so stone arch cleanly frames it
        Draw-AsciiLayer -Canvas $bmp -Rows $coreList[$i] -CharMap $charMap -OffsetX 14 -OffsetY 12
        Draw-AsciiLayer -Canvas $bmp -Rows $frameRows -CharMap $charMap -OffsetX 6 -OffsetY 7
        if ($i -eq 2) {
            Draw-AsciiLayer -Canvas $bmp -Rows $keystoneGlowRows -CharMap $charMap -OffsetX 20 -OffsetY 8
        }
        $frames.Add($bmp)
    }

    $idle01 = New-PixelCanvas -Width 48 -Height 48
    Draw-AsciiLayer -Canvas $idle01 -Rows $coreF1 -CharMap $charMap -OffsetX 14 -OffsetY 12
    Draw-AsciiLayer -Canvas $idle01 -Rows $frameRows -CharMap $charMap -OffsetX 6 -OffsetY 7

    $strip = Join-SpriteStrip -Frames $frames.ToArray()

    $metadata = @{
        name              = "DungeonGate"
        description       = "Outlineless 48x48 Ancient Stone Dungeon Gate with moss accents and animated purple void energy core (Ground Y=44)"
        cell_size_px      = @(48, 48)
        ground_y          = 44
        recommended_scale = 6
        animations        = @{
            idle = @{
                row    = 0
                frames = 4
                fps    = 5
                loop   = $true
            }
        }
    }

    return [PSCustomObject]@{
        Slug     = "dungeon_gate"
        Prefix   = "DungeonGate"
        Idle01   = $idle01
        Frames   = $frames.ToArray()
        Strip    = $strip
        Metadata = $metadata
    }
}
