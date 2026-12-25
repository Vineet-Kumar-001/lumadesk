# Stage the signed-in user's ARM64 release alongside an active installation.
# No shutdown, autorun change or write to the wallpaper library.
param([string[]]$ExistingLinks=@())
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
if([Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString() -ne 'Arm64'){throw 'Requires an ARM64 system'}
$base=Join-Path $env:LOCALAPPDATA 'Programs\LumaDesk'
$source=(Resolve-Path 'artifacts\win-arm64').Path
$zip=(Resolve-Path 'artifacts\win-arm64.zip').Path
$version=[Reflection.AssemblyName]::GetAssemblyName("$source\LumaDesk.dll").Version.ToString(3)
$dest=Join-Path $base "versions\$version-arm64"
$exe=Join-Path $dest 'LumaDesk.exe'
if(!(Test-Path -LiteralPath "$base\LumaDesk.exe")){throw 'Use the full installer for a first installation.'}
$shortcuts=@((Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'LumaDesk.lnk'),
             (Join-Path ([Environment]::GetFolderPath('Programs')) 'LumaDesk.lnk'))+$ExistingLinks
$shell=New-Object -ComObject WScript.Shell
foreach($link in $shortcuts){
 if([IO.Path]::GetFileName($link) -ne 'LumaDesk.lnk'){throw 'Expected a LumaDesk shortcut'}
 if(Test-Path -LiteralPath $link){
  $old=$shell.CreateShortcut($link).TargetPath
  if($old -ne "$base\LumaDesk.exe" -and $old -ne $exe -and $old -notlike "$base\versions\*\LumaDesk.exe"){throw "Unrelated shortcut at $link"}
 }
}
if(!(Test-Path -LiteralPath $dest)){
 Add-Type -AssemblyName System.IO.Compression.FileSystem
 [IO.Compression.ZipFile]::ExtractToDirectory($zip,$dest)
}
$files=Get-ChildItem -LiteralPath $source -File -Recurse
foreach($file in $files){
 $relative=$file.FullName.Substring($source.Length+1)
 $target=Join-Path $dest $relative
 if((Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash){
  throw "Installed payload differs at $relative"
 }
}
foreach($link in $shortcuts){
 $s=$shell.CreateShortcut($link)
 $s.TargetPath=$exe
 $s.WorkingDirectory=$dest
 $s.IconLocation="$exe,0"
 $s.Description="LumaDesk $version (ARM64)"
 $s.Save()
 if($shell.CreateShortcut($link).TargetPath -ne $exe){throw "Failed to verify $link"}
 "Verified $link"
}
"Verified $($files.Count) files in $dest"
