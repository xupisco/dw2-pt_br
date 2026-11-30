# ONE-TIME: text\Tour.json is ours now (reviewed by hand after 2026-11-30). Running this again overwrites the review.
# Builds text\Tour.json (tour title + step index -> English and Portuguese StepTitle / MarkupText) from the upstream
# translation's TourItems XMLs. Only text: the tour structure and control names stay the game's.
# Steps whose English changed in the game since the upstream translation are left out and listed.
param(
    [Parameter(Mandatory)] [string]$Upstream,
    [string]$GameDir = 'D:\games\steam\steamapps\common\Distant Worlds 2'
)
$ErrorActionPreference = 'Stop'
function Load-Xml($path) { $x = New-Object xml; $x.Load($path); $x }
function Steps($xml, $titles) {
    $r = @{}; $n = 0
    foreach ($item in $xml.DocumentElement.SelectNodes('TourItem')) {
        # The upstream translated the tour titles too; $titles gives the English title by position.
        $title = if ($titles) { $titles[$n] } else { $item.SelectSingleNode('Title').InnerText }; $n++
        $i = 0
        foreach ($s in $item.SelectNodes('Steps/TourStep')) {
            $r["$title|$i"] = @{ StepTitle = $s.SelectSingleNode('StepTitle').InnerText; MarkupText = $s.SelectSingleNode('MarkupText').InnerText }
            $i++
        }
    }
    $r
}
function N([string]$s) { if ($null -eq $s) { $s } else { $s.Replace("`r`n", "`n").Replace("`r", "`n") } }
$game = Steps (Load-Xml (Join-Path $GameDir 'data\TourItems.xml'))
$enXml = Load-Xml (Join-Path $Upstream 'en\TourItems.xml')
$enTitles = @($enXml.DocumentElement.SelectNodes('TourItem') | ForEach-Object { $_.SelectSingleNode('Title').InnerText })
$en = Steps $enXml
$pt = Steps (Load-Xml (Join-Path $Upstream 'pt\TourItems_PORTUGUES.xml')) $enTitles

$items = [System.Collections.Generic.List[object]]::new(); $stale = @(); $new = @()
foreach ($k in $game.Keys | Sort-Object) {
    if (-not $pt.ContainsKey($k) -or -not $en.ContainsKey($k)) { $new += $k; continue }
    $title, $index = $k.Split('|')
    $entry = [ordered]@{ tour = $title; step = [int]$index }
    foreach ($f in 'StepTitle', 'MarkupText') {
        $g = N $game[$k][$f]; $e = N $en[$k][$f]; $p = N $pt[$k][$f]
        if ($g -cne $e) { $stale += "$k $f"; continue }
        if ($p -and $p -cne $g) { $entry[$f] = @($g, $p) }
    }
    if ($entry.Count -gt 2) { $items.Add($entry) }
}
$out = Join-Path $PSScriptRoot '..\text\Tour.json'
([ordered]@{ items = $items } | ConvertTo-Json -Depth 5) | Set-Content $out -Encoding utf8NoBOM
"steps translated: $($items.Count); English changed since upstream: $($stale.Count); steps the upstream lacks: $($new.Count)"
if ($stale) { '--- changed'; $stale }
if ($new) { '--- missing'; $new }

