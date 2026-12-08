# PaletteTokens.ps1
# Centralized Hue-Shifted Color Tokens (No pure #000000, no pure #FFFFFF)
# Follows PIXEL_ART_PIPELINE.md standard.

Add-Type -AssemblyName System.Drawing

function Get-PaletteTokens {
    [CmdletBinding()]
    param()

    return @{
        # Gold / Currency
        'GOLD_HI'      = [System.Drawing.Color]::FromArgb(255, 252, 236, 152)
        'GOLD'         = [System.Drawing.Color]::FromArgb(255, 242, 206, 92)
        'GOLD_MID'     = [System.Drawing.Color]::FromArgb(255, 214, 168, 62)
        'GOLD_SH'      = [System.Drawing.Color]::FromArgb(255, 176, 130, 48)
        'GOLD_DEEP'    = [System.Drawing.Color]::FromArgb(255, 124, 82, 34)

        # Human Skin & Eyes
        'SKIN_HI'      = [System.Drawing.Color]::FromArgb(255, 238, 184, 166)
        'SKIN'         = [System.Drawing.Color]::FromArgb(255, 224, 162, 150)
        'SKIN_SH'      = [System.Drawing.Color]::FromArgb(255, 180, 125, 123)
        'EYES'         = [System.Drawing.Color]::FromArgb(255, 36, 38, 66)

        # Beard & Hair
        'BEARD_HI'     = [System.Drawing.Color]::FromArgb(255, 138, 86, 60)
        'BEARD'        = [System.Drawing.Color]::FromArgb(255, 98, 58, 44)
        'BEARD_SH'     = [System.Drawing.Color]::FromArgb(255, 64, 38, 34)

        # Leather, Cloth & Boots
        'LEATHER_HI'   = [System.Drawing.Color]::FromArgb(255, 154, 104, 68)
        'LEATHER'      = [System.Drawing.Color]::FromArgb(255, 122, 82, 54)
        'LEATHER_SH'   = [System.Drawing.Color]::FromArgb(255, 76, 48, 34)
        'SHIRT'        = [System.Drawing.Color]::FromArgb(255, 186, 168, 148)
        'SHIRT_SH'     = [System.Drawing.Color]::FromArgb(255, 134, 118, 108)
        'BOOT_DARK'    = [System.Drawing.Color]::FromArgb(255, 46, 38, 44)

        # Steel & Wood
        'STEEL_BRIGHT' = [System.Drawing.Color]::FromArgb(255, 212, 220, 242)
        'STEEL_MID'    = [System.Drawing.Color]::FromArgb(255, 132, 142, 174)
        'STEEL_DARK'   = [System.Drawing.Color]::FromArgb(255, 62, 68, 96)
        'WOOD'         = [System.Drawing.Color]::FromArgb(255, 152, 106, 68)
        'WOOD_SH'      = [System.Drawing.Color]::FromArgb(255, 98, 66, 42)

        # Ancient Stone & Moss
        'STONE_HI'     = [System.Drawing.Color]::FromArgb(255, 146, 148, 168)
        'STONE_MID'    = [System.Drawing.Color]::FromArgb(255, 102, 104, 126)
        'STONE_SH'     = [System.Drawing.Color]::FromArgb(255, 66, 68, 88)
        'STONE_DEEP'   = [System.Drawing.Color]::FromArgb(255, 42, 42, 58)
        'MOSS'         = [System.Drawing.Color]::FromArgb(255, 82, 124, 78)
        'MOSS_SH'      = [System.Drawing.Color]::FromArgb(255, 50, 82, 54)

        # Dungeon Void / Energy
        'VOID_DEEP'    = [System.Drawing.Color]::FromArgb(255, 26, 18, 44)
        'VOID_MID'     = [System.Drawing.Color]::FromArgb(255, 68, 38, 112)
        'VOID_BRIGHT'  = [System.Drawing.Color]::FromArgb(255, 136, 78, 206)
        'VOID_GLOW'    = [System.Drawing.Color]::FromArgb(255, 198, 148, 246)

        # Rare Tier (Sapphire / Aqua Steel)
        'RARE_HI'      = [System.Drawing.Color]::FromArgb(255, 168, 228, 255)
        'RARE_MID'     = [System.Drawing.Color]::FromArgb(255, 76, 168, 242)
        'RARE_DARK'    = [System.Drawing.Color]::FromArgb(255, 38, 92, 168)

        # Epic Tier (Arcane Amethyst)
        'EPIC_HI'      = [System.Drawing.Color]::FromArgb(255, 226, 174, 255)
        'EPIC_MID'     = [System.Drawing.Color]::FromArgb(255, 154, 82, 224)
        'EPIC_DARK'    = [System.Drawing.Color]::FromArgb(255, 84, 40, 138)

        # Torch Fire & Dark Indigo Walls (Main Menu)
        'FIRE_HI'      = [System.Drawing.Color]::FromArgb(255, 255, 228, 132)
        'FIRE_MID'     = [System.Drawing.Color]::FromArgb(255, 242, 142, 56)
        'FIRE_DARK'    = [System.Drawing.Color]::FromArgb(255, 176, 68, 42)
        'INDIGO_DEEP'  = [System.Drawing.Color]::FromArgb(255, 20, 18, 32)
        'INDIGO_MID'   = [System.Drawing.Color]::FromArgb(255, 32, 29, 48)
        'INDIGO_LIGHT' = [System.Drawing.Color]::FromArgb(255, 48, 44, 70)
    }
}
