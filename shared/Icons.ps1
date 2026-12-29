# Draws the icons of the apps and writes .ico and .png files into assets.
param([string]$Out = "$PSScriptRoot\assets")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase
New-Item -ItemType Directory -Force $Out | Out-Null
$ns = 'xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"'
# Every drawing is 256 x 256. Small sizes get a simpler drawing with thicker lines.
$tile = '<Rectangle Width="{0}" Height="{0}" Canvas.Left="{1}" Canvas.Top="{1}" RadiusX="{2}" RadiusY="{2}"><Rectangle.Fill><LinearGradientBrush StartPoint="0.1,0" EndPoint="0.9,1"><GradientStop Color="{3}" Offset="0"/><GradientStop Color="{4}" Offset="1"/></LinearGradientBrush></Rectangle.Fill></Rectangle>'
$icons = @{
  # An open box that receives a download.
  sdk = @{ from = '#1FB37C'; to = '#0A6B53'
    big = '<Path Fill="#FFFFFF" Data="M52,132 L128,170 L128,222 L52,184 Z"/><Path Fill="#C9F2E0" Data="M204,132 L128,170 L128,222 L204,184 Z"/><Path Fill="#8FDDBF" Data="M52,132 L90,113 L128,132 L166,113 L204,132 L128,170 Z"/><Path Stroke="#FFFFFF" StrokeThickness="20" StrokeStartLineCap="Round" StrokeEndLineCap="Round" StrokeLineJoin="Round" Data="M128,38 L128,104 M98,78 L128,108 L158,78"/>'
    small = '<Path Fill="#FFFFFF" Data="M40,140 L128,180 L216,140 L216,186 L128,228 L40,186 Z"/><Path Stroke="#FFFFFF" StrokeThickness="30" StrokeStartLineCap="Round" StrokeEndLineCap="Round" StrokeLineJoin="Round" Data="M128,36 L128,122 M88,86 L128,126 L168,86"/>' }
  # A shield with a keyhole between code brackets.
  auth = @{ from = '#3D9BFF'; to = '#0B4DB8'
    big = '<Path Fill="#FFFFFF" Data="M128,46 L186,66 L186,122 C186,164 162,194 128,210 C94,194 70,164 70,122 L70,66 Z"/><Path Fill="#0F57C6" Data="M128,94 A21,21 0 0 1 139,133 L146,166 L110,166 L117,133 A21,21 0 0 1 128,94 Z"/><Path Stroke="#BBDDFF" StrokeThickness="15" StrokeStartLineCap="Round" StrokeEndLineCap="Round" StrokeLineJoin="Round" Data="M50,96 L26,128 L50,160 M206,96 L230,128 L206,160"/>'
    small = '<Path Fill="#FFFFFF" Data="M128,30 L212,58 L212,124 C212,176 178,212 128,232 C78,212 44,176 44,124 L44,58 Z"/><Path Fill="#0F57C6" Data="M128,82 A30,30 0 0 1 144,137 L152,178 L104,178 L112,137 A30,30 0 0 1 128,82 Z"/>' }
  # Two server units and a padlock.
  server = @{ from = '#FF9A4D'; to = '#C2410C'
    big = '<Rectangle Canvas.Left="44" Canvas.Top="54" Width="168" Height="62" RadiusX="16" RadiusY="16" Fill="#FFFFFF"/><Rectangle Canvas.Left="44" Canvas.Top="130" Width="168" Height="62" RadiusX="16" RadiusY="16" Fill="#FFE3CF"/><Ellipse Canvas.Left="62" Canvas.Top="76" Width="18" Height="18" Fill="#1FA866"/><Ellipse Canvas.Left="62" Canvas.Top="152" Width="18" Height="18" Fill="#D9541A"/><Path Stroke="#E7A57E" StrokeThickness="9" StrokeStartLineCap="Round" StrokeEndLineCap="Round" Data="M98,85 L150,85 M98,161 L126,161"/><Rectangle Canvas.Left="140" Canvas.Top="148" Width="84" Height="70" RadiusX="15" RadiusY="15" Fill="#7C2608" Stroke="#D9541A" StrokeThickness="8"/><Path Stroke="#7C2608" StrokeThickness="14" Data="M161,150 L161,134 A21,21 0 0 1 203,134 L203,150"/><Ellipse Canvas.Left="173" Canvas.Top="172" Width="18" Height="18" Fill="#FFFFFF"/>'
    small = '<Rectangle Canvas.Left="34" Canvas.Top="48" Width="188" Height="70" RadiusX="16" RadiusY="16" Fill="#FFFFFF"/><Rectangle Canvas.Left="34" Canvas.Top="138" Width="188" Height="70" RadiusX="16" RadiusY="16" Fill="#FFFFFF"/><Ellipse Canvas.Left="56" Canvas.Top="68" Width="30" Height="30" Fill="#1FA866"/><Ellipse Canvas.Left="56" Canvas.Top="158" Width="30" Height="30" Fill="#C2410C"/>' }
}
# Small sizes are stored as bitmaps, because not every part of Windows reads PNG there.
function Get-Image($icon, $size, [bool]$bitmap) {
  $small = $size -le 24
  $shape = if ($small) { $tile -f 248, 4, 52, $icon.from, $icon.to } else { $tile -f 232, 12, 54, $icon.from, $icon.to }
  $xaml = "<Viewbox $ns Width=`"$size`" Height=`"$size`"><Canvas Width=`"256`" Height=`"256`">$shape$(if ($small) { $icon.small } else { $icon.big })</Canvas></Viewbox>"
  $v = [Windows.Markup.XamlReader]::Parse($xaml)
  $v.Measure((New-Object Windows.Size $size, $size)); $v.Arrange((New-Object Windows.Rect 0, 0, $size, $size)); $v.UpdateLayout()
  $r = New-Object Windows.Media.Imaging.RenderTargetBitmap $size, $size, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32)
  $r.Render($v)
  if ($bitmap) {
    $c = New-Object Windows.Media.Imaging.FormatConvertedBitmap $r, ([Windows.Media.PixelFormats]::Bgra32), $null, 0
    $line = $size * 4; $px = New-Object byte[] ($line * $size); $c.CopyPixels($px, $line, 0)
    $m = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $m
    $w.Write([int]40); $w.Write([int]$size); $w.Write([int]($size * 2)); $w.Write([uint16]1); $w.Write([uint16]32); 1..6 | ForEach-Object { $w.Write([int]0) }
    for ($y = $size - 1; $y -ge 0; $y--) { $w.Write($px, $y * $line, $line) }
    $w.Write((New-Object byte[] ([int][Math]::Ceiling($size / 32) * 4 * $size)))
    return , $m.ToArray()
  }
  $e = New-Object Windows.Media.Imaging.PngBitmapEncoder
  $e.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($r))
  $m = New-Object IO.MemoryStream
  $e.Save($m)
  , $m.ToArray()
}
foreach ($name in $icons.Keys) {
  $sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
  $pngs = @($sizes | ForEach-Object { , (Get-Image $icons[$name] $_ ($_ -lt 256)) })
  $m = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $m
  $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
  $at = 6 + 16 * $sizes.Count
  for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = [byte]($sizes[$i] % 256)
    $w.Write($s); $w.Write($s); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$at)
    $at += $pngs[$i].Length
  }
  foreach ($p in $pngs) { $w.Write([byte[]]$p) }
  [IO.File]::WriteAllBytes("$Out\$name.ico", $m.ToArray())
  [IO.File]::WriteAllBytes("$Out\$name.png", $pngs[-1])
}
