#requires -Version 7.0
param([string]$Game=(Split-Path $PSScriptRoot),[string]$Original="$Game\Crew16\Assembly-CSharp.original")
$ErrorActionPreference='Stop'
$cecil=$cecilRuntime="$Game\Crew16\Mono.Cecil.dll"
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$base=@("$fx\mscorlib.dll","$fx\System.dll","$fx\System.Core.dll")

function Build-CSharp($name,$sources,$libraries,[switch]$Library){
 $kind=if($Library){'DynamicallyLinkedLibrary'}else{'ConsoleApplication'}
 $options=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]$kind)
 $trees=foreach($file in $sources){
  [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText("$PSScriptRoot\$file"),$null,$file)
 }
 $refs=foreach($file in ($base+$libraries)){[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($file)}
 $comp=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create(
  [IO.Path]::GetFileNameWithoutExtension($name),[Microsoft.CodeAnalysis.SyntaxTree[]]$trees,
  [Microsoft.CodeAnalysis.MetadataReference[]]$refs,$options)
 $stream=[IO.File]::Create("$work\$name")
 try{$result=$comp.Emit($stream)}finally{$stream.Dispose()}
 foreach($item in $result.Diagnostics){if($item.Severity -in 'Warning','Error'){Write-Host $item}}
 if(!$result.Success){throw "Compilation failed for $name"}
}
function Invoke-CrewBinary($path,$arguments){
 Invoke-CheckedBuild $path $arguments
}
. "$PSScriptRoot/Build.Common.ps1"
