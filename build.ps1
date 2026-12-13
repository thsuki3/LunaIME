$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& (Join-Path $PSScriptRoot 'icon.ps1')
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
New-Item -ItemType Directory -Path dist-v0310 -Force | Out-Null
dotnet build src/Luna.csproj -c Release -o dist-v0310 --nologo -p:DebugType=None
if ($LASTEXITCODE) { throw 'Build failed' }
& (Join-Path $PSScriptRoot 'build-tray.cmd')
if ($LASTEXITCODE) { throw 'Tray build failed' }
$test = New-Object System.Diagnostics.ProcessStartInfo
$test.FileName = Join-Path $PSScriptRoot 'dist-v0310/LunaTray.exe'
$test.Arguments = '--test'
$test.UseShellExecute = $false
$test.CreateNoWindow = $true
$trayTest = [System.Diagnostics.Process]::Start($test)
$trayTest.WaitForExit()
if ($trayTest.ExitCode) { throw "Tray resource test failed ($($trayTest.ExitCode))" }
Write-Output 'Tray moon icon, Luna tooltip and menu passed'
