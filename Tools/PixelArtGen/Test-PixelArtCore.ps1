# Test-PixelArtCore.ps1
# Unit tests for PixelArtCore.ps1 (4 scenarios using in-memory mock bitmaps).

$ErrorActionPreference = 'Stop'
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
. (Join-Path $scriptDir 'PaletteTokens.ps1')
. (Join-Path $scriptDir 'PixelArtCore.ps1')

$tokens = Get-PaletteTokens
$passed = 0
$total = 4

function Assert-True {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) {
        throw "ASSERTION FAILED: $Message"
    }
}

# Scenario 1: Valid sprite (clip=0, comps=1, stray=0, y_max=29, valid colors)
$bmp1 = New-PixelCanvas -Width 32 -Height 32
try {
    $map1 = @{ 'G' = $tokens['GOLD']; 'S' = $tokens['GOLD_SH'] }
    $rows1 = @(
        "GG",
        "GS",
        "SS"
    )
    Draw-AsciiLayer -Canvas $bmp1 -Rows $rows1 -CharMap $map1 -OffsetX 15 -OffsetY 27
    $res1 = Test-PixelAudit -Bitmap $bmp1 -Name "MockValid" -ExpectedGroundY 29
    Assert-True ($res1.AllOk -eq $true) "Scenario 1 should pass AllOk"
    Assert-True ($res1.Clip -eq 0 -and $res1.Comps -eq 1 -and $res1.Stray -eq 0 -and $res1.YMax -eq 29) "Scenario 1 metrics mismatch"
    $passed++
    Write-Host "[PASS] Scenario 1: Valid sprite passes all QA checks"
}
finally {
    $bmp1.Dispose()
}

# Scenario 2: Clipped sprite (touches x=0 border)
$bmp2 = New-PixelCanvas -Width 32 -Height 32
try {
    $map2 = @{ 'G' = $tokens['GOLD'] }
    Draw-AsciiLayer -Canvas $bmp2 -Rows @("GGG", "GGG") -CharMap $map2 -OffsetX 0 -OffsetY 15
    $res2 = Test-PixelAudit -Bitmap $bmp2 -Name "MockClipped"
    Assert-True ($res2.AllOk -eq $false) "Scenario 2 should fail AllOk"
    Assert-True ($res2.Clip -eq 2) "Scenario 2 expected clip=2, got $($res2.Clip)"
    $passed++
    Write-Host "[PASS] Scenario 2: Detects border clipping (clip=$($res2.Clip))"
}
finally {
    $bmp2.Dispose()
}

# Scenario 3: Disconnected component & stray pixel (<= 2px)
$bmp3 = New-PixelCanvas -Width 32 -Height 32
try {
    $map3 = @{ 'G' = $tokens['GOLD'] }
    Draw-AsciiLayer -Canvas $bmp3 -Rows @("GGG", "GGG", "GGG") -CharMap $map3 -OffsetX 10 -OffsetY 10
    Draw-AsciiLayer -Canvas $bmp3 -Rows @("G") -CharMap $map3 -OffsetX 20 -OffsetY 20
    $res3 = Test-PixelAudit -Bitmap $bmp3 -Name "MockStray"
    Assert-True ($res3.AllOk -eq $false) "Scenario 3 should fail AllOk"
    Assert-True ($res3.Comps -eq 2 -and $res3.Stray -eq 1) "Scenario 3 expected comps=2, stray=1; got comps=$($res3.Comps), stray=$($res3.Stray)"
    $passed++
    Write-Host "[PASS] Scenario 3: Detects disconnected stray pixel (comps=$($res3.Comps), stray=$($res3.Stray))"
}
finally {
    $bmp3.Dispose()
}

# Scenario 4: Forbidden pure #000000 / #FFFFFF and wrong ground_y
$bmp4 = New-PixelCanvas -Width 32 -Height 32
try {
    $map4 = @{
        'K' = [System.Drawing.Color]::FromArgb(255, 0, 0, 0)
        'W' = [System.Drawing.Color]::FromArgb(255, 255, 255, 255)
        'G' = $tokens['GOLD']
    }
    Draw-AsciiLayer -Canvas $bmp4 -Rows @("KWG", "GGG") -CharMap $map4 -OffsetX 14 -OffsetY 20
    $res4 = Test-PixelAudit -Bitmap $bmp4 -Name "MockForbidden" -ExpectedGroundY 29
    Assert-True ($res4.AllOk -eq $false) "Scenario 4 should fail AllOk"
    Assert-True ($res4.ForbiddenColors -eq 2) "Scenario 4 expected forbidden=2, got $($res4.ForbiddenColors)"
    Assert-True ($res4.YMax -eq 21) "Scenario 4 expected y_max=21, got $($res4.YMax)"
    $passed++
    Write-Host "[PASS] Scenario 4: Detects forbidden colors (#000000/#FFFFFF) and wrong ground_y"
}
finally {
    $bmp4.Dispose()
}

Write-Host "ALL UNIT TESTS PASSED: $passed / $total"
