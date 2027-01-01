# Chạy bản DEV ngoài màn hình và thử tính năng tìm trong thư mục đang mở.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path; $out = "$root\test-out"; $d = "$out\find"
if (Test-Path $d) { Remove-Item -Recurse -Force $d }
foreach ($x in 'box\con\chau', 'box2', 'khac') { New-Item -ItemType Directory -Force "$d\$x" | Out-Null }
foreach ($x in 'box\zzqa mot.txt', 'box\con\zzqa hai.txt', 'box\con\chau\ZZQA ba.txt', 'box2\zzqa bon.txt', 'khac\zzqa nam.txt', 'box\con\xx.txt') { Set-Content "$d\$x" 'x' }
& dotnet build "$root\src\MStack" -c Debug --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Build lỗi' }
$js = [IO.File]::ReadAllText("$PSScriptRoot\search-test.js").Replace('@@DIR@@', $d.Replace('\', '\\'))
[IO.File]::WriteAllText("$out\search.js", $js); Remove-Item "$out\search.log" -ErrorAction SilentlyContinue
$p = Start-Process "$root\src\MStack\bin\Debug\net8.0-windows10.0.19041.0\win-x64\MStack.exe" '--test', "`"$out\search.js`"" -PassThru
if (-not $p.WaitForExit(240000)) { $p.Kill(); Write-Host '::error::Search test quá lâu'; exit 1 }
$log = Get-Content "$out\search.log" -Encoding UTF8; $log
$bad = @($log | Where-Object { $_ -notmatch '^(PASS|INFO)' })
foreach ($b in $bad) { Write-Host "::error::$b" }
Write-Host "::notice::$(@($log -match '^PASS').Count) PASS; $(($log -match '^INFO') -join '; ')"
if ($bad.Count -or -not $log) { exit 1 }
