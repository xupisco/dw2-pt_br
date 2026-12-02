# Short texts that grew past what their group of labels has room for.
# Usage: .\tools\check-length.ps1 [-Out reports\lengths.md] [-Percentile 90] [-Tolerance 0] [-MaxEnglish 40] [-MinLabels 8] [-GameDir ...]
#
# Groups are the blank-line blocks of the game's English GameText.txt (component stats, policy options, table
# headers...): a block's texts usually share one place on screen. A group's limit is the given percentile of its
# English lengths (the screen was made for the English; the percentile leaves out the few that overflow in English
# too), unless tools\length-limits.json sets one for that group (by its first key). Only label-like texts count:
# English up to -MaxEnglish characters, one line, no sentence end. Groups with fewer than
# -MinLabels labels are left out (their limit would be their own English).
param(
    [string]$Out = (Join-Path $PSScriptRoot '..\reports\lengths.md'),
    [int]$Percentile = 90,
    [int]$Tolerance = 0,
    [int]$MaxEnglish = 40,
    [int]$MinLabels = 8,
    [string]$GameDir = 'D:\games\steam\steamapps\common\Distant Worlds 2'
)
$ErrorActionPreference = 'Stop'

function Text($line) { $i = $line.IndexOf(';'); if ($i -gt 0) { , @($line.Substring(0, $i).Trim(), $line.Substring($i + 1)) } }

# English, in blocks.
$groups = [System.Collections.Generic.List[object]]::new()
$current = $null
foreach ($line in [IO.File]::ReadAllLines((Join-Path $GameDir 'data\GameText.txt'))) {
    $t = Text $line
    if (-not $t) { $current = $null; continue }
    if (-not $current) { $current = [ordered]@{}; $groups.Add($current) }
    $current[$t[0]] = $t[1]
}

$pt = @{}
foreach ($line in [IO.File]::ReadAllLines((Join-Path $PSScriptRoot '..\text\GameText.pt-BR.txt'))) {
    $t = Text $line
    if ($t) { $pt[$t[0]] = $t[1] }
}

$limits = @{}
$limitsPath = Join-Path $PSScriptRoot 'length-limits.json'
if (Test-Path $limitsPath) {
    (Get-Content $limitsPath -Raw | ConvertFrom-Json).groups.PSObject.Properties | ForEach-Object { $limits[$_.Name] = [int]$_.Value }
}

function IsLabel($s) { $s.Length -le $MaxEnglish -and $s -notmatch '\\n' -and $s.TrimEnd() -notmatch '[.!?]$' }

$found = foreach ($g in $groups) {
    $labels = @($g.Keys | Where-Object { IsLabel $g[$_] })
    if ($labels.Count -lt $MinLabels) { continue }
    $first = @($g.Keys)[0]
    $lengths = @($labels | ForEach-Object { $g[$_].Length } | Sort-Object)
    $auto = $lengths[[Math]::Min($lengths.Count - 1, [Math]::Ceiling($lengths.Count * $Percentile / 100) - 1)]
    $limit = if ($limits.ContainsKey($first)) { $limits[$first] } else { $auto }
    $over = foreach ($k in $labels) {
        $p = $pt[$k]
        if ($p -and $p.Length -gt $limit + $Tolerance -and $p.Length -gt $g[$k].Length) {
            [pscustomobject]@{ Key = $k; En = $g[$k]; Pt = $p; Excess = $p.Length - $limit }
        }
    }
    if ($over) {
        [pscustomobject]@{ First = $first; Last = @($g.Keys)[-1]; Labels = $labels.Count; Limit = $limit; Set = $limits.ContainsKey($first); Over = @($over | Sort-Object Excess -Descending) }
    }
}
$found = @($found | Sort-Object { $_.Over.Count } -Descending)

$md = [System.Collections.Generic.List[string]]::new()
$total = ($found | ForEach-Object { $_.Over.Count } | Measure-Object -Sum).Sum
$md.Add("# Textos acima do limite do grupo")
$md.Add("")
$md.Add("$total textos em $($found.Count) grupos. Limite: percentil $Percentile do inglês do grupo (ou o de length-limits.json), tolerância $Tolerance, só rótulos (inglês até $MaxEnglish caracteres, uma linha, sem ponto final).")
foreach ($g in $found) {
    $md.Add("")
    $md.Add("## $($g.First) … $($g.Last)")
    $md.Add("")
    $md.Add("$($g.Over.Count) de $($g.Labels) rótulos acima de **$($g.Limit)** caracteres$(if ($g.Set) { ' (definido à mão)' } else { '' }).")
    $md.Add("")
    $md.Add("| Chave | Inglês | Português | + |")
    $md.Add("|---|---|---|---|")
    foreach ($o in $g.Over) {
        $md.Add("| ``$($o.Key)`` | $($o.En -replace '\|', '\|') ($($o.En.Length)) | $($o.Pt -replace '\|', '\|') ($($o.Pt.Length)) | $($o.Excess) |")
    }
}
New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
[IO.File]::WriteAllLines($Out, $md)
"$total texts over their group's limit in $($found.Count) groups -> $Out"
$found | Select-Object -First 15 | ForEach-Object { "  {0,3}  limit {1,2}  {2}" -f $_.Over.Count, $_.Limit, $_.First }
