# Tao du lieu thu trong test-out\data-set (chi dung de test, git bo qua)
param([string]$Out)
Add-Type -AssemblyName System.Drawing
if (Test-Path $Out) { Remove-Item -Recurse -Force $Out }
foreach ($d in 'src\sub', 'dst', 'many') { New-Item -ItemType Directory -Force (Join-Path $Out $d) | Out-Null }
function New-Pic($f, $w, $h, $c1, $c2) {
  $b = New-Object Drawing.Bitmap $w, $h; $g = [Drawing.Graphics]::FromImage($b); $r = New-Object Drawing.Rectangle 0, 0, $w, $h
  $g.FillRectangle((New-Object Drawing.Drawing2D.LinearGradientBrush $r, ([Drawing.Color]::FromName($c1)), ([Drawing.Color]::FromName($c2)), 45), $r); $g.FillEllipse([Drawing.Brushes]::White, $w * .6, $h * .15, $h * .2, $h * .2); $g.Dispose(); $b.Save($f); $b.Dispose()
}
New-Pic "$Out\src\a.png" 640 400 'Crimson' 'Navy'; New-Pic "$Out\src\b.png" 400 640 'Gold' 'Teal'; New-Pic "$Out\src\sub\c.jpg" 800 500 'Orange' 'Purple'; New-Pic "$Out\src\sub\d.png" 300 300 'Lime' 'Navy'
[IO.File]::WriteAllText("$Out\src\note.txt", 'xin chao ' + [char]0x111 + ' xin ch' + [char]0xE0 + 'o')
[IO.File]::WriteAllText("$Out\src\hero.json", '{"skeleton":{"spine":"3.7.94"}}')
# PDF 2 trang
$enc = [Text.Encoding]::ASCII; $objs = @('<</Type/Catalog/Pages 2 0 R>>', '<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2>>', '<</Type/Page/Parent 2 0 R/MediaBox[0 0 300 400]/Contents 5 0 R/Resources<</Font<</F1 7 0 R>>>>>>', '<</Type/Page/Parent 2 0 R/MediaBox[0 0 300 400]/Contents 6 0 R/Resources<</Font<</F1 7 0 R>>>>>>')
foreach ($t in 'Page one', 'Page two') { $c = "BT /F1 32 Tf 60 300 Td ($t) Tj ET"; $objs += "<</Length $($c.Length)>>stream`n$c`nendstream" }; $objs += '<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>'
$s = "%PDF-1.4`n"; $off = @(); for ($i = 0; $i -lt $objs.Count; $i++) { $off += $s.Length; $s += "$($i+1) 0 obj$($objs[$i])endobj`n" }; $x = $s.Length; $s += "xref`n0 $($objs.Count+1)`n0000000000 65535 f `n"; foreach ($o in $off) { $s += ('{0:0000000000} 00000 n ' -f $o) + "`n" }; $s += "trailer<</Size $($objs.Count+1)/Root 1 0 R>>`nstartxref`n$x`n%%EOF"
[IO.File]::WriteAllBytes("$Out\src\doc.pdf", $enc.GetBytes($s))
# PSD 64x64 RGB khong nen
$m = New-Object IO.MemoryStream; $h = [byte[]](0x38, 0x42, 0x50, 0x53, 0, 1, 0, 0, 0, 0, 0, 0, 0, 3, 0, 0, 0, 64, 0, 0, 0, 64, 0, 8, 0, 3) + (New-Object byte[] 14); $m.Write($h, 0, $h.Length)
foreach ($v in 229, 120, 40) { $p = New-Object byte[] 4096; for ($i = 0; $i -lt 4096; $i++) { $p[$i] = [byte]([Math]::Floor($v + $i / 64) % 256) }; $m.Write($p, 0, 4096) }; [IO.File]::WriteAllBytes("$Out\src\pic.psd", $m.ToArray())
$buf = New-Object byte[] 6000; (New-Object Random 1).NextBytes($buf); for ($i = 1; $i -le 5000; $i++) { [IO.File]::WriteAllBytes("$Out\many\file_$i.dat", $buf) }
$fs = [IO.File]::Create("$Out\big.bin"); $mb = New-Object byte[] 16777216; (New-Object Random 2).NextBytes($mb); for ($i = 0; $i -lt 64; $i++) { $fs.Write($mb, 0, $mb.Length) }; $fs.Close()
