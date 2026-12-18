# Offline only. Frames share the baseline of CampaignActor and its palette.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Add-Type -AssemblyName System.Drawing
$source=[Drawing.Bitmap]::new((Join-Path $root 'Assets\Visuals\Source\velis-villagers.png'))
$sheet=[Drawing.Bitmap]::new(96,100)
$ink=@(0x322434,0x502e36,0x673732,0x884433,0xce542f,0xeb893b,0xffd294,0xed9866,0xc37852,
    0xffe6b6,0xfff1d2,0xf6af45,0xf6c759,0x26374a,0x255962,0x247675,0x458e8d,
    0x28422e,0x426336,0x608446,0x5d3556,0x864874,0x725965,0xab9ca2,0xd4cab0,0xefdccd,0xffbd8b,0x522737,
    0x354763,0x465b86,0x394575,0x962d34,0xe83229) | ForEach-Object { [Drawing.Color]::FromArgb($_ -bor 0xff000000) }
try {
    if($source.Width -ne 1086 -or $source.Height -ne 1448){throw 'Unexpected sheet dimensions'}
    $centre=205,541,877
    $top=34,390,733,1105
    $bottom=352,698,1055,1404
    $width=240,254,233,206
    $logical=18,20,18,18
    foreach($i in 0..3){foreach($j in 0..2){
        $w=$logical[$i]
        foreach($y in 0..21){for($x=0;$x -lt $w;$x++){
            # Register the head to frame zero. Avoid undersampling the eyes
            # when the source's 16px details sit on the sample boundary.
            $sample=$j
            if($y -le 12){$sample=0}
            $xd=$x+.5-$w/2
            $dx=$xd*$width[$i]/$w
            if($y -ge 9 -and $y -le 13 -and [Math]::Abs($xd) -in 1.5,2.5){
                $dx=[Math]::Sign($xd)*(25.5+([Math]::Abs($xd)-2)*8)
            }
            $u=$centre[$sample]+[Math]::Round($dx)
            $v=$top[$i]+[Math]::Floor(($y+.5)*($bottom[$i]-$top[$i])/22)
            $c=$source.GetPixel($u,$v)
            if($c.A -lt 128){continue}
            $score=[int]::MaxValue
            foreach($p in $ink){
                $r=$p.R-$c.R; $g=$p.G-$c.G; $b=$p.B-$c.B
                $d=$r*$r+2*$g*$g+$b*$b
                if($d -lt $score){$score=$d;$closest=$p}
            }
            $sheet.SetPixel($j*32+15-$w/2+$x,$i*25+2+$y,$closest)
        }}
    }}
    $sheet.Save((Join-Path $root 'Assets\Visuals\Interface\velis-townsfolk.png'),[Drawing.Imaging.ImageFormat]::Png)
} finally {
    $source.Dispose()
    $sheet.Dispose()
}
