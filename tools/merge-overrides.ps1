# Folds text\GameText.pt-BR.overrides.txt into text\GameText.pt-BR.txt: a key already there gets its line replaced
# in place, a new key is appended at the end. Then the overrides file is emptied (kept for quick fixes).
$ErrorActionPreference = 'Stop'
$main = Join-Path $PSScriptRoot '..\text\GameText.pt-BR.txt'
$over = Join-Path $PSScriptRoot '..\text\GameText.pt-BR.overrides.txt'
function Key([string]$line) { $i = $line.IndexOf(';'); if ($i -gt 0) { $line.Substring(0, $i).Trim() } else { $null } }

$lines = [System.Collections.Generic.List[string]]::new([IO.File]::ReadAllLines($main))
# Keys are case-sensitive in the game ("disabled" and "Disabled" are two texts); a PowerShell @{} is not, and put
# the 0.0.7 overrides for Destroyed/Disabled/Damaged on the lowercase keys' lines.
$index = [System.Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
for ($i = 0; $i -lt $lines.Count; $i++) { $k = Key $lines[$i]; if ($k -and -not $index.ContainsKey($k)) { $index[$k] = $i } }
$replaced = 0; $added = 0
foreach ($line in [IO.File]::ReadAllLines($over)) {
    $k = Key $line
    if (-not $k) { continue }
    if ($index.ContainsKey($k)) { $lines[$index[$k]] = $line; $replaced++ }
    else { $lines.Add($line); $index[$k] = $lines.Count - 1; $added++ }
}
[IO.File]::WriteAllText($main, ($lines -join "`n") + "`n", [Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText($over, '', [Text.UTF8Encoding]::new($false))
"replaced $replaced, added $added"
