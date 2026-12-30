param([Parameter(Mandatory=$true)][string]$Game,[string]$Mono="$env:ProgramFiles\Mono",[string]$Original)
$ErrorActionPreference='Stop'
$Mono=(Resolve-Path $Mono).Path
$csc="$Mono\bin\csc.bat"
$runner="$Mono\bin\mono.exe"
$cecil="$Mono\lib\mono\gac\Mono.Cecil\0.11.1.0__0738eb9f132ed756\Mono.Cecil.dll"
$cecilRuntime="$Mono\lib\mono\msbuild\15.0\bin\Sdks\ILLink.Tasks\tools\net472\Mono.Cecil.dll"

function Build-CSharp($name,$sources,$libraries,[switch]$Library){
 $flags=@('/nologo',"/out:$work\$name")
 if($Library){$flags+='/target:library'}
 foreach($lib in $libraries){$flags+="/r:$lib"}
 Invoke-CheckedBuild $csc ($flags+$sources)
}
function Invoke-CrewBinary($path,$arguments){
 Invoke-CheckedBuild $runner (@($path)+$arguments)
}
. "$PSScriptRoot/Build.Common.ps1"
