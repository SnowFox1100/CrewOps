param([Parameter(Mandatory=$true)][string]$Game,[string]$Mono="$env:ProgramFiles\Mono",[string]$Original)
$ErrorActionPreference='Stop'
$dir=Resolve-Path "$Game\MaydayAirways_Data\Managed"
if(!$Original){$Original="$dir\Assembly-CSharp.dll"}
$backup=(Resolve-Path $Original).Path
if((Get-FileHash $backup).Hash -ne '232B24F48F206809312A8016235B925A21148C0873FCC4097AA1AF839FAFB736'){throw 'Expected clean game DLL. Supply -Original with the original Assembly-CSharp.dll'}
$Mono=(Resolve-Path $Mono).Path
$csc="$Mono\bin\csc.bat"
$runner="$Mono\bin\mono.exe"
$work=New-Item -ItemType Directory -Path "$PSScriptRoot\build\$(Get-Date -Format yyyyMMdd-HHmmss)"
$cecil="$Mono\lib\mono\gac\Mono.Cecil\0.11.1.0__0738eb9f132ed756\Mono.Cecil.dll"
Copy-Item $cecil $work.FullName
Add-Type -Path "$Mono\lib\mono\msbuild\15.0\bin\Sdks\ILLink.Tasks\tools\net472\Mono.Cecil.dll"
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
Push-Location $PSScriptRoot
try{
 $refs=Get-ChildItem "$dir\UnityEngine*.dll","$dir\Unity.TextMeshPro.dll","$dir\Unity.InputSystem.dll","$dir\Mirror.dll"|ForEach-Object {"/r:$($_.FullName)"}
 . "$PSScriptRoot/Sources.ps1"
 Invoke-CheckedBuild $csc (@('/nologo','/target:library',"/out:$work\CrewOps.dll","/r:$backup")+$refs+$src)
 Invoke-CheckedBuild $csc @('/nologo',"/out:$work\Install.exe","/r:$cecil",'Install.cs')
 foreach($pair in 'Tests Flight','ServiceTests Turnaround','AcroTests Acro','DeckTests DeckRules','LayoutTests CockpitLayout','AirfieldTests Airfield'){
  $test,$unit=$pair.Split(' ')
  Invoke-CheckedBuild $csc @('/nologo',"/out:$work\$test.exe","$test.cs","$unit.cs")
  Invoke-CheckedBuild $runner @("$work\$test.exe")
 }
 Set-Location $work.FullName
 Invoke-CheckedBuild $runner @('Install.exe',$dir.Path)
 $dest=New-Item -ItemType Directory 'Manual\MaydayAirways_Data\Managed'
 Copy-Item ops-build.dll "$dest\Assembly-CSharp.dll"
 Copy-Item CrewOps.dll $dest.FullName
 Copy-Item "$PSScriptRoot\Assets\CrewMusic.pcm" Manual
 Copy-Item "$PSScriptRoot\CrewOps.cmd","$PSScriptRoot\CrewOps.ps1" Manual
 & "$PSScriptRoot\New-Recovery.ps1" -Patched "$dest\Assembly-CSharp.dll" -Original $backup -OutputDir Manual
 Write-Host "Ready $work\Manual"
}finally{Pop-Location}
