$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$destination = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'NilafDesktop'
$running = Get-Process Nilaf -ErrorAction SilentlyContinue
if($running) { Write-Host 'Close all Nilaf windows (including the tray icon) and run Install again.' -ForegroundColor Yellow; exit 1 }
$python = Join-Path $env:USERPROFILE 'AppData\Local\Programs\Python\Python312\python.exe'
if(!(Test-Path -LiteralPath $python)){$python=(Get-Command python.exe -ErrorAction Stop).Source}
& $python -c 'import requests,pyautogui,pywinauto,psutil,win32gui,PIL'
if($LASTEXITCODE -ne 0){throw 'Python automation dependencies are not available.'}
if (!(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'Nilaf.exe'))) { & (Join-Path $PSScriptRoot 'Build.ps1') }
Write-Host 'Python automation dependencies OK' -ForegroundColor Green
New-Item -ItemType Directory -Path $destination -Force | Out-Null
$backup = Join-Path $destination ('Backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
if(Test-Path -LiteralPath (Join-Path $destination 'Nilaf.exe')){
 New-Item -ItemType Directory -Path $backup | Out-Null
 foreach($name in @('Nilaf.exe','agent.py','Nilaf.cs','Build.ps1','README.md','Sample.pdf')){
  $old=Join-Path $destination $name
  if(Test-Path -LiteralPath $old){Copy-Item -LiteralPath $old -Destination $backup}
 }
}
foreach($name in @('Nilaf.exe','agent.py','Nilaf.cs','Build.ps1','README.md','Sample.pdf','test_agent.py','test_planner.py','test_desktop.py','test_routes.py')){
 Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $destination $name) -Force
}
$shell = New-Object -ComObject WScript.Shell
$exe = Join-Path $destination 'Nilaf.exe'
$startup = [Environment]::GetFolderPath('Startup')
# Back up the legacy auto-start shortcut only when it is verified as the v0.3 Nilaf shortcut.
$legacy = Join-Path $startup 'Nilaf v0.3.lnk'
if(Test-Path -LiteralPath $legacy){
 $oldLink=$shell.CreateShortcut($legacy)
 if([IO.Path]::GetFileName($oldLink.TargetPath) -eq 'Nilaf.exe' -and $oldLink.TargetPath -match 'Nilaf-v0\.3'){
   New-Item -ItemType Directory -Path $backup -Force | Out-Null
   Move-Item -LiteralPath $legacy -Destination (Join-Path $backup 'Nilaf v0.3.lnk')
 }
}
foreach($folder in @([Environment]::GetFolderPath('Desktop'),$startup)){
 $link=$shell.CreateShortcut((Join-Path $folder 'Nilaf Desktop.lnk'))
 $link.TargetPath=$exe
 $link.WorkingDirectory=$destination
 if($folder -eq $startup){$link.Arguments='--background'}
 $link.Save()
}
Write-Host 'Nilaf v0.7.2 installed. Automatic Windows startup enabled.' -ForegroundColor Green
Start-Process -FilePath $exe

