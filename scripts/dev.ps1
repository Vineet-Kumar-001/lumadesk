$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
if(Test-Path .tools\dotnet\dotnet.exe){
 $env:DOTNET_ROOT=(Resolve-Path .tools\dotnet).Path
 $env:Path="$env:DOTNET_ROOT;$env:Path"
}
$env:DOTNET_CLI_TELEMETRY_OPTOUT=1
dotnet @args
exit $LASTEXITCODE
