# Compares the game's data XMLs with text\data (and text\data\ours): per item type, what is translated, what the
# game changed since (our English no longer matches, so the mod leaves it in English) and what is new (no entry).
# Run after a game update. Writes reports\data-check.txt.
# With -Export <folder>: also writes the changed and new texts in full, one <Type>.json per type in the format of
# text\data\ours (Portuguese left empty; changed ones carry the old English and Portuguese in "was"), to translate
# and then merge with tools\merge-data.ps1.
# Usage: .\tools\check-data.ps1 [-GameDir ...] [-Export <folder>]
param([string]$GameDir = 'D:\games\steam\steamapps\common\Distant Worlds 2', [string]$Export)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..'

# Same fields as build-data.ps1.
$fields = @{
    ComponentDefinition = @('Name'); ResearchProjectDefinition = @('Name'); ShipHull = @('Name', 'Description')
    Resource = @('Name', 'Description'); OrbType = @('Name', 'Description'); Race = @('Description')
    Government = @('Name', 'Description', 'LeaderTitle'); PlanetaryFacilityDefinition = @('Name', 'Description')
    Artifact = @('Name', 'Description'); TroopDefinition = @('Name', 'Description'); CreatureType = @('Name', 'Description')
    SpaceItemDefinition = @('Name', 'Description'); FixedStructureDefinition = @('Name')
    ColonyEventDefinition = @('Name', 'Description'); FleetTemplate = @('Name'); ArmyTemplate = @('Name')
    GameEvent = @('Title', 'Description')
}
$idOverride = @{ GameEvent = 'Name' }
$nested = @{
    GameEvent = @{ TriggerActions = @('MessageTitle', 'Description', 'ChoiceButtonText'); PlacementActions = @('MessageTitle', 'Description', 'ChoiceButtonText') }
    Race = @{ EmpireDirections = @('DescriptionBonuses', 'DescriptionObjective') }
}
# Lists of strings, one key per string ("FeatureExplanations#2"): the special features on the race and government screens.
$lists = @{ Race = @('FeatureExplanations'); Government = @('FeatureExplanations') }

function Children($node) { @($node.ChildNodes | Where-Object NodeType -eq 'Element') }
function Child($node, $name) { Children $node | Where-Object { $_.get_LocalName() -eq $name } | Select-Object -First 1 }
function N([string]$s) { if ($null -eq $s) { $s } else { $s.Replace("`r`n", "`n").Replace("`r", "`n") } }
function IdOf($item, $type) {
    if ($idOverride.ContainsKey($type)) { $n = Child $item $idOverride[$type]; if ($n) { return $n.InnerText }; return $null }
    $n = Children $item | Where-Object { $_.get_LocalName() -like '*Id' } | Select-Object -First 1
    if ($n) { $n.InnerText } else { $null }
}
function FieldNodes($item, $type) {
    $r = [ordered]@{}
    foreach ($f in $fields[$type]) { $n = Child $item $f; if ($n) { $r[$f] = $n } }
    if ($lists.ContainsKey($type)) {
        foreach ($list in $lists[$type]) { $ln = Child $item $list; if ($ln) { $subs = @(Children $ln); for ($j = 0; $j -lt $subs.Count; $j++) { $r["$list#$j"] = $subs[$j] } } }
    }
    if ($nested.ContainsKey($type)) {
        foreach ($list in $nested[$type].Keys) {
            $ln = Child $item $list
            if (-not $ln) { continue }
            $subs = @(Children $ln)
            for ($j = 0; $j -lt $subs.Count; $j++) { foreach ($f in $nested[$type][$list]) { $n = Child $subs[$j] $f; if ($n) { $r["$list#$j.$f"] = $n } } }
        }
    }
    $r
}

# Ours: type|id|field -> set of English; plus type|*|field for "id": null entries (matched by English alone).
$ours = @{}
$oursPt = @{}
foreach ($file in @(Get-ChildItem (Join-Path $root 'text\data') -Filter *.json) + @(Get-ChildItem (Join-Path $root 'text\data\ours') -Filter *.json)) {
    $j = Get-Content $file.FullName -Raw | ConvertFrom-Json
    foreach ($it in $j.items) {
        $id = if ($null -eq $it.id) { '*' } else { "$($it.id)" }
        foreach ($p in $it.PSObject.Properties) {
            if ($p.Name -eq 'id') { continue }
            $k = "$($j.type)|$id|$($p.Name)"
            if (-not $ours.ContainsKey($k)) { $ours[$k] = [System.Collections.Generic.HashSet[string]]::new() }
            [void]$ours[$k].Add((N $p.Value[0]))
            $oursPt["$k|$(N $p.Value[0])"] = $p.Value[1]
        }
    }
}

$count = [ordered]@{}
$changed = [System.Collections.Generic.List[string]]::new()
$new = [System.Collections.Generic.List[string]]::new()
$seen = [System.Collections.Generic.HashSet[string]]::new()
$toExport = [ordered]@{}   # type -> id -> ordered fields
foreach ($file in Get-ChildItem (Join-Path $GameDir 'data') -Filter *.xml | Sort-Object Name) {
    $x = New-Object xml
    try { $x.Load($file.FullName) } catch { continue }
    foreach ($item in Children $x.DocumentElement) {
        $type = $item.get_LocalName()
        if (-not $fields.ContainsKey($type)) { continue }
        $id = IdOf $item $type
        if ($null -eq $id) { continue }
        $nodes = FieldNodes $item $type
        foreach ($f in $nodes.Keys) {
            $e = N $nodes[$f].InnerText
            if ([string]::IsNullOrWhiteSpace($e)) { continue }
            if (-not $seen.Add("$type|$id|$f|$e")) { continue }
            $k = "$type|$id|$f"
            $state = if (($ours.ContainsKey($k) -and $ours[$k].Contains($e)) -or ($ours.ContainsKey("$type|*|$f") -and $ours["$type|*|$f"].Contains($e))) { 'ok' }
                elseif ($ours.ContainsKey($k)) { 'changed' } else { 'new' }
            if (-not $count.Contains($type)) { $count[$type] = [ordered]@{ ok = 0; changed = 0; new = 0 } }
            $count[$type][$state]++
            $short = if ($e.Length -gt 110) { $e.Substring(0, 110) + '...' } else { $e }
            $short = $short.Replace("`n", ' ')
            if ($state -eq 'changed') {
                $was = @($ours[$k])[0]; if ($was.Length -gt 110) { $was = $was.Substring(0, 110) + '...' }
                $changed.Add("$type $id $f ($($file.Name))`n    now: $short`n    was: $($was.Replace("`n", ' '))")
            } elseif ($state -eq 'new') { $new.Add("$type $id $f ($($file.Name)): $short") }
            if ($Export -and $state -ne 'ok') {
                if (-not $toExport.Contains($type)) { $toExport[$type] = [ordered]@{} }
                $ek = "$($file.Name)|$id"
                if (-not $toExport[$type].Contains($ek)) { $toExport[$type][$ek] = [ordered]@{ id = $(if ($idOverride.ContainsKey($type)) { $id } else { [int]$id }); file = $file.Name } }
                $toExport[$type][$ek][$f] = @($e, '')
                if ($state -eq 'changed') { $was = @($ours[$k])[0]; $toExport[$type][$ek]["was:$f"] = @($was, $oursPt["$k|$was"]) }
            }
        }
    }
}

$out = [System.Collections.Generic.List[string]]::new()
$out.Add("Data check, $(Get-Date -Format 'yyyy-MM-dd HH:mm'), game data in $GameDir")
$out.Add('')
$out.Add(('{0,-30} {1,6} {2,8} {3,6}' -f @('Type', 'ok', 'changed', 'new')))
foreach ($t in $count.Keys) { $out.Add(('{0,-30} {1,6} {2,8} {3,6}' -f @($t, $count[$t].ok, $count[$t].changed, $count[$t].new))) }
$out.Add(''); $out.Add("== Changed in the game (our English no longer matches; shown in English) ($($changed.Count))"); $out.AddRange($changed)
$out.Add(''); $out.Add("== New (no entry) ($($new.Count))"); $out.AddRange($new)
$report = Join-Path $root 'reports\data-check.txt'
$out | Set-Content $report -Encoding utf8NoBOM
$out | Select-Object -First ($count.Count + 4)
Write-Host "Report: $report"
if ($Export) {
    New-Item -ItemType Directory -Force $Export | Out-Null
    $idMembers = @{}
    foreach ($file in Get-ChildItem (Join-Path $root 'text\data') -Filter *.json) { $j = Get-Content $file.FullName -Raw | ConvertFrom-Json; $idMembers[$j.type] = $j.idMember }
    foreach ($t in $toExport.Keys) {
        $doc = [ordered]@{ type = $t; idMember = $idMembers[$t]; items = @($toExport[$t].Values) }
        $doc | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $Export "$t.json") -Encoding utf8NoBOM
        Write-Host "Export: $t $($toExport[$t].Count) items"
    }
}
