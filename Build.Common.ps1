$dir=Resolve-Path "$Game\MaydayAirways_Data\Managed"
if(!$Original){$Original="$dir\Assembly-CSharp.dll"}
$backup=(Resolve-Path $Original).Path
if((Get-FileHash $backup).Hash -ne '232B24F48F206809312A8016235B925A21148C0873FCC4097AA1AF839FAFB736'){throw 'Expected clean game DLL. Supply -Original with the original Assembly-CSharp.dll'}
$work=New-Item -ItemType Directory -Path "$PSScriptRoot\build\$(Get-Date -Format yyyyMMdd-HHmmss)"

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

function Invoke-CheckedBuild($exe,[string[]]$arguments){
 & $exe @arguments
 if($LASTEXITCODE -ne 0){throw "Failed $exe ($LASTEXITCODE)"}
}
Push-Location $PSScriptRoot
try{
 Copy-Item $cecil $work.FullName
 Add-Type -Path $cecilRuntime
 Update-CrewBuild $backup $false
 Update-CrewBuild "$work\patched.dll" $true
 . "$PSScriptRoot/Sources.ps1"
 $refs=(Get-ChildItem "$dir\UnityEngine*.dll","$dir\Unity.TextMeshPro.dll","$dir\Unity.InputSystem.dll","$dir\Mirror.dll").FullName
 Build-CSharp CrewOps.dll $src ($refs+@($backup)) -Library
 Build-CSharp Install.exe @('Install.cs') @($cecil)
 foreach($pair in 'Tests Flight','ServiceTests Turnaround','AcroTests Acro','DeckTests DeckRules','LayoutTests CockpitLayout','AirfieldTests Airfield'){
  $test,$unit=$pair.Split(' ')
  Build-CSharp "$test.exe" @("$test.cs","$unit.cs") @()
  Invoke-CrewBinary "$work\$test.exe" @()
 }
 Set-Location $work.FullName
 Invoke-CrewBinary "$work\Install.exe" @($dir.Path)
 $dest=New-Item -ItemType Directory 'Manual\MaydayAirways_Data\Managed'
 Copy-Item ops-build.dll "$dest\Assembly-CSharp.dll"
 Copy-Item CrewOps.dll $dest.FullName
 Copy-Item "$PSScriptRoot\Assets\CrewMusic.pcm" Manual
 Copy-Item "$PSScriptRoot\CrewOps.cmd","$PSScriptRoot\CrewOps.ps1" Manual
 & "$PSScriptRoot\New-Recovery.ps1" -Patched "$dest\Assembly-CSharp.dll" -Original $backup -OutputDir Manual
 Write-Host "Ready $work\Manual"
}finally{Pop-Location}
