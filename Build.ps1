$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$fx="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$refs="Foundation","Storage","Data","Media","Graphics","Globalization" | ForEach-Object {"/r:C:\Windows\System32\WinMetadata\Windows.$_.winmd"}
& "$fx\csc.exe" /nologo /r:System.Web.Extensions.dll /r:C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Speech\v4.0_4.0.0.0__31bf3856ad364e35\System.Speech.dll /optimize+ /target:winexe /out:Nilaf.exe /r:System.Runtime.WindowsRuntime.dll /r:System.Runtime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:System.Threading.Tasks.dll $refs Nilaf.cs

if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Write-Host 'Build successful: Nilaf.exe'
