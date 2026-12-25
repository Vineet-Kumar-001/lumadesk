$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
$root=Join-Path (Get-Location) ("artifacts\smoke-"+[guid]::NewGuid().ToString("N").Substring(0,8))
$inputDir=New-Item -ItemType Directory "$root-input" -Force
$env:LUMADESK_TEST_ROOT=$root
$env:DOTNET_ROOT=(Resolve-Path .tools\dotnet).Path
$root
'<svg xmlns="http://www.w3.org/2000/svg" width="1280" height="720"><rect width="100%" height="100%" fill="#16ad93"/></svg>' | Set-Content "$inputDir\Marker.svg"
$codec=Get-ChildItem .tools\testcodec -Recurse -Filter 'ffmpeg*.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
if($codec){
 & $codec.FullName -loglevel error -f lavfi -i "testsrc2=size=320x180:rate=12:duration=2" "$inputDir\Sample.gif"
 & $codec.FullName -loglevel error -f lavfi -i "testsrc2=size=320x180:rate=12:duration=2" -loop 0 "$inputDir\Sample.webp"
 & $codec.FullName -loglevel error -f lavfi -i "testsrc2=size=960x540:rate=24:duration=9" -an -c:v libx264 -pix_fmt yuv420p "$inputDir\Video.mp4"
}
$model=New-Item -ItemType Directory "$inputDir\Model"
[float[]]$points=@(-1,-1,0,1,-1,0,0,1,0)
$bytes=[byte[]]::new($points.Length*4)
[Buffer]::BlockCopy($points,0,$bytes,0,$bytes.Length)
[IO.File]::WriteAllBytes("$model\mesh.bin",$bytes)
'{"asset":{"version":"2.0"},"scene":0,"scenes":[{"nodes":[0]}],"nodes":[{"mesh":0}],"meshes":[{"primitives":[{"attributes":{"POSITION":0}}]}],"buffers":[{"uri":"mesh.bin","byteLength":36}],"bufferViews":[{"buffer":0,"byteLength":36}],"accessors":[{"bufferView":0,"componentType":5126,"count":3,"type":"VEC3","min":[-1,-1,0],"max":[1,1,0]}]}'|Set-Content "$model\Triangle.gltf"
New-Item -ItemType Directory "$inputDir\Web" | Out-Null
'<body style="background:#440000"><script src="test.js"></script></body>'|Set-Content "$inputDir\Web\index.html"
'document.body.style.background="#16ad93";document.body.textContent="Web test";'|Set-Content "$inputDir\Web\test.js"
$process=Start-Process ".\src\App\bin\Debug\net10.0-windows\win-arm64\LumaDesk.exe" -ArgumentList '--smoke' -WindowStyle Hidden -PassThru
if(!$process.WaitForExit(120000)){throw 'Test timeout'}
Get-Content "$root\test.txt"
if(!(Select-String -LiteralPath "$root\test.txt" -Pattern 'Timed playlist switched') -or (Select-String -LiteralPath "$root\test.txt" -Pattern 'FAIL|Uncaught')){throw 'Integration failed'}
