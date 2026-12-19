# Build each Windows shell size from the same vector paths. No network or external tools.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
[xml]$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'ScreenTree.svg') -Raw
function Render-ScreenTreeMark([int]$size) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $dc = $visual.RenderOpen()
    $pixels=if($size -le 128){4*$size}else{$size}
    $dc.PushTransform([Windows.Media.ScaleTransform]::new($pixels/256.0,$pixels/256.0))
    foreach($part in $source.svg.path){
        $brush = [Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString($part.fill))
        $shape = [Windows.Media.Geometry]::Parse($part.d)
        $dc.DrawGeometry($brush,$null,$shape)
    }
    $dc.Pop()
    $dc.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($pixels,$pixels,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    if($pixels -ne $size){
        $small=[Windows.Media.DrawingVisual]::new()
        [Windows.Media.RenderOptions]::SetBitmapScalingMode($small,[Windows.Media.BitmapScalingMode]::HighQuality)
        $ctx=$small.RenderOpen()
        $ctx.DrawImage($bitmap,[Windows.Rect]::new(0,0,$size,$size))
        $ctx.Close()
        $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
        $bitmap.Render($small)
    }
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new()
    $encoder.Save($stream)
    $png = $stream.ToArray()
    $stream.Dispose()
    return ,$png
}
$sizes = @(16,20,24,32,40,48,64,96,128,256)
$images = @{}
$ico = [IO.MemoryStream]::new()
$writer = [IO.BinaryWriter]::new($ico)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$sizes.Count)
$offset = 6+16*$sizes.Count
foreach($size in $sizes){
    $images[$size]=Render-ScreenTreeMark $size
    $unit=$size%256
    $writer.Write([byte[]]($unit,$unit,0,0,1,0,32,0))
    $writer.Write([int]$images[$size].Length)
    $writer.Write([int]$offset)
    $offset+=$images[$size].Length
}
foreach($size in $sizes){$writer.Write([byte[]]$images[$size])}
$writer.Flush()
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'ScreenTree.ico'),$ico.ToArray())
$writer.Dispose()
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'ScreenTree.png'),(Render-ScreenTreeMark 1024))
$preview=Join-Path $PSScriptRoot '..\build'
if(Test-Path -LiteralPath $preview) {
    foreach($size in $sizes){[IO.File]::WriteAllBytes((Join-Path $preview "icon-$size.png"),$images[$size])}
}
