# One path for the WPF header, SVG, PNG and Windows icon. Run with PowerShell 7 in STA.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$root = $PSScriptRoot
$folder = Join-Path $root 'logo'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
[xml]$source = Get-Content (Join-Path $root 'src/LunaMark.xaml') -Raw
$path = $source.DocumentElement.InnerText.Trim()
$shape = [Windows.Media.Geometry]::Parse($path)
$shape.Freeze()
$black = [Windows.Media.Brushes]::Black
$white = [Windows.Media.Brushes]::White

function New-LunaRaster([int]$Size, $Brush, [bool]$Icon = $false, [bool]$Preview = $false) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $ctx = $visual.RenderOpen()
    $width = if ($Preview) { 2*$Size } else { $Size }
    $scale = $Size / 100.0
    if ($Preview) {
        $ctx.DrawRectangle($white,$null,[Windows.Rect]::new(0,0,$Size,$Size))
        $ctx.DrawRectangle($black,$null,[Windows.Rect]::new($Size,0,$Size,$Size))
        $scale *= 0.65
    }
    $pad = ($Size-100*$scale)/2
    $pen = $null
    if ($Icon) {
        # Thin white edge keeps the black silhouette legible on a dark Windows taskbar.
        $pen = [Windows.Media.Pen]::new($white,[Math]::Max(1.5,0.85/$scale)*2)
        $pen.LineJoin = 'Round'
    }
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new($pad,$pad))
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new($scale,$scale))
    if ($Icon) { $ctx.DrawGeometry($white,$pen,$shape) }
    $ctx.DrawGeometry($Brush,$null,$shape)
    if ($Preview) {
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new($Size/$scale,0))
        $ctx.DrawGeometry($white,$null,$shape)
        $ctx.Pop()
    }
    $ctx.Pop()
    $ctx.Pop()
    $ctx.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($width,$Size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $png = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new()
    $png.Save($stream)
    $bytes = $stream.ToArray()
    $stream.Dispose()
    return ,$bytes
}
foreach ($name in 'black','white') {
    $brush = if ($name -eq 'black') { $black } else { $white }
    $svg = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100" width="1024" height="1024"><title>Luna</title><path fill="' + $name + '" d="' + $path + '"/></svg>'
    [IO.File]::WriteAllText("$folder/luna-$name.svg",$svg)
    [IO.File]::WriteAllBytes("$folder/luna-$name.png",(New-LunaRaster 1024 $brush))
}
[IO.File]::WriteAllBytes("$folder/preview.png",(New-LunaRaster 320 $black $false $true))

function New-LunaState([int]$Size,[string]$Letter) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $ctx = $visual.RenderOpen()
    $face = [Windows.Media.Typeface]::new([Windows.Media.FontFamily]::new('Microsoft YaHei UI'),
        [Windows.FontStyles]::Normal,[Windows.FontWeights]::Normal,[Windows.FontStretches]::Normal)
    $text = [Windows.Media.FormattedText]::new($Letter,[Globalization.CultureInfo]::GetCultureInfo('zh-CN'),
        [Windows.FlowDirection]::LeftToRight,$face,100.0,$black,1.0)
    $glyph = $text.BuildGeometry([Windows.Point]::new(0,0))
    $box = $glyph.Bounds
    $scale = ($Size * .88) / [Math]::Max($box.Width,$box.Height)
    $tx = ($Size - $box.Width * $scale)/2 - $box.Left * $scale
    $ty = ($Size - $box.Height * $scale)/2 - $box.Top * $scale
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new($tx,$ty))
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new($scale,$scale))
    $halo = [Windows.Media.Pen]::new($white, 2.0*[Math]::Max(.75,$Size*.032)/$scale)
    $halo.LineJoin = 'Round'
    $ctx.DrawGeometry($white,$halo,$glyph)
    $ctx.DrawGeometry($black,[Windows.Media.Pen]::new($black,1.25),$glyph)
    $ctx.Pop()
    $ctx.Pop()
    $ctx.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($Size,$Size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $png = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new()
    $png.Save($stream)
    $bytes = $stream.ToArray()
    $stream.Dispose()
    return ,$bytes
}

$sizes = @(16,20,24,32,40,48,64,96,128,256)
function Write-LunaIcon([string]$File,[string]$Letter) {
    $frames = foreach ($size in $sizes) {
        if ($Letter) { New-LunaState $size $Letter } else { New-LunaRaster $size $black $true }
    }
    $stream = [IO.MemoryStream]::new()
    $writer = [IO.BinaryWriter]::new($stream)
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $offset = 6+16*$sizes.Count
    for ($i=0;$i -lt $sizes.Count;$i++) {
        $dim = [byte]($sizes[$i]%256)
        $writer.Write($dim)
        $writer.Write($dim)
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$frames[$i].Length)
        $writer.Write([uint32]$offset)
        $offset += $frames[$i].Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
    $writer.Flush()
    [IO.File]::WriteAllBytes($File,$stream.ToArray())
    $writer.Dispose()
    $stream.Dispose()
}
Write-LunaIcon "$root/src/moon.ico" ''
Write-LunaIcon "$root/src/luna-zh.ico" '中'
Write-LunaIcon "$root/src/luna-en.ico" '英'
Copy-Item "$root/src/moon.ico" "$folder/luna.ico" -Force
