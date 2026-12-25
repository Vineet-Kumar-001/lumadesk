param([string]$Directory,[string]$Rid)
$ErrorActionPreference='Stop'
$expected=if($Rid -eq "win-arm64"){0xAA64}else{0x8664}
$manifest=foreach($f in Get-ChildItem -LiteralPath $Directory -Recurse -File | Where-Object Extension -In '.exe','.dll'){
 $stream=[IO.File]::OpenRead($f.FullName)
 try{
  $reader=[IO.BinaryReader]::new($stream)
  $stream.Position=60
  $offset=$reader.ReadInt32()
  $stream.Position=$offset+4
  $machine=$reader.ReadUInt16()
  $stream.Position=$offset+24+208
  $clr=$reader.ReadUInt32()
  if($machine -eq 0x14c -and $clr -ne 0){
   [void][Reflection.AssemblyName]::GetAssemblyName($f.FullName)
   continue
  }
  if($machine -ne $expected){throw ("Unexpected architecture in {0} 0x{1:X}" -f $f.FullName,$machine)}
  "$($f.Name) 0x$('{0:X}' -f $machine)"
 }finally{$stream.Dispose()}
}
$manifest | Set-Content "$Directory-architecture.txt"
"$Rid verified $($manifest.Count) platform-specific files"
