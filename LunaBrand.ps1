# Windows display metadata only. Never change activation, COM paths, default language or keyboard order.
[CmdletBinding()]
param([ValidateSet('Check','Apply','Restore')][string]$Action='Check')
$ErrorActionPreference='Stop'
if (-not [Environment]::Is64BitProcess) {throw 'Use 64-bit PowerShell.'}
$homeDir=Join-Path ([Environment]::GetFolderPath('ProgramFiles')) 'LunaIME'
$logo=Join-Path $homeDir 'Luna-01.ico'
$backup=Join-Path $homeDir 'original-profile.json'
$hash='E6393431AE12BB210D53F4592EF11F412181BF789C333205C5D65CA2F89AF055'
$base='SOFTWARE\Microsoft\CTF\TIP\{A3F4CDED-B1E9-41EE-9CA6-7B4D0DE6CB0A}\LanguageProfile'
$profile='{3D02CAB6-2B8E-4781-BA20-1C9267529467}'
$items=@()
try {
  foreach($view in 'Registry64','Registry32'){
    $machine=[Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine',$view)
    foreach($lang in '0x00000804','0x00000404','0x00000c04','0x00001004','0x00001404'){
      $key=$machine.OpenSubKey("$base\$lang\$profile",($Action -ne 'Check'))
      if (!$key) {continue}
      $items+= [pscustomobject]@{Key=$key;Id="$view-$lang"; Description=$key.GetValue('Description');IconFile=$key.GetValue('IconFile');IconIndex=$key.GetValue('IconIndex');Enabled=$key.GetValue('Enable')}
    }
    $machine.Dispose()
  }
  if (!($items.Id -contains 'Registry64-0x00000804')) {throw 'Weasel Simplified Chinese is not installed.'}
  if ($Action -eq 'Check') { $items | Select-Object Id,Description,IconFile,IconIndex,Enabled;return }
  if ([IO.Directory]::Exists($homeDir) -and ([IO.File]::GetAttributes($homeDir) -band [IO.FileAttributes]::ReparsePoint)) {throw 'Unexpected folder type.'}
  foreach($item in $items){
    if($item.IconIndex -ne 0 -or ($item.IconFile -ne $logo -and $item.IconFile -ne "$env:SystemRoot\system32\weasel.dll") -or
       $item.Description -notin @('Luna','Weasel',([string][char]0x5c0f+[char]0x72fc+[char]0x6beb))) {throw "Custom profile detected: $($item.Id)"}
  }
  if ($Action -eq 'Apply'){
    $source=Join-Path $PSScriptRoot 'Weasel\luna.ico'
    if (!(Test-Path -LiteralPath $source)) { $source=Join-Path $PSScriptRoot 'src\moon.ico' }
    if ((Get-FileHash -LiteralPath $source).Hash -ne $hash) { throw 'Unexpected Luna icon.' }
    [void][IO.Directory]::CreateDirectory($homeDir)
    if (!(Test-Path -LiteralPath $backup)){
      if($items.Description -contains 'Luna') {throw 'Original backup missing.'}
      $items | Select-Object Id,Description,IconFile,IconIndex,Enabled | ConvertTo-Json | Out-File -FilePath $backup -Encoding utf8 -NoClobber
    }
    if (!(Test-Path -LiteralPath $logo)) { [IO.File]::Copy($source,$logo,$false) }
    if ((Get-FileHash -LiteralPath $logo).Hash -ne $hash) {throw 'Unexpected installed icon.'}
  }
  $original=Get-Content -LiteralPath $backup -Raw | ConvertFrom-Json
  $written=@()
  try {
    foreach($item in $items){
      $prior=@($original | Where-Object Id -eq $item.Id)
      if($prior.Count -ne 1 -or $prior[0].IconFile -ne "$env:SystemRoot\system32\weasel.dll") {throw 'Unexpected backup data.'}
      $name=if($Action -eq 'Apply'){'Luna'}else{$prior[0].Description}
      $icon=if($Action -eq 'Apply'){$logo}else{$prior[0].IconFile}
      $written+=$item
      $item.Key.SetValue('Description',$name,'String')
      $item.Key.SetValue('IconFile',$icon,'String')
      $item.Key.Flush()
      if($item.Key.GetValue('Description') -ne $name -or $item.Key.GetValue('IconFile') -ne $icon){throw 'Profile check failed.'}
    }
  } catch {
    foreach($item in $written){
      $item.Key.SetValue('Description',$item.Description,'String')
      $item.Key.SetValue('IconFile',$item.IconFile,'String')
    }
    throw
  }
  Write-Output "Luna $Action completed. Backup: $backup"
} finally {
  foreach($item in $items){$item.Key.Dispose()}
}
