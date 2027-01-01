# Mở bản DEV: tải code mới nhất từ GitHub về, build rồi chạy. Lần đầu trên máy mới sẽ tự tải .NET SDK vào .tools (khoảng 285 MB).
$root = $PSScriptRoot; Set-Location $root
Write-Host 'Đang lấy code mới nhất từ GitHub…'
git pull --ff-only
if ($LASTEXITCODE -ne 0) { Write-Host 'Chưa lấy được code mới (mất mạng, hoặc máy này còn phần sửa chưa đẩy). Chạy bằng code đang có.' -ForegroundColor Yellow }

$dotnet = Join-Path $root '.tools\dotnet\dotnet.exe'
if (-not (Test-Path $dotnet)) {
  Write-Host 'Lần đầu trên máy này: đang tải .NET SDK…'
  New-Item -ItemType Directory -Force (Join-Path $root '.tools') | Out-Null
  [Net.ServicePointManager]::SecurityProtocol = 'Tls12'; $ProgressPreference = 'SilentlyContinue'
  $get = Join-Path $root '.tools\dotnet-install.ps1'
  Invoke-WebRequest -UseBasicParsing 'https://dot.net/v1/dotnet-install.ps1' -OutFile $get
  & $get -Channel 8.0 -InstallDir (Join-Path $root '.tools\dotnet') -NoPath
  if (-not (Test-Path $dotnet)) { Write-Host 'Không tải được .NET SDK.' -ForegroundColor Red; exit 1 }
}

$env:DOTNET_ROOT = Join-Path $root '.tools\dotnet'
$exe = Join-Path $root 'src\MStack\bin\Debug\net8.0-windows10.0.19041.0\win-x64\MStack.exe'
if (Test-Path $exe) { Start-Process $exe '--quit' -Wait }
Write-Host 'Đang build…'
& $dotnet build (Join-Path $root 'src\MStack') -c Debug --nologo -v q
if ($LASTEXITCODE -ne 0) { Write-Host 'Build lỗi, chụp màn hình này gửi Claude nhé.' -ForegroundColor Red; exit 1 }
Start-Process $exe
