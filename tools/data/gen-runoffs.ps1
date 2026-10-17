$ErrorActionPreference = 'Stop'
$h = (Invoke-WebRequest "https://en.wikipedia.org/w/index.php?title=Opinion_polling_for_the_2027_French_presidential_election&action=raw" -UseBasicParsing -UserAgent "PolitikusApp/1.0").Content
$lines = $h -split "`n"

$months = @{ Jan=1; January=1; Feb=2; February=2; Mar=3; March=3; Apr=4; April=4; May=5; Jun=6; June=6; Jul=7; July=7; Aug=8; August=8; Sep=9; Sept=9; September=9; Oct=10; October=10; Nov=11; November=11; Dec=12; December=12 }
$sections = @(
  @{ title = "===Philippe vs. Le Pen==="; a = "edouard-philippe"; b = "marine-le-pen" },
  @{ title = "===Attal vs. Le Pen==="; a = "gabriel-attal"; b = "marine-le-pen" },
  @{ title = "===Glucksmann vs. Le Pen==="; a = "raphael-glucksmann"; b = "marine-le-pen" },
  @{ title = "=== Mélenchon vs. Le Pen ==="; a = "jean-luc-melenchon"; b = "marine-le-pen" }
)

function ParseDates($tpl) {
  $parts = ($tpl -replace '^\{\{Opdrts\|', '' -replace '\}\}.*$', '').Split('|') | Where-Object { $_ -and $_ -ne 'year' }
  $year = [int]($parts | Where-Object { $_ -match '^\d{4}$' } | Select-Object -Last 1)
  $nums = @($parts | Where-Object { $_ -match '^\d{1,2}$' } | ForEach-Object { [int]$_ })
  $mons = @($parts | Where-Object { $months.ContainsKey($_) } | ForEach-Object { $months[$_] })
  $endM = $mons[-1]; $startM = $mons[0]
  $startY = if ($startM -gt $endM) { $year - 1 } else { $year }
  return @{ start = (Get-Date -Year $startY -Month $startM -Day $nums[0]).ToString('yyyy-MM-dd'); end = (Get-Date -Year $year -Month $endM -Day $nums[-1]).ToString('yyyy-MM-dd') }
}

$out = foreach ($s in $sections) {
  $i = [Array]::FindIndex($lines, [Predicate[string]]{ param($l) $l.Trim() -eq $s.title })
  if ($i -lt 0) { throw "Section introuvable : $($s.title)" }
  $j = $i + 1; while ($lines[$j] -notmatch '^\|\}') { $j++ }
  $body = ($lines[($i+1)..$j] -join "`n") -split "`n\|-\s*"
  foreach ($row in $body) {
    $cells = @($row -split "`n" | Where-Object { $_ -match '^\|' -and $_ -notmatch '^\|\}' } | ForEach-Object { $_ -replace '^\|\s*', '' })
    if ($cells.Count -lt 5 -or $cells[1] -notmatch 'Opdrts') { continue }
    $m = [regex]::Match($cells[0], '\[(https?://\S+)\s+([^\]]+)\]')
    if (-not $m.Success) { continue }
    $pct = @($cells[3..4] | ForEach-Object { [double](([regex]::Match($_, '(\d+(\.\d+)?)%')).Groups[1].Value) })
    $d = ParseDates ([regex]::Match($cells[1], '\{\{Opdrts[^}]*\}\}').Value)
    if ($d.end -lt '2026-01-01') { continue }
    [ordered]@{
      pollster = $m.Groups[2].Value.Trim(); fieldworkStart = $d.start; fieldworkEnd = $d.end
      sampleSize = [int](($cells[2] -replace '[^\d]', '')); sourceUrl = $m.Groups[1].Value
      candidateA = $s.a; percentA = $pct[0]; candidateB = $s.b; percentB = $pct[1]
    }
  }
}
$json = ConvertTo-Json -InputObject @($out) -Depth 4
[System.IO.File]::WriteAllText((Join-Path $PSScriptRoot "..\..\src\Politikus.Web\Data\runoffs.json"), $json, (New-Object System.Text.UTF8Encoding($false)))
$out | ForEach-Object { "{0,-20} {1}..{2} {3,-18} {4}% / {5}%  (n={6})" -f $_.candidateA, $_.fieldworkStart, $_.fieldworkEnd, $_.pollster, $_.percentA, $_.percentB, $_.sampleSize }
