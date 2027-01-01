# Cài thử bản vừa đóng gói trên máy của GitHub: M Stack phải nhận việc mở thư mục, và trả lại nguyên trạng khi gỡ.
param([string]$Setup)
$ErrorActionPreference = 'Stop'
$dir = "$env:LOCALAPPDATA\MStack"; $exe = "$dir\current\MStack.exe"
$cls = 'HKCU:\Software\Classes'; $drive = "$cls\Drive\shell\open\command"; $folder = "$cls\Directory\shell\open\command"; $explore = "$cls\Folder\shell\explore\command"
function Check($ok, $what) { if ($ok) { Write-Host "PASS $what" } else { throw "FAIL $what" } }
function Command($key) { if (Test-Path -LiteralPath $key) { (Get-Item -LiteralPath $key).GetValue('') } else { '' } }

# giả lập 1 app khác (vd M-Explorer) đang giữ việc mở ổ đĩa
$other = "`"$env:WINDIR\notepad.exe`" `"%1`""
New-Item -Path $drive -Force | Out-Null; Set-ItemProperty -LiteralPath $drive -Name '(default)' -Value $other

$p = Start-Process $Setup '--silent' -PassThru; if (-not $p.WaitForExit(180000)) { throw 'Setup quá lâu' }
Check (Test-Path $exe) 'đã cài'
if (-not (Get-Process MStack -ErrorAction SilentlyContinue)) { Start-Process $exe }
Start-Sleep 15
$run = Get-Process MStack -ErrorAction SilentlyContinue
Check ($run) 'app đang chạy'
Write-Host "Cửa sổ: $($run.MainWindowTitle)"
Check ((Command $folder) -like "*$exe*") 'mở thư mục vào M Stack'
Check ((Command $explore) -like "*$exe*") 'mở thư mục bằng lệnh explore cũng vào M Stack'
Check ((Command $drive) -like "*$exe*") 'mở ổ đĩa vào M Stack, kể cả khi app khác đang giữ'
Check ((Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').MStack -like "*$exe*") 'chạy cùng Windows'
if (Test-Path "$env:LOCALAPPDATA\MStackData\log.txt") { Get-Content "$env:LOCALAPPDATA\MStackData\log.txt" -Encoding UTF8 }
Check (-not (Select-String -Path "$env:LOCALAPPDATA\MStackData\log.txt" -Pattern 'Fatal:|UI:|JS:' -Quiet -ErrorAction SilentlyContinue)) 'không có lỗi trong log'

$p = Start-Process "$dir\Update.exe" '--uninstall', '--silent' -PassThru; if (-not $p.WaitForExit(120000)) { throw 'Gỡ cài đặt quá lâu' }
Start-Sleep 5
Check (-not (Test-Path $exe)) 'đã gỡ'
Check (-not (Command $folder)) 'gỡ xong, thư mục lại mở bằng Explorer'
Check (-not (Test-Path "$cls\Folder\shell\explore")) 'gỡ xong, trả lại lệnh explore'
Check ((Command $drive) -eq $other) 'gỡ xong, app cũ được trả lại việc'
Check (-not (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').MStack) 'gỡ xong, không còn chạy cùng Windows'
