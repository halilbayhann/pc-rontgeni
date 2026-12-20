# PC Röntgeni derleme betiği. Windows'un içindeki derleyiciyi kullanır, kurulum gerekmez.
# Kullanım: .\derle.ps1            → ..\Uygulamalar\PC Röntgeni.exe
#           .\derle.ps1 -Test klasör → test\ kodu eklenmiş deneme sürümü
param([string]$Test='', [switch]$X86)
$ErrorActionPreference='Stop'
$kok=Split-Path -Parent $MyInvocation.MyCommand.Path; $k="$kok\kaynak"; $fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; if(-not (Test-Path "$fw\csc.exe")){ $fw="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319" }
$es=Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\microsoft.isam.esent.interop" -Recurse -Filter *.dll | Select-Object -First 1 -ExpandProperty FullName

# simge: her boy ayrı çizilir
if(-not (Test-Path "$k\simge.ico")){
  Add-Type -AssemblyName System.Drawing
  function Ciz([int]$n){
    $b=New-Object Drawing.Bitmap $n,$n,([Drawing.Imaging.PixelFormat]::Format32bppArgb); $g=[Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $s=$n/256.0
    $yol={param($x,$y,$w,$h,$r) $p=New-Object Drawing.Drawing2D.GraphicsPath; $d=$r*2; $p.AddArc($x,$y,$d,$d,180,90); $p.AddArc($x+$w-$d,$y,$d,$d,270,90); $p.AddArc($x+$w-$d,$y+$h-$d,$d,$d,0,90); $p.AddArc($x,$y+$h-$d,$d,$d,90,90); $p.CloseFigure(); $p}
    $renk={param($h) [Drawing.ColorTranslator]::FromHtml($h)}
    $z=New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.RectangleF 0,0,$n,$n),(& $renk '#173349'),(& $renk '#0A141D'),90
    $g.FillPath($z,(& $yol (6*$s) (6*$s) (244*$s) (244*$s) (52*$s)))
    $kal=[Math]::Max(13*$s,1.35); $kp=New-Object Drawing.Pen (& $renk '#A9D4F7'),$kal; $kp.LineJoin='Round'; $kp.StartCap='Round'; $kp.EndCap='Round'
    $g.DrawPath($kp,(& $yol (56*$s) (60*$s) (144*$s) (104*$s) (12*$s))); $g.DrawLine($kp,[single](34*$s),[single](190*$s),[single](222*$s),[single](190*$s))
    $t=New-Object Drawing.SolidBrush (& $renk '#F47230'); $g.FillRectangle($t,[single](106*$s),[single](90*$s),[single](44*$s),[single](44*$s))
    if($n -ge 48){ $ip=New-Object Drawing.Pen (& $renk '#F47230'),(7*$s); foreach($i in 0..2){ $q=114+$i*14; $g.DrawLine($ip,[single]($q*$s),[single](78*$s),[single]($q*$s),[single](146*$s)); $g.DrawLine($ip,[single](94*$s),[single](($q-16)*$s),[single](162*$s),[single](($q-16)*$s)) } }
    $g.Dispose(); $b }
  $boy=16,20,24,32,40,48,64,256; $ver=@(); foreach($n in $boy){ $b=Ciz $n; $m=New-Object IO.MemoryStream
    if($n -eq 256){ $b.Save($m,[Drawing.Imaging.ImageFormat]::Png) } else {
      $w=New-Object IO.BinaryWriter $m; $w.Write([int]40); $w.Write([int]$n); $w.Write([int]($n*2)); $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]0); $w.Write([int]($n*$n*4)); foreach($i in 1..4){ $w.Write([int]0) }
      for($y=$n-1;$y -ge 0;$y--){ for($x=0;$x -lt $n;$x++){ $w.Write([int]$b.GetPixel($x,$y).ToArgb()) } }; $ms=[int]([Math]::Ceiling($n/32.0)*4); $w.Write((New-Object byte[] ($ms*$n))); $w.Flush() }
    $ver+=,$m.ToArray() }
  $c=New-Object IO.MemoryStream; $w=New-Object IO.BinaryWriter $c; $w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$boy.Count); $yer=6+16*$boy.Count
  for($i=0;$i -lt $boy.Count;$i++){ $n=$boy[$i]; $w.Write([byte]($n%256)); $w.Write([byte]($n%256)); $w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$ver[$i].Length); $w.Write([int]$yer); $yer+=$ver[$i].Length }
  foreach($v in $ver){ $w.Write($v) }; $w.Flush(); [IO.File]::WriteAllBytes("$k\simge.ico",$c.ToArray()) }

$hedef=if($Test){ if(-not (Test-Path $Test)){ New-Item -ItemType Directory $Test | Out-Null }; "$Test\pcr-test.exe" } else { $u="$(Split-Path -Parent $kok)\Uygulamalar"; if(-not (Test-Path $u)){ New-Item -ItemType Directory $u | Out-Null }; "$u\PC Röntgeni.exe" }
$kod=Get-ChildItem "$k\*.cs" | ForEach-Object FullName; $ek=@(); if($Test){ $kod+=(Get-ChildItem "$kok\test\*.cs" | ForEach-Object FullName); $ek+='/define:TEST' }; if($X86){ $ek+='/platform:x86' }
& "$fw\csc.exe" /nologo /codepage:65001 /utf8output /optimize+ /warn:3 /target:winexe $ek "/out:$hedef" "/win32icon:$k\simge.ico" "/win32manifest:$k\uygulama.manifest" "/resource:$k\Stil.xaml,Stil.xaml" "/resource:$k\simge.ico,simge.ico" "/resource:$k\uretici.gz,uretici.gz" "/lib:$fw\WPF" "/r:$es" /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:UIAutomationTypes.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:Microsoft.CSharp.dll $kod
if($LASTEXITCODE -ne 0){ throw 'Derlenemedi' }
"Hazır: $hedef  ($([Math]::Round((Get-Item $hedef).Length/1KB)) KB)"
