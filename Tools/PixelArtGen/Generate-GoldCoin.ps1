# Generate-GoldCoin.ps1
# Generates static 32x32 Outlineless Hue-Shifted Gold Coin icon (no animation).

function New-GoldCoinAsset {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][hashtable]$Tokens
    )

    $charMap = @{
        'H' = $Tokens['GOLD_HI']
        'G' = $Tokens['GOLD']
        'M' = $Tokens['GOLD_MID']
        'S' = $Tokens['GOLD_SH']
        'D' = $Tokens['GOLD_DEEP']
    }

    # 20x20 angled 3/4 coin placed centered at OffsetX=6, OffsetY=6 (x=6..25, y=6..25)
    # Embossed upright diamond crest at center + subtle top-left specular shine
    $coinRows = @(
        "......HHHHGG........",
        "....HHGGGGGGMM......",
        "...HGGSSSMMMGGS.....",
        "..HGGSSMMMMMMGGS....",
        ".HGSSMMHHMMMMMGGD...",
        ".HGSMMHHMMHMMMMGD...",
        "HGSMMMHMMHHSMMMGGD..",
        "HGSMMMMMHHGSMMMGGD..",
        "HGSMMMMHHGGSMMMGGD..",
        "HGSMMMMHHGGSMMMGGD..",
        "HGSMMMMHHGGSMMMGGD..",
        "HGSMMMMHHGGSMMMGGD..",
        "HGSMMMMMHGSSMMMGGD..",
        "MGSMMMMMMSSDMMMGGD..",
        ".MGSMMMMMMMMMMGGSD..",
        ".MGSSMMMMMMMMGGGDD..",
        "..MGGSSMMMMGGGGSDD..",
        "...MGGGGGGGGGGSDD...",
        "....MMGGGGGGSSDD....",
        "......SSSSDDDD......"
    )

    $bmp = New-PixelCanvas -Width 32 -Height 32
    Draw-AsciiLayer -Canvas $bmp -Rows $coinRows -CharMap $charMap -OffsetX 6 -OffsetY 6

    $metadata = @{
        name              = "GoldCoin"
        description       = "Outlineless 32x32 3/4 angled Gold Coin currency icon with embossed diamond emblem (static, no animation)"
        cell_size_px      = @(32, 32)
        ground_y          = $null
        recommended_scale = 6
        animations        = @{}
        static_icon       = "GoldCoin_icon.png"
    }

    return [PSCustomObject]@{
        Slug     = "gold_coin"
        Prefix   = "GoldCoin"
        Icon     = $bmp
        Metadata = $metadata
    }
}
