param([ValidateSet('suite','soak','video','user','baseline','dashboard','software','ultra')][string]$Mode='suite',[string]$Build='artifacts\win-arm64')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
$env:DOTNET_ROOT=(Resolve-Path .tools\dotnet).Path
$env:Path="$env:DOTNET_ROOT;$env:Path"
$buildDir=(Resolve-Path $Build).Path
$root=Join-Path (Get-Location) ("artifacts\profile-"+$Mode+'-'+[guid]::NewGuid().ToString('N').Substring(0,8))
$env:LUMADESK_TEST_ROOT=$root
$env:LUMADESK_PERF='1'
$root
if($Mode -eq 'baseline'){
 $copy="$root-app"
 Copy-Item -LiteralPath $buildDir -Destination $copy -Recurse
 $buildDir=$copy
 $player=Join-Path $buildDir 'View\Player'
 foreach($file in @('effects.js','player.js')){Copy-Item -LiteralPath "tests\legacy\$file" -Destination $player -Force}
 # Only instrument count() after each old canvas draw. Keep the original draw path intact.
 @'
const baselineMeter=new FrameMeter(),previousCount=count,previousMetrics=metrics
count=()=>{baselineMeter.mark(performance.now());previousCount()}
metrics=()=>({...previousMetrics(),...baselineMeter.snapshot(performance.now()),backend:'Original canvas',sourceWidth:media.videoWidth,sourceHeight:media.videoHeight,dropped:media.getVideoPlaybackQuality().droppedVideoFrames,totalVideoFrames:media.getVideoPlaybackQuality().totalVideoFrames})
'@ | Add-Content -LiteralPath "$player\player.js"
}
if($Mode -eq 'suite'){
 # An unshown fullscreen-sized HWND exercises native geometry without taking focus.
 Add-Type -AssemblyName System.Windows.Forms
 $form=[Windows.Forms.Form]::new()
 $form.FormBorderStyle='None'
 $form.StartPosition='Manual'
 $form.Bounds=[Windows.Forms.Screen]::PrimaryScreen.Bounds
 $env:LUMADESK_FULLSCREEN_PROBE=$form.Handle.ToInt64().ToString()
}
$oldBrowserArgs=$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS
try {
 if($Mode -eq 'software'){$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS='--disable-accelerated-video-decode'}
 $p=Start-Process -FilePath "$buildDir\LumaDesk.exe" -ArgumentList '--tray','--profile',$Mode -WindowStyle Hidden -PassThru -Wait
 Get-Content "$root\result.txt"
 if((Get-Content "$root\result.txt" -Raw).Trim() -ne 'complete'){throw 'Profile failed'}
}finally{
 $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=$oldBrowserArgs
 if($form){$form.Dispose()}
}
