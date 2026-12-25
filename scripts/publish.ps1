param([string[]]$Targets=@('win-arm64','win-x64'))
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
if(Test-Path .tools\dotnet\dotnet.exe){
 $env:DOTNET_ROOT=(Resolve-Path .tools\dotnet).Path
 $env:Path="$env:DOTNET_ROOT;$env:Path"
}
$env:DOTNET_CLI_TELEMETRY_OPTOUT=1
if($env:LUMADESK_RELEASE_CHECK -eq '1' -and (Get-Process -Name LumaDesk -ErrorAction SilentlyContinue)){
 throw 'Close LumaDesk from its tray menu before running the release checks.'
}
foreach($rid in $Targets){
 if($rid -notin 'win-arm64','win-x64'){throw 'Unknown architecture'}
 $out=Join-Path (Get-Location) "artifacts\$rid"
 $zip="$out.zip"
 foreach($project in 'Host','App'){
  dotnet publish "src\$project" -c Release -r $rid --self-contained true -p:DebugType=None -o "$out" -v:q
  if($LASTEXITCODE){throw "Could not publish $project"}
 }
 & "$PSScriptRoot\verify.ps1" $out $rid
 if(Test-Path -LiteralPath $zip){Remove-Item -LiteralPath $zip}
 [IO.Compression.ZipFile]::CreateFromDirectory($out,$zip,[IO.Compression.CompressionLevel]::Fastest,$false)
 dotnet publish src\Setup -c Release -r $rid --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None "-p:Payload=$zip" -o "artifacts\setup-$rid" -v:q
 if($LASTEXITCODE){throw "Could not publish installer"}
 $installer="artifacts\LumaDesk-Setup-$rid.exe"
 Copy-Item -LiteralPath "artifacts\setup-$rid\LumaDesk-Setup.exe" -Destination $installer -Force
 $p=Start-Process $installer -ArgumentList '--verify' -WindowStyle Hidden -PassThru -Wait
 if($p.ExitCode){throw "Installer extraction failed $rid"}
 Get-Item $installer | Select-Object Name,Length
 if($env:LUMADESK_RELEASE_CHECK -eq "1"){
  $env:LUMADESK_TEST_ROOT=Join-Path (Get-Location) ("artifacts\check-"+$rid+"-"+[guid]::NewGuid().ToString('N').Substring(0,8))
  $p=Start-Process "$out\LumaDesk.exe" -ArgumentList '--check' -WindowStyle Hidden -PassThru
  if(!$p.WaitForExit(50000)){throw 'Application check timed out'}
  $report=Get-Content "$env:LUMADESK_TEST_ROOT\check.txt"
  $report
  if($report -notlike "PASS*"){throw "Launch failed $rid"}
 }
}
