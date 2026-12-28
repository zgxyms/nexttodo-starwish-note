$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$folder=Join-Path $PSScriptRoot 'assets'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
function P([float]$x,[float]$y){[Drawing.PointF]::new($x,$y)}
$bmp=[Drawing.Bitmap]::new(256,256,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($bmp)
$g.Clear([Drawing.Color]::Transparent)
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$path=[Drawing.Drawing2D.GraphicsPath]::new()
$path.StartFigure()
$path.AddBezier((P 24 38),(P 24 25),(P 32 18),(P 45 18))
$path.AddLine((P 45 18),(P 211 18))
$path.AddBezier((P 211 18),(P 224 18),(P 232 27),(P 232 40))
$path.AddLine((P 232 40),(P 232 163))
$path.AddLine((P 232 163),(P 165 230))
$path.AddLine((P 165 230),(P 45 230))
$path.AddBezier((P 45 230),(P 32 230),(P 24 221),(P 24 208))
$path.CloseFigure()
$fill=[Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.RectangleF]::new(20,16,216,216),[Drawing.Color]::FromArgb(255,76,91,167),[Drawing.Color]::FromArgb(255,46,32,83),45.0)
$g.FillPath($fill,$path)
$outline=[Drawing.Pen]::new([Drawing.Color]::FromArgb(255,132,143,218),5)
$outline.LineJoin=[Drawing.Drawing2D.LineJoin]::Round
$g.DrawPath($outline,$path)
$fold=[Drawing.Drawing2D.GraphicsPath]::new()
$fold.AddLine((P 165 230),(P 165 178))
$fold.AddBezier((P 165 178),(P 165 168),(P 174 163),(P 184 163))
$fold.AddLine((P 184 163),(P 232 163))
$fold.CloseFigure()
$foldBrush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(255,186,181,237))
$g.FillPath($foldBrush,$fold);$g.DrawPath($outline,$fold)
$star=[Collections.Generic.List[Drawing.PointF]]::new()
for($i=0;$i -lt 10;$i++){$r=if($i%2 -eq 0){39}else{17};$a=(-90+$i*36)*[Math]::PI/180;$star.Add((P (118+$r*[Math]::Cos($a)) (99+$r*[Math]::Sin($a))))}
$starBrush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(255,245,226,157))
$g.FillPolygon($starBrush,$star.ToArray())
$spark=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(255,218,224,255));foreach($pos in @(@(53,51,4),@(183,54,6),@(189,114,4),@(59,121,3))){$g.FillEllipse($spark,[float]$pos[0],[float]$pos[1],[float]$pos[2],[float]$pos[2])};$spark.Dispose()
$line=[Drawing.Pen]::new([Drawing.Color]::FromArgb(225,194,203,250),8);$line.StartCap=$line.EndCap=[Drawing.Drawing2D.LineCap]::Round
$g.DrawLine($line,(P 55 159),(P 133 159));$g.DrawLine($line,(P 55 181),(P 112 181))
$png=Join-Path $folder 'starwish-note.png';$bmp.Save($png,[Drawing.Imaging.ImageFormat]::Png)
$images=@()
foreach($size in @(16,24,32,48,64,128,256)){$scaled=[Drawing.Bitmap]::new($size,$size,[Drawing.Imaging.PixelFormat]::Format32bppArgb);$sg=[Drawing.Graphics]::FromImage($scaled);$sg.Clear([Drawing.Color]::Transparent);$sg.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic;$sg.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::HighQuality;$sg.DrawImage($bmp,0,0,$size,$size);$mem=[IO.MemoryStream]::new();$scaled.Save($mem,[Drawing.Imaging.ImageFormat]::Png);$images+=@{Size=$size;Data=$mem.ToArray()};$mem.Dispose();$sg.Dispose();$scaled.Dispose()}
$out=[IO.File]::Create((Join-Path $folder 'starwish-note.ico'));$bw=[IO.BinaryWriter]::new($out)
try{$bw.Write([uint16]0);$bw.Write([uint16]1);$bw.Write([uint16]$images.Count);$offset=6+16*$images.Count;foreach($entry in $images){$dim=if($entry.Size -eq 256){0}else{$entry.Size};$bw.Write([byte]$dim);$bw.Write([byte]$dim);$bw.Write([byte]0);$bw.Write([byte]0);$bw.Write([uint16]1);$bw.Write([uint16]32);$bw.Write([uint32]$entry.Data.Length);$bw.Write([uint32]$offset);$offset+=$entry.Data.Length};foreach($entry in $images){$bw.Write([byte[]]$entry.Data)}}finally{$bw.Dispose();$out.Dispose();$g.Dispose();$bmp.Dispose();$path.Dispose();$fill.Dispose();$fold.Dispose();$foldBrush.Dispose();$outline.Dispose();$starBrush.Dispose();$line.Dispose()}
Write-Host 'Generated multi-size note icon (16 to 256 pixels).'
