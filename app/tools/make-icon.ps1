# Genera app.ico dal logo vettoriale in Logo.xaml.
# Uso: powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1 -Logo <Logo.xaml> -Output <app.ico>
param(
    [Parameter(Mandatory)][string]$Logo,
    [Parameter(Mandatory)][string]$Output
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase

function Convert-ToPng($image, [int]$size) {
    $visual = New-Object Windows.Media.DrawingVisual
    $context = $visual.RenderOpen()
    $context.DrawImage($image, (New-Object Windows.Rect 0, 0, $size, $size))
    $context.Close()

    $bitmap = New-Object Windows.Media.Imaging.RenderTargetBitmap $size, $size, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = New-Object IO.MemoryStream
    $encoder.Save($stream)
    return , $stream.ToArray()
}

$reader = [IO.File]::OpenRead($Logo)
$image = [Windows.Markup.XamlReader]::Load($reader)['Logo']
$reader.Close()

# Un file .ico e' un indice seguito dalle immagini, qui in formato PNG.
$sizes = 16, 20, 24, 32, 40, 48, 64, 256
$pictures = @{}
foreach ($size in $sizes) { $pictures[$size] = Convert-ToPng $image $size }

$writer = New-Object IO.BinaryWriter ([IO.File]::Create($Output))
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
foreach ($size in $sizes) {
    $side = [byte]($size % 256)  # Nel formato .ico 256 si scrive 0.
    $writer.Write($side); $writer.Write($side); $writer.Write([uint16]0)
    $writer.Write([uint16]1); $writer.Write([uint16]32)
    $writer.Write([uint32]$pictures[$size].Length); $writer.Write([uint32]$offset)
    $offset += $pictures[$size].Length
}
foreach ($size in $sizes) { $writer.Write([byte[]]$pictures[$size]) }
$writer.Close()
