# Mechanical checks of text\GameText.pt-BR.txt against the game's current English (data\GameText.txt).
# Usage: .\tools\check-text.ps1 [-Out report.txt] [-GameDir ...]
# Prints a summary per check; the full list (key, English, Portuguese) goes to -Out.
param(
    [string]$Out = (Join-Path $env:TEMP 'ptbr-check.txt'),
    [string]$GameDir = 'D:\games\steam\steamapps\common\Distant Worlds 2'
)
$ErrorActionPreference = 'Stop'
function Load($p) { $d = [ordered]@{}; foreach ($l in [IO.File]::ReadAllLines($p)) { $i = $l.IndexOf(';'); if ($i -gt 0) { $d[$l.Substring(0, $i).Trim()] = $l.Substring($i + 1) } }; $d }
$en = Load (Join-Path $GameDir 'data\GameText.txt')
$pt = Load (Join-Path $PSScriptRoot '..\text\GameText.pt-BR.txt')

# Terms the glossary (GLOSSARIO.md) says not to use: regex -> what to use.
$avoid = [ordered]@{
    '(?i)\bpetroleir'                         = 'Nave-Tanque'
    '(?i)\bnavios?-tanque'                    = 'Nave-Tanque'
    '(?i)tanques? de combustível'             = 'Nave-Tanque'
    '(?i)\bnaves? capitânias?|\bnaves? bandeira' = 'Nave-Almirante'
    '(?i)desgaste de guerra'                  = 'Fadiga de Guerra'
    '(?i)\bespaçoporto'                       = 'Porto Espacial'
    '\bShadowports?\b'                        = 'Porto Sombrio'
    '(?i)\bnave-colônia|\bnaves-colônia|naves? de colonização' = 'Nave Colonial'
    '(?i)\bhiper ?pulso|\bhiper salto'        = 'Hipersalto'
    '(?i)\bdirecionamento\b|\bpontaria\b|\bmiramento\b' = 'Mira'
    '(?i)\bretrofits?\b'                      = 'Modernizar / Modernização'
    '\bDesigns?\b'                            = 'Projeto'
    '(?i)\bresort'                            = 'Lazer'
    '(?i)\bsucate|\bdescartar\b'              = 'Desmontar (scrap)'
    '(?i)naufrágio'                           = 'conferir: crash research = Pesquisa Acelerada'
    '(?i)\bcontratorpedeiro'                  = 'Destroyer'
    '(?i)\bnave capital\b'                    = 'Nave-Almirante / Encouraçado'
    '\[Cça?\]'                                = '[Caça]'
}

$issues = [ordered]@{}
function Add($check, $key, $note) { if (-not $issues.Contains($check)) { $issues[$check] = [System.Collections.Generic.List[string]]::new() }; $issues[$check].Add("$key`n    EN: $($en[$key])`n    PT: $($pt[$key])$(if ($note) { "`n    -> $note" })") }
function Tokens($s, $re) { (([regex]::Matches($s, $re) | ForEach-Object Value) | Sort-Object) -join ' ' }
function EndOf($s) { $t = $s.TrimEnd(); if ($t -match '(\.\.\.|…|[.:!?])$') { $Matches[1] -replace '…', '...' } else { '' } }

foreach ($k in $pt.Keys) {
    $p = $pt[$k]
    if (-not $en.Contains($k)) { Add 'chave que o jogo não tem mais' $k $null; continue }
    $e = $en[$k]
    if ((Tokens $e '\{\d+\}') -ne (Tokens $p '\{\d+\}')) { Add 'placeholders diferentes' $k $null }
    if ((Tokens $e '\[/?[A-Z]+\]') -ne (Tokens $p '\[/?[A-Z]+\]')) { Add 'marcação [..] diferente' $k $null }
    if (([regex]::Matches($e, '\\n')).Count -ne ([regex]::Matches($p, '\\n')).Count) { Add 'quantidade de \n diferente' $k $null }
    if ((EndOf $e) -ne (EndOf $p)) { Add 'pontuação final diferente' $k "EN termina em '$(EndOf $e)', PT em '$(EndOf $p)'" }
    if ($p -match '  ' -or $p -ne $p.Trim()) { Add 'espaço duplo ou nas pontas' $k $null }
    if ($p -match ' [,.:;!?](?!\.)' ) { Add 'espaço antes de pontuação' $k $null }
    if ($e -cmatch '^[A-Z]' -and $p -cmatch '^[a-zà-ú]') { Add 'inicial minúscula (inglês maiúscula)' $k $null }
    if ($p -ceq $e -and $e -match '[a-z]{3,}\s+[a-z]{3,}') { Add 'igual ao inglês' $k $null }
    foreach ($re in $avoid.Keys) { if ($p -cmatch $re) { Add 'termo fora do glossário' $k $avoid[$re]; break } }
}
$missing = @($en.Keys | Where-Object { -not $pt.Contains($_) -and $en[$_] -match '[A-Za-z]{2}' })

$report = [System.Text.StringBuilder]::new()
"Sem tradução: $($missing.Count) chaves"
foreach ($c in $issues.Keys) {
    "{0,-40} {1,5}" -f $c, $issues[$c].Count
    [void]$report.AppendLine("=== $c ($($issues[$c].Count))")
    foreach ($x in $issues[$c]) { [void]$report.AppendLine($x) }
}
[void]$report.AppendLine("=== sem tradução ($($missing.Count))")
foreach ($k in $missing) { [void]$report.AppendLine("$k`n    EN: $($en[$k])") }
[IO.File]::WriteAllText($Out, $report.ToString(), [Text.UTF8Encoding]::new($false))
"Relatório: $Out"
