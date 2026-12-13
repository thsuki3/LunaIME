$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if((Get-FileHash tools\WeaselSetupOfficial.exe).Hash -ne 'CF509534A8F5F8AF9C98ED7CBB8F135439F145A8CBE7E50EDE42BB5B5AB45C29'){throw 'Weasel hash mismatch'}
if((Get-FileHash tools\nsis.zip).Hash -ne 'C7D27F780DDB6CFFB4730138CD1591E841F4B7EDB155856901CDF5F214394FA1'){throw 'NSIS archive changed'}
& .\build.cmd
if($LASTEXITCODE){throw 'Compiler failure'}
& .\wizard.ps1
& python -X utf8 engine_test.py
if($LASTEXITCODE){throw 'Real engine tests failed'}
$files=Get-ChildItem profile,licenses -File -Recurse
$expected=Get-Content payload.sha256
$actual=@($files | ForEach-Object { (Get-FileHash $_.FullName).Hash+'  '+$_.FullName.Substring($PSScriptRoot.Length+1) })
if(Compare-Object $expected $actual){throw 'Review package file hashes before building'}
Get-ChildItem profile,licenses -File | ForEach-Object {'Delete "$INSTDIR\'+$_.FullName.Substring($PSScriptRoot.Length+1)+'"'} |Set-Content payload-delete.nsh -Encoding ASCII
& tools\nsis-3.11\makensis.exe /INPUTCHARSET UTF8 /WX /V2 engine-setup.nsi
if ($LASTEXITCODE){throw "Engine helper build failed"}
& tools\nsis-3.11\makensis.exe /INPUTCHARSET UTF8 /WX /V3 setup.nsi
if ($LASTEXITCODE){throw 'Installer build failed'}
$psi=New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName=(Resolve-Path out\LunaSetup.exe).Path
$psi.Arguments='/VERIFYONLY'
$psi.UseShellExecute=$false
$proc=[Diagnostics.Process]::Start($psi)
if(!$proc.WaitForExit(120000) -or $proc.ExitCode -ne 0){throw "Installer self-test failed $($proc.ExitCode)"}
$hash=(Get-FileHash out\LunaSetup.exe).Hash
"$hash  LunaSetup.exe" | Set-Content out\LunaSetup.sha256 -Encoding ASCII
"Installer extraction and both self-tests passed. SHA256 $hash"
New-Item -ItemType Directory -Force release|Out-Null
Copy-Item out\LunaSetup.exe,out\LunaSetup.sha256 release
$dir=[Security.SecurityElement]::Escape((Resolve-Path release).Path)
[xml]$wsb=(Get-Content sandbox-template.xml -Raw).Replace('@@PACKAGE@@',$dir)
$wsb.Save((Join-Path $PSScriptRoot 'Luna-Offline.wsb'))
Get-ChildItem release |Select-Object Name,Length



