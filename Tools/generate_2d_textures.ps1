Add-Type -AssemblyName System.Drawing

$projRoot = "c:\Users\MY ACER\Downloads\Path-to-Knowledge-2026-12-12_08-44-19-main\JiangeThreeKingdomsTD"
$artDir = "C:\Users\MY ACER\.gemini\antigravity\brain\b0e387f7-3d0c-4236-ab9b-da6fcf3220ce"

$portraitDir = Join-Path $projRoot "Assets\Resources\Portraits"
$fontDir = Join-Path $projRoot "Assets\Resources\Fonts"
$texDir = Join-Path $projRoot "Assets\Resources\Textures"

New-Item -ItemType Directory -Force -Path $portraitDir, $fontDir, $texDir | Out-Null

# 1. Copy Chinese brush calligraphy & crisp bold HD body TTF fonts (simhei replaces thin 1px simfang!)
Copy-Item "C:\Windows\Fonts\simkai.ttf" (Join-Path $fontDir "TitleCalligraphy.ttf") -Force
Copy-Item "C:\Windows\Fonts\simhei.ttf" (Join-Path $fontDir "BodyOrientalSerif.ttf") -Force
Write-Output "Copied TitleCalligraphy.ttf and HD BodyOrientalSerif.ttf (SimHei)"

# 2. Slice 5x2 Portrait Grids into 20 High-DPI 512x720 PNG portraits
function Slice-Grid5x2 {
    param(
        [string]$SheetPath,
        [string[]]$Names
    )
    $sheet = [System.Drawing.Bitmap]::FromFile($SheetPath)
    $cellW = [double]$sheet.Width / 5.0
    $cellH = [double]$sheet.Height / 2.0
    $padX = [int]($cellW * 0.035)
    $padY = [int]($cellH * 0.035)

    for ($row = 0; $row -lt 2; $row++) {
        for ($col = 0; $col -lt 5; $col++) {
            $idx = $row * 5 + $col
            $x = [int]($col * $cellW) + $padX
            $y = [int]($row * $cellH) + $padY
            $w = [int]$cellW - ($padX * 2)
            $h = [int]$cellH - ($padY * 2)

            $srcRect = New-Object System.Drawing.Rectangle($x, $y, $w, $h)
            $hdBmp = New-Object System.Drawing.Bitmap(512, 720)
            $g = [System.Drawing.Graphics]::FromImage($hdBmp)
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $dstRect = New-Object System.Drawing.Rectangle(0, 0, 512, 720)
            $g.DrawImage($sheet, $dstRect, $srcRect, [System.Drawing.GraphicsUnit]::Pixel)
            $g.Dispose()

            $outPath = Join-Path $portraitDir ($Names[$idx] + ".png")
            $hdBmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
            $hdBmp.Dispose()
            Write-Output ("Sliced HD portrait: {0}.png (512x720)" -f $Names[$idx])
        }
    }
    $sheet.Dispose()
}

$shuNames = @(
    "shu_01_guanyu", "shu_02_zhangfei", "shu_03_zhaoyun", "shu_04_zhugeliang", "shu_05_machao",
    "shu_06_huangzhong", "shu_07_jiangwei", "shu_08_weiyan", "shu_09_pangtong", "shu_10_fazheng"
)
$weiNames = @(
    "wei_01_caocao", "wei_02_zhangliao", "wei_03_simayi", "wei_04_xiahoudun", "wei_05_xuchu",
    "wei_06_dianwei", "wei_07_xiahouyuan", "wei_08_xuhuang", "wei_09_zhanghe", "wei_10_guojia"
)

Slice-Grid5x2 -SheetPath (Join-Path $artDir "shu_han_ten_generals_grid_1797498107105.jpg") -Names $shuNames
Slice-Grid5x2 -SheetPath (Join-Path $artDir "cao_wei_generals_sprite_sheet_1797498110279.jpg") -Names $weiNames

# 3. Generate High-Res Calligraphy Faction Banner Textures ("魏" and "蜀")
function New-FactionBanner {
    param(
        [string]$CharText,
        [System.Drawing.Color]$BgDark,
        [System.Drawing.Color]$BgAccent,
        [System.Drawing.Color]$BorderGold,
        [string]$OutFile
    )
    $bmp = New-Object System.Drawing.Bitmap(256, 384)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point(0, 384)),
        $BgAccent, $BgDark
    )
    $g.FillRectangle($grad, 0, 0, 256, 384)

    $penOuter = New-Object System.Drawing.Pen($BorderGold, 10)
    $penInner = New-Object System.Drawing.Pen($BorderGold, 3)
    $g.DrawRectangle($penOuter, 12, 12, 232, 360)
    $g.DrawRectangle($penInner, 26, 26, 204, 332)

    $font = New-Object System.Drawing.Font("KaiTi", 128, [System.Drawing.FontStyle]::Bold)
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = [System.Drawing.StringAlignment]::Center
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Center

    $shadowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(190, 0, 0, 0))
    $goldBrush = New-Object System.Drawing.SolidBrush($BorderGold)
    $g.DrawString($CharText, $font, $shadowBrush, (New-Object System.Drawing.RectangleF(4, 6, 256, 384)), $sf)
    $g.DrawString($CharText, $font, $goldBrush, (New-Object System.Drawing.RectangleF(0, 0, 256, 384)), $sf)

    $bmp.Save((Join-Path $texDir $OutFile), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $bmp.Dispose()
    Write-Output "Generated banner texture: $OutFile"
}

New-FactionBanner -CharText "魏" `
    -BgDark ([System.Drawing.Color]::FromArgb(255, 16, 22, 38)) `
    -BgAccent ([System.Drawing.Color]::FromArgb(255, 32, 46, 78)) `
    -BorderGold ([System.Drawing.Color]::FromArgb(255, 224, 186, 108)) `
    -OutFile "flag_wei.png"

New-FactionBanner -CharText "蜀" `
    -BgDark ([System.Drawing.Color]::FromArgb(255, 72, 18, 18)) `
    -BgAccent ([System.Drawing.Color]::FromArgb(255, 138, 32, 26)) `
    -BorderGold ([System.Drawing.Color]::FromArgb(255, 238, 198, 112)) `
    -OutFile "flag_shu.png"

# 4. Generate Soft Radial Particle Texture & Dark-Gold Ink Panel Texture
$glowBmp = New-Object System.Drawing.Bitmap(128, 128)
for ($y = 0; $y -lt 128; $y++) {
    for ($x = 0; $x -lt 128; $x++) {
        $dx = ($x - 63.5) / 63.5
        $dy = ($y - 63.5) / 63.5
        $d = [Math]::Sqrt($dx * $dx + $dy * $dy)
        $a = [int]([Math]::Max(0.0, 1.0 - $d) * [Math]::Max(0.0, 1.0 - $d) * 255.0)
        $glowBmp.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($a, 255, 255, 255))
    }
}
$glowBmp.Save((Join-Path $texDir "vfx_soft_glow.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$glowBmp.Dispose()
Write-Output "Generated vfx_soft_glow.png"
