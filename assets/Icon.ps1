using namespace System.Windows.Media
using namespace System.Windows.Media.Imaging
Add-Type -AssemblyName PresentationCore,WindowsBase
[xml]$svg=Get-Content "$PSScriptRoot/bus.svg" -Raw
$frames=foreach($size in 16,24,32,48,64,128,256){
 $v=[DrawingVisual]::new()
 $d=$v.RenderOpen()
 $d.PushTransform([ScaleTransform]::new($size/130,$size/130))
 $d.PushTransform([TranslateTransform]::new(5,5))
 $d.PushTransform([RotateTransform]::new(10,60,60))
 foreach($e in $svg.svg.g.ChildNodes){
  $fill=if($e.fill){[Brush]$e.fill}
  $pen=if($e.stroke){[Pen]::new([Brush]$e.stroke,[double]$e.'stroke-width')}
  if($pen){$pen.StartLineCap=$pen.EndLineCap='Round'}
  switch($e.LocalName){
   path {$d.DrawGeometry($fill,$pen,[Geometry]::Parse($e.d))}
   rect {$d.DrawRoundedRectangle($fill,$null,[Windows.Rect]::new($e.x,$e.y,$e.width,$e.height),$e.rx,$e.rx)}
   circle {$d.DrawEllipse($fill,$null,[Windows.Point]::new($e.cx,$e.cy),$e.r,$e.r)}
  }
 }
 $d.Close()
 $b=[RenderTargetBitmap]::new($size,$size,96,96,[PixelFormats]::Pbgra32)
 $b.Render($v)
 $enc=[PngBitmapEncoder]::new()
 $enc.Frames.Add([BitmapFrame]::Create($b))
 $stream=[IO.MemoryStream]::new()
 $enc.Save($stream)
 [pscustomobject]@{Size=$size%256;Data=$stream.ToArray()}
}
$w=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot/bus.ico"))
$w.Write([int]65536)
$w.Write([int16]$frames.Count)
$offset=6+16*$frames.Count
foreach($f in $frames){
 $w.Write([int]($f.Size*257))
 $w.Write([int]2097153)
 $w.Write($f.Data.Length)
 $w.Write($offset)
 $offset+=$f.Data.Length
}
foreach($f in $frames){$w.Write($f.Data)}
$w.Close()
