# Chạy bản DEV ngoài màn hình và thử tính năng tìm trong thư mục đang mở.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path; $out = "$root\test-out"; $d = "$out\find"
if (Test-Path $d) { Remove-Item -Recurse -Force $d }
foreach ($x in 'box\nhanh\chau', 'box2', 'khac') { New-Item -ItemType Directory -Force "$d\$x" | Out-Null }
foreach ($x in 'box\zzqa mot.txt', 'box\nhanh\zzqa hai.txt', 'box\nhanh\chau\ZZQA ba.txt', 'box2\zzqa bon.txt', 'khac\zzqa nam.txt', 'box\nhanh\xx.txt') { Set-Content "$d\$x" 'x' }
# file ẩn, file trong thư mục ẩn, file hệ thống
New-Item -ItemType Directory -Force "$d\an\giau" | Out-Null; foreach ($x in 'zzqh thuong.txt', 'zzqh an.txt', 'zzqh he thong.txt', 'giau\zzqh trong.txt') { Set-Content "$d\an\$x" 'x' }
attrib +h "$d\an\zzqh an.txt"; attrib +h +s "$d\an\zzqh he thong.txt"; attrib +h "$d\an\giau"
$dotnet = "$root\.tools\dotnet\dotnet.exe"
if (Test-Path $dotnet) { $env:DOTNET_ROOT = Split-Path $dotnet } else { $dotnet = 'dotnet' }
& $dotnet build "$root\src\MStack" -c Debug --nologo -v q -o "$out\bin"
if ($LASTEXITCODE -ne 0) { throw 'Build lỗi' }
$js = [IO.File]::ReadAllText("$PSScriptRoot\search-test.js").Replace('@@DIR@@', $d.Replace('\', '\\'))
[IO.File]::WriteAllText("$out\search.js", $js); Remove-Item "$out\search.log" -ErrorAction SilentlyContinue
$env:MSTACK_TEST_ROOT = "$d\"
$p = Start-Process "$out\bin\MStack.exe" '--test', "`"$out\search.js`"" -PassThru
if (-not $p.WaitForExit(90000)) { $p.Kill(); Write-Host '::error::Search test quá lâu'; exit 1 }
$log = Get-Content "$out\search.log" -Encoding UTF8; $log
$bad = @($log | Where-Object { $_ -notmatch '^(PASS|INFO)' })
foreach ($b in $bad) { Write-Host "::error::$b" }
Write-Host "::notice::$(@($log -match '^PASS').Count) PASS; $(($log -match '^INFO') -join '; ')"
if ($bad.Count -or -not $log) { exit 1 }
