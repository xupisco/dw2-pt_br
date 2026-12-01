# Builds the mod and installs it into the game's mods folder.
# Usage: .\install.ps1 [-GameDir "..."] [-NoRegister] [-Mark]
#   -Mark: writes data\Logs\DW2PtBr\ptbr.json with "mark": true, so translated text shows with ^ and English
#          fallbacks with ~ (text with no mark does not go through the game's text table). Without it, the
#          setting is removed.
param(
    [string]$GameDir = 'D:\games\steam\steamapps\common\Distant Worlds 2',
    [switch]$NoRegister,
    [switch]$Mark
)
$ErrorActionPreference = 'Stop'

$projDir = $PSScriptRoot
$manifest = Get-Content (Join-Path $projDir 'mod.json') -Raw | ConvertFrom-Json
$modName = $manifest.name

dotnet build (Join-Path $projDir 'PtBr.csproj') -c Release -p:GameDir="$GameDir" --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$outDir = Join-Path $projDir 'bin\Release\net8.0'
$target = Join-Path $GameDir "mods\$modName"
New-Item -ItemType Directory -Force $target | Out-Null
Get-ChildItem $outDir -Recurse -File | Where-Object Extension -ne '.pdb' | ForEach-Object {
    $dest = Join-Path $target $_.FullName.Substring($outDir.Length + 1)
    New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
    Copy-Item $_.FullName $dest -Force
}
Write-Host "Copied $modName $($manifest.version) to $target"

# A signature the launcher wrote when it published (dw2modlauncher.sig.json) covers the files of that release: after
# copying new ones it no longer matches, and the launcher would report the mod as changed. The next publish signs again.
$sig = Join-Path $target 'dw2modlauncher.sig.json'
if (Test-Path $sig) { Remove-Item $sig; Write-Host 'Removed the old launcher signature (dw2modlauncher.sig.json)' }

# ptbr.json lives next to the log, never in the mod folder (the launcher publishes the whole folder).
$configDir = Join-Path $GameDir 'data\Logs\DW2PtBr'
$config = Join-Path $configDir 'ptbr.json'
if ($Mark) {
    New-Item -ItemType Directory -Force $configDir | Out-Null
    '{ "mark": true }' | Set-Content $config -Encoding utf8NoBOM
    Write-Host "ptbr.json: mark on"
} elseif (Test-Path $config) {
    Remove-Item $config
    Write-Host "ptbr.json removed: mark off"
}

if ($NoRegister) { return }

# The game loads the mods listed in mods.json; the launcher keeps a copy per profile (mods.<profile>.json).
$modsDir = Join-Path $GameDir 'mods'
$lists = @(Join-Path $modsDir 'mods.json')
$profileFile = Join-Path $modsDir 'currentProfile.txt'
if (Test-Path $profileFile) {
    $profileName = (Get-Content $profileFile -Raw).Trim()
    $profileList = Join-Path $modsDir "mods.$profileName.json"
    if (Test-Path $profileList) { $lists += $profileList }
}
$entry = "mods/$modName"
foreach ($list in $lists) {
    $json = Get-Content $list -Raw | ConvertFrom-Json
    if ($json.order -contains $entry) { Write-Host "Already listed in $(Split-Path $list -Leaf)"; continue }
    Copy-Item $list "$list.$(Get-Date -Format 'yyyyMMdd-HHmmss').ptbr_backup"
    $json.order = @($json.order) + $entry
    ($json | ConvertTo-Json -Compress -Depth 5) | Set-Content $list -NoNewline -Encoding utf8NoBOM
    Write-Host "Added $entry to $(Split-Path $list -Leaf) (backup saved next to it)"
}
