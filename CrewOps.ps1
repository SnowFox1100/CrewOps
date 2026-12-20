#requires -Version 5.1
[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateSet('Disable','Enable')][string]$Action = 'Disable',
    [string]$Game,
    [string]$Original
)
$ErrorActionPreference = 'Stop'
$cleanHash = '232B24F48F206809312A8016235B925A21148C0873FCC4097AA1AF839FAFB736'
if (!$Game) {
    $Game = $PSScriptRoot
    if (!(Test-Path -LiteralPath "$Game\MaydayAirways.exe")) { $Game = Split-Path $Game }
}
$Game = (Resolve-Path -LiteralPath $Game).ProviderPath
function Test-GameRunning {
    foreach ($process in (Get-Process -Name MaydayAirways -ErrorAction SilentlyContinue)) {
        if (!$process.Path -or $process.Path -eq "$Game\MaydayAirways.exe") { return $true }
    }
    return $false
}
$managed = "$Game\MaydayAirways_Data\Managed"
$target = "$managed\Assembly-CSharp.dll"
if (!(Test-Path -LiteralPath "$Game\MaydayAirways.exe" -PathType Leaf)) { throw 'Не найден MaydayAirways.exe. Укажите папку игры через -Game.' }
if (Test-GameRunning) { throw 'Сначала закройте Mayday Airways.' }

function Get-DllHash([string]$Path) {
    $sha = [Security.Cryptography.SHA256]::Create()
    $stream = [IO.File]::OpenRead($Path)
    try { return [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-', '') }
    finally { $stream.Dispose(); $sha.Dispose() }
}
function Test-CrewPatch([string]$Path) {
    [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($Path)).Contains("`0CrewOps`0")
}
$current = Get-DllHash $target
if ($current -eq $cleanHash -and $Action -eq 'Disable') { Write-Host 'CrewOps уже отключён.'; return }
if ($current -ne $cleanHash) {
    if (!(Test-CrewPatch $target)) { throw 'Неизвестная версия Assembly-CSharp.dll. Замена отменена.' }
    if ($Action -eq 'Enable') { Write-Host 'В игре уже установлена сборка с CrewOps.'; return }
}

# Keep separate backups for distinct plugin builds.
$plugin = Get-DllHash "$managed\CrewOps.dll"
$store = "$Game\CrewOps-Disabled\$plugin"
$backup = "$store\Assembly-CSharp.dll"
$checksum = "$store\Assembly-CSharp.sha256"
$delta = "$PSScriptRoot\CrewOps-$current.delta"
$recover = !$Original -and $Action -eq 'Disable' -and (Test-Path -LiteralPath $delta -PathType Leaf)
if ($recover) {
    # Restore from the exact release DLL, even on the first run without Crew16.
    $expected = $cleanHash
    if (!('CrewOpsRecovery' -as [type])) {
        Add-Type -TypeDefinition @"
using System.Runtime.InteropServices;
public static class CrewOpsRecovery {
    [DllImport("msdelta.dll", CharSet=CharSet.Unicode, ExactSpelling=true, SetLastError=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static extern bool ApplyDeltaW(long flags, string source, string delta, string target);
}
"@
    }
} elseif ($Action -eq 'Disable') {
    if (!$Original) { $Original = "$Game\Crew16\Assembly-CSharp.original" }
    if (!(Test-Path -LiteralPath $Original -PathType Leaf)) {
        throw 'Нет файла .delta для этой сборки. Перетащите чистую Assembly-CSharp.dll на CrewOps.cmd или передайте путь через -Original.'
    }
    $source = (Resolve-Path -LiteralPath $Original).ProviderPath
    $expected = $cleanHash
    if ((Get-DllHash $source) -ne $expected) { throw 'SHA-256 оригинала не совпадает с версией игры для CrewOps 0.26.' }
} else {
    if (!(Test-Path -LiteralPath $checksum -PathType Leaf)) { throw 'Нет копии для этой версии CrewOps.dll. Установите мод из архива.' }
    $source = $backup
    $expected = (Get-Content -LiteralPath $checksum -Raw).Trim()
    if ((Get-DllHash $source) -ne $expected -or !(Test-CrewPatch $source)) { throw 'Копия мода повреждена.' }
}
if (!$PSCmdlet.ShouldProcess($target, $Action)) { return }

if ($Action -eq 'Disable') {
    [void][IO.Directory]::CreateDirectory($store)
    if (![IO.File]::Exists($backup)) { [IO.File]::Copy($target, $backup) }
    if ((Get-DllHash $backup) -ne $current) { throw "В $store уже есть другая копия. Сохраните её отдельно перед повтором." }
    Set-Content -LiteralPath $checksum -Value $current -Encoding ASCII
}
# Stage on the same volume so replacement is atomic.
$temp = "$managed\$([IO.Path]::GetRandomFileName())"
try {
    if ($recover) {
        if (![CrewOpsRecovery]::ApplyDeltaW(0, $target, $delta, $temp)) {
            throw 'Не удалось восстановить DLL. Проверьте файл .delta из комплекта переключателя.'
        }
    } else {
        [IO.File]::Copy($source, $temp)
    }
    if ((Get-DllHash $temp) -ne $expected -or (Get-DllHash $target) -ne $current) { throw 'Файлы изменились во время операции.' }
    if (Test-GameRunning) { throw 'Сначала закройте игру.' }
    [IO.File]::Replace($temp, $target, [System.Management.Automation.Language.NullString]::Value)
} finally {
    if ([IO.File]::Exists($temp)) { [IO.File]::Delete($temp) }
}
if ($Action -eq 'Disable') { Write-Host "CrewOps отключён. Копия мода в $store" }
else { Write-Host 'CrewOps включён.' }
