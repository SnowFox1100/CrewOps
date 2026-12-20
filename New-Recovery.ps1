param([Parameter(Mandatory)][string]$Patched, [Parameter(Mandatory)][string]$Original, [Parameter(Mandatory)][string]$OutputDir)
$ErrorActionPreference = 'Stop'
if ((Get-FileHash -LiteralPath $Original).Hash -ne '232B24F48F206809312A8016235B925A21148C0873FCC4097AA1AF839FAFB736') { throw 'Expected the clean game DLL.' }
if (!('CrewOpsDeltaBuilder' -as [type])) {
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class CrewOpsDeltaBuilder {
    [StructLayout(LayoutKind.Sequential)]
    struct Input { public IntPtr data; public UIntPtr size; public int editable; }
    [DllImport("msdelta.dll", CharSet=CharSet.Unicode, SetLastError=true, ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern bool CreateDeltaW(long types, long set, long reset, string source, string target,
        string sourceOptions, string targetOptions, Input options, IntPtr time, uint hash, string output);
    public static void Create(string source, string target, string output) {
        if (!CreateDeltaW(1,0,0,source,target,null,null,new Input(),IntPtr.Zero,0,output))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
}
"@
}
$hash = (Get-FileHash -LiteralPath $Patched).Hash
$output = Join-Path (Resolve-Path -LiteralPath $OutputDir).ProviderPath "CrewOps-$hash.delta"
[CrewOpsDeltaBuilder]::Create((Resolve-Path -LiteralPath $Patched).ProviderPath, (Resolve-Path -LiteralPath $Original).ProviderPath, $output)
