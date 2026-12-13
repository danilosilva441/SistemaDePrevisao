$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$assetsDir = Join-Path $PSScriptRoot "assets"
New-Item -ItemType Directory -Path $assetsDir -Force | Out-Null
$destino = Join-Path $assetsDir "app.ico"

function New-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

$fontesInstaladas = (New-Object System.Drawing.Text.InstalledFontCollection).Families.Name
$nomeFonte = if ($fontesInstaladas -contains "Space Grotesk") { "Space Grotesk" } else { "Segoe UI" }

$tamanhos = @(16, 32, 48, 64, 256)
$imagensPng = New-Object 'System.Collections.Generic.List[byte[]]'

foreach ($sz in $tamanhos) {
    $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $escala = [float]$sz / 64.0
    $g.ScaleTransform($escala, $escala)

    # Fundo branco arredondado com borda sutil (#E2E8F0)
    $bgPath = New-RoundedRectPath 1 1 62 62 8
    $bgBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $bgPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 226, 232, 240), 1.5)
    $g.FillPath($bgBrush, $bgPath)
    $g.DrawPath($bgPen, $bgPath)

    # Texto "DS" centralizado (#0B5FFF)
    $font = New-Object System.Drawing.Font($nomeFonte, 24, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::World)
    $textBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 11, 95, 255))
    $fmt = New-Object System.Drawing.StringFormat
    $fmt.Alignment = [System.Drawing.StringAlignment]::Center
    $fmt.LineAlignment = [System.Drawing.StringAlignment]::Center
    $g.DrawString("DS", $font, $textBrush, [System.Drawing.RectangleF]::new(0, 6, 64, 34), $fmt)

    # 3 barras verdes (#22C55E) com opacidade progressiva
    $barras = @(
        @{ X = 16; Y = 48; W = 6; H = 6;  Alpha = 128 },
        @{ X = 26; Y = 44; W = 6; H = 10; Alpha = 191 },
        @{ X = 36; Y = 40; W = 6; H = 14; Alpha = 255 }
    )
    foreach ($b in $barras) {
        $p = New-RoundedRectPath $b.X $b.Y $b.W $b.H 1
        $br = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb($b.Alpha, 34, 197, 94))
        $g.FillPath($br, $p)
        $br.Dispose()
        $p.Dispose()
    }

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $imagensPng.Add($ms.ToArray())

    $ms.Dispose(); $fmt.Dispose(); $textBrush.Dispose(); $font.Dispose()
    $bgPen.Dispose(); $bgBrush.Dispose(); $bgPath.Dispose(); $g.Dispose(); $bmp.Dispose()
}

# Grava cabeçalho binário padrão do Windows (.ico)
$fs = [System.IO.File]::Create($destino)
$bw = New-Object System.IO.BinaryWriter($fs)

$bw.Write([uint16]0)                   # Reservado
$bw.Write([uint16]1)                   # Tipo: 1 = ICO
$bw.Write([uint16]$imagensPng.Count)   # Quantidade de imagens

$offset = 6 + (16 * $imagensPng.Count)
for ($i = 0; $i -lt $imagensPng.Count; $i++) {
    $sz = $tamanhos[$i]
    $png = $imagensPng[$i]
    $dim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }

    $bw.Write($dim)                    # Largura
    $bw.Write($dim)                    # Altura
    $bw.Write([byte]0)                 # Paleta
    $bw.Write([byte]0)                 # Reservado
    $bw.Write([uint16]1)               # Planos de cor
    $bw.Write([uint16]32)              # Bits por pixel
    $bw.Write([uint32]$png.Length)     # Tamanho em bytes
    $bw.Write([uint32]$offset)         # Offset no arquivo
    $offset += $png.Length
}

foreach ($png in $imagensPng) {
    $bw.Write($png)
}

$bw.Dispose()
$fs.Dispose()

Write-Host "Icone valido gerado em: $destino" -ForegroundColor Green