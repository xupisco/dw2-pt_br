# Builds text\data\*.json (id -> English and Portuguese name/description) from the upstream translation's XMLs.
# Only text fields are taken; the upstream XMLs also carry outdated game numbers, which we never use.
# Usage: .\tools\build-data.ps1 -Upstream <clone of isyuricunha/distant-worlds-2-traducao-portugues-brasileiro> [-GameDir ...]
param(
    [Parameter(Mandatory)] [string]$Upstream,
    [string]$GameDir = 'D:\games\steam\steamapps\common\Distant Worlds 2'
)
$ErrorActionPreference = 'Stop'
$outDir = Join-Path $PSScriptRoot '..\text\data'
New-Item -ItemType Directory -Force $outDir | Out-Null

# Item element -> the fields we translate. Left out on purpose:
#   Race.Name (race names name files: dialog\human.txt, policy\Human.xml, ShipHulls_Human.xml),
#   GameEvent.Name / GeneratedItemName / CharacterRoom (other data refers to them by name).
#   GameEvents are keyed by their English Name (they have no id); their shown texts are translated.
$fields = @{
    ComponentDefinition           = @('Name')
    ResearchProjectDefinition     = @('Name')
    ShipHull                      = @('Name', 'Description')
    Resource                      = @('Name', 'Description')
    OrbType                       = @('Name', 'Description')
    Race                          = @('Description')
    Government                    = @('Name', 'Description', 'LeaderTitle')
    PlanetaryFacilityDefinition   = @('Name', 'Description')
    Artifact                      = @('Name', 'Description')
    TroopDefinition               = @('Name', 'Description')
    CreatureType                  = @('Name', 'Description')
    SpaceItemDefinition           = @('Name', 'Description')
    FixedStructureDefinition      = @('Name')
    ColonyEventDefinition         = @('Name', 'Description')
    FleetTemplate                 = @('Name')   # by FleetTemplateId; nothing refers to them by name
    ArmyTemplate                  = @('Name')   # by ArmyTemplateId
    GameEvent                     = @('Title', 'Description')
}
# Items with no numeric id: the member that identifies them (never translated).
$idOverride = @{ GameEvent = 'Name' }
# Lists of sub-items whose fields are shown: list -> fields; written as "List#index.Field".
$nested = @{ GameEvent = @{ TriggerActions = @('MessageTitle', 'Description', 'ChoiceButtonText'); PlacementActions = @('MessageTitle', 'Description', 'ChoiceButtonText') } }

function Load-Xml($path) { $x = New-Object xml; $x.Load($path); $x }
function Children($node) { @($node.ChildNodes | Where-Object NodeType -eq 'Element') }
function Child($node, $name) { Children $node | Where-Object { $_.get_LocalName() -eq $name } | Select-Object -First 1 }
# The upstream files came through git with CRLF; the game's text uses LF.
# Our corrections to the upstream Portuguese (regex -> replacement), applied to every value.
$fixes = [ordered]@{
    '\[Cça?\]' = '[Caça]'   # [Ftr] (fighter): upstream wrote [Cça] and [Cç]
    '\[Ftr\]' = '[Caça]'    # ...and kept [Ftr] in 42 names
    'Canhão de Saudação' = 'Canhão de Granizo'   # Hail Cannon: hail as in hailstones, not a greeting
    # Fuel Tanker: upstream mixed Petroleiro and Navio-Tanque; we use Nave-Tanque (feminine, like the other ship classes)
    'Navio-Tanque de Combustível Médio' = 'Nave-Tanque Média'
    'Navio-Tanque de Combustível Pequeno' = 'Nave-Tanque Pequena'
    'Tanque de Combustível Médio' = 'Nave-Tanque Média'
    'Pequeno Tanque de Combustível' = 'Nave-Tanque Pequena'
    'Pequeno Petroleiro' = 'Nave-Tanque Pequena'
    'Petroleiro Pequeno' = 'Nave-Tanque Pequena'
    'Petroleiro Grande'  = 'Nave-Tanque Grande'
    'Petroleiro'         = 'Nave-Tanque'
    'Escâneres' = 'Scanners'; '(?-i)escâneres' = 'scanners'; 'Escâner' = 'Scanner'; '(?-i)escâner' = 'scanner'
    'Propulsor Inercial Experimental' = 'Propulsor sem Inércia Experimental'; 'Design de Naves dos Guardiões' = 'Projeto de Naves dos Guardiões'; 'Design de Motores dos Guardiões' = 'Projeto de Motores dos Guardiões'
    'Ataques de Lançadeiras Superiores' = 'Naves de Ataque Superiores'; 'Ônibus de Ataque Avançados' = 'Naves de Ataque Avançadas'; 'Lançadeiras de Ataque' = 'Naves de Ataque'   # Attack Shuttle = Nave de Ataque (2026-12-02)
    'Vírus Psiónico Definitivo' = 'Vírus Psíquico Supremo'; 'Psiónic' = 'Psíquic'; '(?-i)psiónic' = 'psíquic'   # European spelling; the mod uses Psíquico (2026-12-18)
    'Sendero dos Antigos' = 'Senda dos Antigos'; 'acordos de corso' = 'Contratos de Pirataria'; 'Chefe Saqueador' = 'Chefe Incursor'; 'Saqueadores' = 'Incursores'; 'saqueiam colônias' = 'fazem incursões em colônias'   # Raid = Incursão
}
function Fix([string]$s) { foreach ($k in $fixes.Keys) { $s = $s -creplace $k, $fixes[$k] }; $s }
function IdOf($item, $type) {
    if ($idOverride.ContainsKey($type)) { $n = Child $item $idOverride[$type]; if ($n) { return , @($idOverride[$type], $n.InnerText) }; return $null }
    $n = Children $item | Where-Object { $_.get_LocalName() -like '*Id' } | Select-Object -First 1
    if ($n) { , @($n.get_LocalName(), $n.InnerText) } else { $null }
}
function FieldNodes($item, $type) {
    $r = [ordered]@{}
    foreach ($f in $fields[$type]) { $n = Child $item $f; if ($n) { $r[$f] = $n } }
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
function N([string]$s) { if ($null -eq $s) { $s } else { $s.Replace("`r`n", "`n").Replace("`r", "`n") } }

# The game's own English, per item type and id, from the installed data folder (base game; DLC files only if installed).
$current = @{}
foreach ($file in Get-ChildItem (Join-Path $GameDir 'data') -Filter *.xml) {
    try { $x = Load-Xml $file.FullName } catch { continue }
    foreach ($item in Children $x.DocumentElement) {
        $type = $item.get_LocalName()
        if (-not $fields.ContainsKey($type)) { continue }
        $idPair = IdOf $item $type
        if (-not $idPair) { continue }
        $nodes = FieldNodes $item $type
        foreach ($f in $nodes.Keys) {
            $n = $nodes[$f]
            # Ids repeat across files (ShipHulls_<race>.xml reuses ShipHulls.xml ids), so keep every English value.
            if ($n) {
                $k = "$type|$($idPair[1])|$f"
                if (-not $current.ContainsKey($k)) { $current[$k] = [System.Collections.Generic.HashSet[string]]::new() }
                [void]$current[$k].Add((N $n.InnerText))
            }
        }
    }
}
Write-Host "Game English: $($current.Count) fields"

$hullNames = @{}
foreach ($prop in (Get-Content (Join-Path $PSScriptRoot 'hull-names.json') -Raw | ConvertFrom-Json).PSObject.Properties) { if (-not $prop.Name.StartsWith('_')) { $hullNames[$prop.Name] = $prop.Value } }
$byType = @{}
$report = [ordered]@{}
$seen = [System.Collections.Generic.HashSet[string]]::new()
foreach ($en in Get-ChildItem (Join-Path $Upstream 'en') -Filter *.xml) {
    $base = $en.BaseName
    $ptPath = @((Join-Path $Upstream "pt\${base}_PORTUGUES.xml"), (Join-Path $Upstream "pt\$base.xml")) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $ptPath) { continue }
    $xe = Load-Xml $en.FullName
    $xp = Load-Xml $ptPath
    $ie = @(Children $xe.DocumentElement)
    $ip = @(Children $xp.DocumentElement)
    if ($ie.Count -ne $ip.Count) { Write-Warning "${base}: $($ie.Count) English items, $($ip.Count) Portuguese; skipped"; continue }
    for ($i = 0; $i -lt $ie.Count; $i++) {
        $type = $ie[$i].get_LocalName()
        if (-not $fields.ContainsKey($type)) { continue }
        $idPair = IdOf $ie[$i] $type
        if (-not $idPair) { continue }
        $idMember = $idPair[0]
        $id = $idPair[1]
        if (-not $idOverride.ContainsKey($type)) {
            $idPt = (Child $ip[$i] $idMember).InnerText
            if ($idPt -ne $id) { Write-Warning "${base} item ${i}: id $id vs $idPt; skipped"; continue }
        }
        if (-not $byType.ContainsKey($type)) { $byType[$type] = [ordered]@{ type = $type; idMember = $idMember; items = [System.Collections.Generic.List[object]]::new() } }
        $entry = [ordered]@{ id = $(if ($idOverride.ContainsKey($type)) { $id } else { [int]$id }) }
        $enNodes = FieldNodes $ie[$i] $type; $ptNodes = FieldNodes $ip[$i] $type
        foreach ($f in $enNodes.Keys) {
            $ne = $enNodes[$f]; $np = $ptNodes[$f]
            if (-not $ne -or -not $np) { continue }
            $e = N $ne.InnerText; $p = Fix (N $np.InnerText)
            # The game writes line breaks as a literal \n; the upstream Portuguese sometimes has real ones instead.
            if ($e.Contains('\n') -and $p.Contains("`n")) { $p = $p.Replace("`n", '\n') }
            # Hull names: our own table (tools\hull-names.json), consistent with the role names.
            if ($type -eq 'ShipHull' -and $f -eq 'Name' -and $hullNames.ContainsKey($e)) { $p = $hullNames[$e] }
            if ([string]::IsNullOrWhiteSpace($e) -or $e -ceq $p) { continue }
            if (-not $seen.Add("$type|$id|$f|$e")) { continue }   # same item repeated in another file
            $key = "$type|$id|$f"
            $state = if (-not $current.ContainsKey($key)) { 'not installed' } elseif ($current[$key].Contains($e)) { 'same' } else { 'changed' }
            $report["$type $f $state"] = 1 + [int]$report["$type $f $state"]
            if ($state -eq 'changed') { continue }   # the game's English moved on: needs a fresh translation
            $entry[$f] = @($e, $p)
        }
        if ($entry.Count -gt 1) { $byType[$type].items.Add($entry) }
    }
}

foreach ($t in $byType.Values) {
    $path = Join-Path $outDir "$($t.type).json"
    $sorted = [ordered]@{ type = $t.type; idMember = $t.idMember; items = @($t.items | Sort-Object { $_.id }) }
    ($sorted | ConvertTo-Json -Depth 6) | Set-Content $path -Encoding utf8NoBOM
    Write-Host ("{0,-28} {1,5} items -> {2}" -f $t.type, $t.items.Count, (Split-Path $path -Leaf))
}
Write-Host "`nFields (type field state: count):"
$report.GetEnumerator() | Sort-Object Name | ForEach-Object { "  {0}: {1}" -f $_.Name, $_.Value }



