# Merges translated exports (tools\check-data.ps1 -Export, Portuguese filled in) into text\data\ours\<Type>.dlc.json
# (the mod and check-data.ps1 read every .json there and merge them by type; the hand-kept <Type>.json stay as they are).
# Entries are appended, never replaced: an id whose English changed keeps its old pair too (the mod picks the pair
# whose English is the one in the game), and ids that two files share (EquipmentTemplates.xml and Artifacts.xml)
# keep both. "file" and "was:" keys are dropped; pairs with no Portuguese are skipped and counted.
# Usage: .\tools\merge-data.ps1 <file.json> [<file.json>...]
param([Parameter(Mandatory, ValueFromRemainingArguments)] [string[]]$Files)
$ErrorActionPreference = 'Stop'
$ours = Join-Path $PSScriptRoot '..\text\data\ours'

foreach ($path in $Files) {
    $in = Get-Content $path -Raw -Encoding utf8 | ConvertFrom-Json
    $target = Join-Path $ours "$($in.type).dlc.json"
    $doc = if (Test-Path $target) { Get-Content $target -Raw -Encoding utf8 | ConvertFrom-Json } else { [pscustomobject]@{ type = $in.type; idMember = $in.idMember; items = @() } }
    $have = [System.Collections.Generic.HashSet[string]]::new()
    $main = Join-Path $ours "$($in.type).json"
    $known = @($doc.items) + $(if (Test-Path $main) { @((Get-Content $main -Raw -Encoding utf8 | ConvertFrom-Json).items) } else { @() })
    foreach ($it in $known) { foreach ($p in $it.PSObject.Properties) { if ($p.Name -ne 'id') { [void]$have.Add("$($it.id)|$($p.Name)|$($p.Value[0])") } } }
    $items = [System.Collections.Generic.List[object]]::new()
    $items.AddRange(@($doc.items))
    $added = 0; $empty = 0; $dup = 0
    foreach ($it in $in.items) {
        $entry = [ordered]@{ id = $it.id }
        foreach ($p in $it.PSObject.Properties) {
            if ($p.Name -in 'id', 'file' -or $p.Name.StartsWith('was:')) { continue }
            if ([string]::IsNullOrWhiteSpace($p.Value[1])) { $empty++; continue }
            if (-not $have.Add("$($it.id)|$($p.Name)|$($p.Value[0])")) { $dup++; continue }
            $entry[$p.Name] = @($p.Value[0], $p.Value[1])
        }
        if ($entry.Count -gt 1) { $items.Add([pscustomobject]$entry); $added += $entry.Count - 1 }
    }
    $out = [ordered]@{ type = $in.type; idMember = $in.idMember; items = $items.ToArray() }
    $out | ConvertTo-Json -Depth 6 | Set-Content $target -Encoding utf8NoBOM
    Write-Host "$($in.type): $added texts added to $(Split-Path $target -Leaf)$(if ($dup) { ", $dup already there" })$(if ($empty) { ", $empty without Portuguese (skipped)" })"
}
