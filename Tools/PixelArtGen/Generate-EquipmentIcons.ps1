# Generate-EquipmentIcons.ps1
# Generates 12 Outlineless Hue-Shifted 32x32 icons: 3 equipment types (Sword, Armor, Boots) x 4 rarity tiers (Common, Rare, Epic, Legendary).

function Get-TierEquipmentPalette {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][hashtable]$Tokens,
        [Parameter(Mandatory)][ValidateSet('Common', 'Rare', 'Epic', 'Legendary')][string]$Tier
    )

    # Shared leather/wood/sole base, tier-shifted primary metal, trim & gem accents
    switch ($Tier) {
        'Common' {
            return @{
                'T' = $Tokens['STEEL_BRIGHT']
                '4' = $Tokens['STEEL_MID']
                'M' = $Tokens['STEEL_DARK']
                'H' = $Tokens['GOLD_HI']
                'G' = $Tokens['GOLD']
                '3' = $Tokens['GOLD_SH']
                'D' = $Tokens['GOLD_DEEP']
                'W' = $Tokens['WOOD']
                '5' = $Tokens['WOOD_SH']
                'A' = $Tokens['LEATHER_HI']
                'L' = $Tokens['LEATHER']
                'N' = $Tokens['LEATHER_SH']
                'O' = $Tokens['BOOT_DARK']
                'X' = $Tokens['STEEL_BRIGHT'] # core gem / accent
                'Y' = $Tokens['STEEL_MID']
            }
        }
        'Rare' {
            return @{
                'T' = $Tokens['RARE_HI']
                '4' = $Tokens['RARE_MID']
                'M' = $Tokens['RARE_DARK']
                'H' = $Tokens['STEEL_BRIGHT']
                'G' = $Tokens['STEEL_MID']
                '3' = $Tokens['STEEL_DARK']
                'D' = $Tokens['INDIGO_LIGHT']
                'W' = $Tokens['RARE_DARK']
                '5' = $Tokens['INDIGO_MID']
                'A' = $Tokens['RARE_MID']
                'L' = $Tokens['RARE_DARK']
                'N' = $Tokens['STONE_DEEP']
                'O' = $Tokens['INDIGO_DEEP']
                'X' = $Tokens['GOLD_HI']
                'Y' = $Tokens['GOLD']
            }
        }
        'Epic' {
            return @{
                'T' = $Tokens['EPIC_HI']
                '4' = $Tokens['EPIC_MID']
                'M' = $Tokens['EPIC_DARK']
                'H' = $Tokens['GOLD_HI']
                'G' = $Tokens['GOLD']
                '3' = $Tokens['GOLD_SH']
                'D' = $Tokens['VOID_DEEP']
                'W' = $Tokens['VOID_MID']
                '5' = $Tokens['VOID_DEEP']
                'A' = $Tokens['EPIC_MID']
                'L' = $Tokens['VOID_MID']
                'N' = $Tokens['VOID_DEEP']
                'O' = $Tokens['INDIGO_DEEP']
                'X' = $Tokens['VOID_GLOW']
                'Y' = $Tokens['VOID_BRIGHT']
            }
        }
        'Legendary' {
            return @{
                'T' = $Tokens['GOLD_HI']
                '4' = $Tokens['GOLD']
                'M' = $Tokens['GOLD_SH']
                'H' = $Tokens['FIRE_HI']
                'G' = $Tokens['FIRE_MID']
                '3' = $Tokens['FIRE_DARK']
                'D' = $Tokens['GOLD_DEEP']
                'W' = $Tokens['FIRE_DARK']
                '5' = $Tokens['GOLD_DEEP']
                'A' = $Tokens['GOLD']
                'L' = $Tokens['GOLD_SH']
                'N' = $Tokens['GOLD_DEEP']
                'O' = $Tokens['BOOT_DARK']
                'X' = $Tokens['RARE_HI']
                'Y' = $Tokens['RARE_MID']
            }
        }
    }
}

function New-TieredEquipmentIcons {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][hashtable]$Tokens
    )

    # 1. Sword templates (Base for Common/Rare, Ornate wider-guard + gem core for Epic/Legendary)
    $swordBaseRows = @(
        "..................TTTT",
        ".................TTT44",
        "................TT444M",
        "...............TT444MM",
        "..............TT444MM.",
        ".............TT444MM..",
        "............TT444MM...",
        "...........TT444MM....",
        "..........TT444MM.....",
        ".........TT444MM......",
        "....HH..TT444MM.......",
        "...HGGTTT444MM........",
        "....3GGTT44MM.........",
        ".....3GGGGMM..........",
        ".....W5GGGG...........",
        "....W5..3GG3..........",
        "...W5....3G3..........",
        "..W5......3D..........",
        ".HG5..................",
        "HG3...................",
        "G3D...................",
        ".D...................."
    )

    $swordOrnateRows = @(
        "..................TTTT",
        ".................TTTX4",
        "................TTTX4M",
        "...............TTTX4MM",
        "..............TTTX4MM.",
        ".............TTTX4MM..",
        "............TTTX4MM...",
        "...........TTTX4MM....",
        "..........TTTX4MM.....",
        "...HH....TTTX4MM......",
        "..HGGH..TT444MM.......",
        "...3GGTTT444MM........",
        "....3GGXX44MM.........",
        ".....3GXYGMM..........",
        ".....W5GGGG3..........",
        "....W5..3GG3D.........",
        "...W5....3GG3.........",
        "..W5......3G3D........",
        ".HG5.......3D.........",
        "HX3...................",
        "G3D...................",
        ".D...................."
    )

    # 2. Armor templates (Base vs Ornate high-pauldron + chest gem)
    $armorBaseRows = @(
        "....TTTT......TTTT....",
        "..TTT444M....M444TTT..",
        ".TT44444MM..MM44444MM.",
        ".T4444444MMMM444444MM.",
        "TT4444TTTT44TTTT4444MM",
        "T444MTT4444444444M44MM",
        "444MMT4444TT44444MM4MM",
        ".MMM.T4444TT44444M.MM.",
        ".....T4444TT44444M....",
        ".....T44444444444M....",
        ".....444444444444M....",
        ".....44444444444MM....",
        ".....44444444444MM....",
        "....AAALLLHHLLLNNA....",
        "....LLLLLLGGLLLLNN....",
        "....NNNNNN33NNNNNN....",
        "....T4444MTT44444M....",
        "....T4444M4444444M....",
        "...TT4444M4444444MM...",
        "...444444M4444444MM...",
        "...MMMMMMM..MMMMMMM...",
        "....MMMMM....MMMMM...."
    )

    $armorOrnateRows = @(
        "...HHHTT......TTHHH...",
        "..HGG444M....M444GGH..",
        ".TG44444MM..MM44444GT.",
        "TT4444444MMMM4444444MM",
        "T44444TTTTXXTTTT44444M",
        "4444MTT444XY44444M444M",
        "444MMT444XXYX4444MM4MM",
        ".MMM.T4444YY44444M.MM.",
        ".....T4444TT44444M....",
        ".....T4444TT44444M....",
        ".....444444444444M....",
        ".....44444444444MM....",
        ".....44444444444MM....",
        "....HHGLLLXXLLLGHH....",
        "....GGLLLLXYLLLLGG....",
        "....33NNNN33NNNN33....",
        "....T4444MTT44444M....",
        "....T4444M4444444M....",
        "...TT4444M4444444MM...",
        "...444444M4444444MM...",
        "...GMMMMMM..MMMMMMG...",
        "....MMMMM....MMMMM...."
    )

    # 3. Boots templates (Base vs Winged-cuff Ornate)
    $bootsBaseRows = @(
        "....HHGGGGGG33........",
        "...HGGGGGGGGG33.......",
        "...33AAAAAAALN3.......",
        "....AAALLLLLNN........",
        "....AALLLLLLNN........",
        "....AALLLGGNNN........",
        "....AALLL33NNN........",
        "....AALLLLLNNN........",
        "....AALLLLLNNN........",
        "....ALLLLLLNNNN.......",
        "....ALLLLLLNNNNTT.....",
        "...AALLLLLLNNNTTT44...",
        "...AALLLLLLNNTT4444M..",
        "...ALLLLLLLNNT44444MM.",
        "..AALLLLLLLNN4444444MM",
        "..ALLLLLLLLNN4444444MM",
        "..NNNNNNNNNNNMMMMMMMMM",
        "..OOOOOOOOOOOOOOOOOOOO",
        "..OOOOOOOOOOOOOOOOOOOO",
        "...OOOOOOOO...OOOOOOOO"
    )

    $bootsOrnateRows = @(
        ".TT.HHGGGGGG33........",
        "..TTHGGGGGGGG33.......",
        "...33AAAAAAALN3.......",
        "....AAALLLLLNN........",
        "....AALLLXXNNN........",
        "....AALLLXYNNN........",
        "....AALLLGGNNN........",
        "....AALLLLLNNN........",
        "....AALLLLLNNN........",
        "....ALLLLLLNNNN.......",
        "....ALLLLLLNNNNTT.....",
        "...AALLLLLLNNNTTT44...",
        "...AALLLLLLNNTTXX44M..",
        "...ALLLLLLLNNT44444MM.",
        "..AALLLLLLLNN4444444MM",
        "..ALLLLLLLLNN4444444MM",
        "..GGNNNNNNNNNMMMMMMMMM",
        "..OOOOOOOOOOOOOOOOOOOO",
        "..OOOOOOOOOOOOOOOOOOOO",
        "...OOOOOOOO...OOOOOOOO"
    )

    $tiers = @('Common', 'Rare', 'Epic', 'Legendary')
    $results = New-Object 'System.Collections.Generic.List[object]'

    foreach ($tier in $tiers) {
        $map = Get-TierEquipmentPalette -Tokens $Tokens -Tier $tier
        $useOrnate = ($tier -eq 'Epic' -or $tier -eq 'Legendary')

        $swordBmp = New-PixelCanvas -Width 32 -Height 32
        Draw-AsciiLayer -Canvas $swordBmp -Rows $(if ($useOrnate) { $swordOrnateRows } else { $swordBaseRows }) -CharMap $map -OffsetX 5 -OffsetY 5

        $armorBmp = New-PixelCanvas -Width 32 -Height 32
        Draw-AsciiLayer -Canvas $armorBmp -Rows $(if ($useOrnate) { $armorOrnateRows } else { $armorBaseRows }) -CharMap $map -OffsetX 5 -OffsetY 5

        $bootsBmp = New-PixelCanvas -Width 32 -Height 32
        Draw-AsciiLayer -Canvas $bootsBmp -Rows $(if ($useOrnate) { $bootsOrnateRows } else { $bootsBaseRows }) -CharMap $map -OffsetX 5 -OffsetY 6

        $results.Add([PSCustomObject]@{
            Tier  = $tier
            Sword = $swordBmp
            Armor = $armorBmp
            Boots = $bootsBmp
        })
    }

    return $results.ToArray()
}
