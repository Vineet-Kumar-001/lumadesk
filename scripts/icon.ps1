Add-Type -AssemblyName System.Drawing
$bitmap=[Drawing.Bitmap]::new(256,256)
$graphics=[Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode='AntiAlias'
$graphics.FillEllipse([Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(22,24,32)),0,0,256,256)
$graphics.ScaleTransform(5.5,5.5)
$graphics.TranslateTransform(4,5)
function Add-LogoPolygon([int]$red,[int]$green,[int]$blue,[int[]]$coords) {
 $brush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb($red,$green,$blue))
 $points=for($i=0;$i -lt $coords.Length;$i+=2){[Drawing.Point]::new($coords[$i],$coords[$i+1])}
 $graphics.FillPolygon($brush,[Drawing.Point[]]$points)
 $brush.Dispose()
}
Add-LogoPolygon 165 147 255 @(3,31,15,5,23,5,11,31)
Add-LogoPolygon 108 98 255 @(14,31,24,9,29,19,23,31)
Add-LogoPolygon 88 216 253 @(26,31,31,21,36,31)
$stream=[IO.MemoryStream]::new()
$bitmap.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
$file=[IO.File]::Create("$PSScriptRoot\..\src\LumaDesk.ico")
$writer=[IO.BinaryWriter]::new($file)
$writer.Write([byte[]]@(0,0,1,0,1,0,0,0,0,0,1,0,32,0))
$writer.Write([int]$stream.Length)
$writer.Write([int]22)
$writer.Write($stream.ToArray())
$writer.Dispose()
$stream.Dispose()
$graphics.Dispose()
$bitmap.Dispose()
