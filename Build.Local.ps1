#requires -Version 7.0
param([string]$Game=(Split-Path $PSScriptRoot),[string]$Original="$Game\Crew16\Assembly-CSharp.original")
$ErrorActionPreference='Stop'
$dir=Resolve-Path "$Game\MaydayAirways_Data\Managed"
if(!$Original){$Original="$dir\Assembly-CSharp.dll"}
$backup=(Resolve-Path $Original).Path
if((Get-FileHash $backup).Hash -ne '232B24F48F206809312A8016235B925A21148C0873FCC4097AA1AF839FAFB736'){throw 'Expected clean game DLL. Supply -Original with the original Assembly-CSharp.dll'}

# PowerShell 7 includes Roslyn.

$work=New-Item -ItemType Directory -Path "$PSScriptRoot\build\$(Get-Date -Format yyyyMMdd-HHmmss)"
$cecil="$Game\Crew16\Mono.Cecil.dll"
Copy-Item $cecil $work.FullName
Add-Type -Path $cecil
function Update-CrewBuild($path,$verify){
 $r=New-Object Mono.Cecil.DefaultAssemblyResolver
 $r.AddSearchDirectory($dir.Path)
 $p=New-Object Mono.Cecil.ReaderParameters
 $p.AssemblyResolver=$r
 $a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($path,$p)
 try{
 foreach($pair in @('MaydayNetworkManager ApplyDefaults maxConnections','SteamLobbyService Create CreateLobby')){
 $type,$method,$target=$pair.Split(' ')
 $m=($a.MainModule.Types | Where-Object Name -eq $type).Methods | Where-Object Name -eq $method
 $hits=@($m.Body.Instructions | Where-Object {"$($_.Operand)" -match "::$target"})
 if($hits.Count -ne 1){throw $target}
 $i=$hits[0].Previous
 if($verify){if($i.Operand -ne 16){throw $target};continue}
 if($i.OpCode.Name -ne 'ldc.i4.4'){throw $target}
 $i.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldc_I4_S
 $i.Operand=[sbyte]16
 }
 $m=($a.MainModule.Types | Where-Object Name -eq PlaneFlight).Methods | Where-Object Name -eq ServerStep
 $i=$m.Body.Instructions | Where-Object Offset -eq 0x19c
 if($verify){if($i.Operand -ne [single]0.34){throw 'Throttle'};return}
 if($i.Operand -ne [single]0.45){throw 'Throttle'}
 $i.Operand=[single]0.34
 $a.Write("$work\patched.dll")
 }finally{$a.Dispose();$r.Dispose()}
}
Update-CrewBuild $backup $false
Update-CrewBuild "$work\patched.dll" $true

function Invoke-CheckedBuild($exe,[string[]]$arguments){
 & $exe @arguments
 if($LASTEXITCODE -ne 0){throw "Failed $exe ($LASTEXITCODE)"}
}
function Build-CSharp($name,$sources,$libraries,[switch]$Library){
 $kind=if($Library){'DynamicallyLinkedLibrary'}else{'ConsoleApplication'}
 $options=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]$kind)
 $trees=foreach($file in $sources){
  [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText("$PSScriptRoot\$file"),$null,$file)
 }
 $refs=foreach($file in $libraries){[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($file)}
 $comp=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create(
  [IO.Path]::GetFileNameWithoutExtension($name),[Microsoft.CodeAnalysis.SyntaxTree[]]$trees,
  [Microsoft.CodeAnalysis.MetadataReference[]]$refs,$options)
 $stream=[IO.File]::Create("$work\$name")
 try{$result=$comp.Emit($stream)}finally{$stream.Dispose()}
 foreach($item in $result.Diagnostics){if($item.Severity -in 'Warning','Error'){Write-Host $item}}
 if(!$result.Success){throw "Compilation failed for $name"}
}
Push-Location $PSScriptRoot
try{
 $fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
 $refs=(Get-ChildItem "$dir\UnityEngine*.dll","$dir\Unity.TextMeshPro.dll","$dir\Unity.InputSystem.dll","$dir\Mirror.dll","$fx\mscorlib.dll","$fx\System.dll","$fx\System.Core.dll").FullName
 . "$PSScriptRoot/Sources.ps1"
 Build-CSharp CrewOps.dll $src ($refs+@($backup)) -Library
 $fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
 $base=@("$fx\mscorlib.dll","$fx\System.dll","$fx\System.Core.dll")
 Build-CSharp Install.exe Install.cs ($base+@($cecil))
 foreach($pair in 'Tests Flight','ServiceTests Turnaround','AcroTests Acro','DeckTests DeckRules','LayoutTests CockpitLayout','AirfieldTests Airfield'){
  $test,$unit=$pair.Split(' ')
  Build-CSharp "$test.exe" @("$test.cs","$unit.cs") $base
  Invoke-CheckedBuild "$work\$test.exe" @()
 }
 Set-Location $work.FullName
 Invoke-CheckedBuild "$work\Install.exe" @($dir.Path)
 $dest=New-Item -ItemType Directory 'Manual\MaydayAirways_Data\Managed'
 Copy-Item ops-build.dll "$dest\Assembly-CSharp.dll"
 Copy-Item CrewOps.dll $dest.FullName
 Copy-Item "$PSScriptRoot\Assets\CrewMusic.pcm" Manual
 Copy-Item "$PSScriptRoot\CrewOps.cmd","$PSScriptRoot\CrewOps.ps1" Manual
 & "$PSScriptRoot\New-Recovery.ps1" -Patched "$dest\Assembly-CSharp.dll" -Original $backup -OutputDir Manual
 Write-Host "Ready $work\Manual"
}finally{Pop-Location}
