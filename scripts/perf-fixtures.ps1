$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
$codec=(Get-ChildItem .tools\testcodec -Filter 'ffmpeg*.exe' -Recurse|Select-Object -First 1).FullName
if(!$codec){throw 'A test-only FFmpeg binary is required'}
$dir=New-Item -ItemType Directory -Path 'artifacts\perf-input' -Force
function Write-Fixture([string]$Name,[string]$Source,[string[]]$Options){
 $path=Join-Path $dir.FullName $Name
 if(Test-Path -LiteralPath $path){return}
 & $codec -nostdin -v error -filter_threads 2 -f lavfi -i $Source -an -threads 3 @Options $path
 if($LASTEXITCODE){throw "FFmpeg failed on $Name"}
}
Write-Fixture 'Fallback.mp4' 'testsrc2=size=640x360:rate=30:duration=6' @('-c:v','libx264','-preset','veryfast','-pix_fmt','yuv420p')
Write-Fixture 'Still.png' 'testsrc2=size=3840x2160:rate=1:duration=1' @('-frames:v','1')
Write-Fixture 'Motion.mp4' 'testsrc2=size=3840x2160:rate=60:duration=12' @('-c:v','libx264','-preset','veryfast','-profile:v','high','-level:v','5.2','-crf','23','-pix_fmt','yuv420p','-g','120','-movflags','+faststart')
Write-Fixture 'Loop.webp' 'testsrc2=size=640x360:rate=30:duration=2' @('-loop','0')
Write-Fixture 'WebM.webm' 'testsrc2=size=1920x1080:rate=60:duration=6' @('-c:v','libvpx-vp9','-row-mt','1','-deadline','realtime','-cpu-used','7','-b:v','6M')
foreach($name in 'HTML','WebGL'){New-Item -ItemType Directory (Join-Path $dir $name) -Force|Out-Null}
'<!doctype html><style>body{margin:0;background:#19192d}div{background:linear-gradient(70deg,#baceff,#895ace);width:48vw;height:100vh;will-change:transform}</style><div></div><script>const d=document.querySelector("div");function step(t){d.style.transform="translateX("+(26+25*Math.sin(t*.002))+"vw)";requestAnimationFrame(step)}requestAnimationFrame(step)</script>'|Set-Content "$dir\HTML\index.html"
'<!doctype html><style>body{margin:0;background:#201841}canvas{display:block;width:100vw;height:100vh}</style><canvas></canvas><script>const c=document.querySelector("canvas");c.width=innerWidth*devicePixelRatio;c.height=innerHeight*devicePixelRatio;const gl=c.getContext("webgl2");if(!gl)throw Error("No WebGL2");function step(t){gl.clearColor(.2+.15*Math.sin(t*.003),.55,.84,1);gl.clear(gl.COLOR_BUFFER_BIT);requestAnimationFrame(step)}requestAnimationFrame(step)</script>'|Set-Content "$dir\WebGL\index.html"
Get-ChildItem $dir |Select-Object Name,Length
