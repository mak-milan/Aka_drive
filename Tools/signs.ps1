# Rebuild the track signage as Unity textures on Windows.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$art = Join-Path $PSScriptRoot '..\Assets\Art'
$fonts = [System.Drawing.Text.PrivateFontCollection]::new()
$fonts.AddFontFile((Resolve-Path "$art\..\Resources\Russo.ttf").Path)
$style = [System.Drawing.StringFormat]::new()
$style.Alignment = $style.LineAlignment = 'Center'
$ink = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(26,32,43))
$gold = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255,204,21))
$white = [System.Drawing.Brushes]::FloralWhite
function New-SignCanvas($w,$h) {
    $script:bitmap = [System.Drawing.Bitmap]::new($w,$h)
    $script:g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode='AntiAlias'
    $g.TextRenderingHint='AntiAliasGridFit'
    $g.Clear($ink.Color)
}
function Save-SignCanvas($name) {
    $bitmap.Save("$art\$name.png",[System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $bitmap.Dispose()
}
$font = [System.Drawing.Font]::new($fonts.Families[0],106,[System.Drawing.FontStyle]::Regular,[System.Drawing.GraphicsUnit]::Pixel)
for($i=0;$i -lt 9;$i++){
    New-SignCanvas 1536 152
    $g.FillRectangle($gold,0,143,1536,9)
    $checker = if($i -ge 7){$white}else{$gold}
    foreach($x in 12,1092){for($j=0;$j -lt 12;$j++){for($r=0;$r -lt 4;$r++){
        if(($j+$r)%2){$g.FillRectangle($checker,($x+36*$j),(36*$r),36,36)}
    }}}
    $label = if($i -eq 8){'СТАРТ'}elseif($i -eq 7){'ФИНИШ'}else{'КП   0'+($i+1)}
    $g.TranslateTransform(768,68)
    $g.MultiplyTransform([System.Drawing.Drawing2D.Matrix]::new(1,0,-0.2,1,0,0))
    $g.DrawString($label,$font,$gold,[single]0,[single]0,$style)
    if($i -eq 8){Save-SignCanvas gateStart}else{Save-SignCanvas "gate$i"}
}
$font.Dispose()
foreach($d in -1,1){
    New-SignCanvas 384 244
    if($d -lt 0){$g.TranslateTransform(384,0);$g.ScaleTransform(-1,1)}
    foreach($x in 0,178){
        $p = [System.Drawing.Point[]]@('120,12','198,12','103,122','198,232','120,232','22,122')
        $g.FillPolygon($gold,$p)
        $g.TranslateTransform(178,0)
    }
    Save-SignCanvas "arrow$d"
}
$font = [System.Drawing.Font]::new($fonts.Families[0],345,[System.Drawing.FontStyle]::Regular,[System.Drawing.GraphicsUnit]::Pixel)
foreach($s in 'true','false'){
    New-SignCanvas 384 1554
    $brush = $gold
    if($s -eq 'false'){$brush=$ink;$g.Clear($gold.Color)}
    $g.TranslateTransform(192,777)
    $g.RotateTransform(-90)
    $g.MultiplyTransform([System.Drawing.Drawing2D.Matrix]::new(1,0,-0.22,1,0,0))
    $g.DrawString('ОКА',$font,$brush,[single]-186,[single]0,$style)
    foreach($x in 268,380,492){$g.FillRectangle($brush,$x,-124,78,247)}
    Save-SignCanvas "rally$s"
}
$font.Dispose()
$fonts.Dispose()
