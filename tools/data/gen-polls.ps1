$ow = "https://f.dviz.factoviz.com/UserFiles/0/9/2/2027/OpinionWay%20pour%20Les%20Echos%20et%20Radio%20Classique%20-%20Barom%C3%A8tre%20Pr%C3%A9sitrack%202027%20Vague%203%20-%20Octobre%202026.pdf"
$ifop = "https://www.sudradio.fr/ifop/exclu-presidentielle-2027-glucksmann-grignote-le-pen-reste-intouchable"
function Poll($pollster, $s, $e, $n, $scenario, $url, $res) {
  [ordered]@{ pollster=$pollster; fieldworkStart=$s; fieldworkEnd=$e; sampleSize=$n; scenario=$scenario; sourceUrl=$url
    results=@($res.GetEnumerator() | Sort-Object Value -Descending | ForEach-Object { [ordered]@{ candidateId=$_.Key; percent=$_.Value } }) }
}
$polls = @(
 (Poll "OpinionWay" "2026-10-13" "2026-10-14" 1043 "Philippe, sans Attal" $ow @{ "marine-le-pen"=35; "jean-luc-melenchon"=15; "raphael-glucksmann"=15; "edouard-philippe"=15; "bruno-retailleau"=8; "eric-zemmour"=4; "marine-tondelier"=3; "fabien-roussel"=2; "nicolas-dupont-aignan"=2; "nathalie-arthaud"=1 }),
 (Poll "OpinionWay" "2026-10-13" "2026-10-14" 1043 "Attal, sans Philippe" $ow @{ "marine-le-pen"=37; "raphael-glucksmann"=16; "jean-luc-melenchon"=15; "gabriel-attal"=11; "bruno-retailleau"=9; "eric-zemmour"=4; "marine-tondelier"=3; "fabien-roussel"=2; "nicolas-dupont-aignan"=2; "nathalie-arthaud"=1 }),
 (Poll "OpinionWay" "2026-10-13" "2026-10-14" 1043 "Philippe et Attal" $ow @{ "marine-le-pen"=35; "jean-luc-melenchon"=14; "raphael-glucksmann"=13; "edouard-philippe"=12; "gabriel-attal"=7; "bruno-retailleau"=7; "eric-zemmour"=4; "marine-tondelier"=3; "fabien-roussel"=3; "nicolas-dupont-aignan"=2; "nathalie-arthaud"=0.5 }),
 (Poll "Ifop" "2026-10-12" "2026-10-14" 1525 "Attal, sans Philippe" $ifop @{ "marine-le-pen"=36; "jean-luc-melenchon"=17; "raphael-glucksmann"=16; "gabriel-attal"=13; "bruno-retailleau"=8; "eric-zemmour"=3; "roussel"=0; "marine-tondelier"=2; "nicolas-dupont-aignan"=2; "nathalie-arthaud"=0.5 }),
 (Poll "Ifop" "2026-10-12" "2026-10-14" 1525 "Philippe, sans Attal" $ifop @{ "marine-le-pen"=35; "edouard-philippe"=18; "jean-luc-melenchon"=16; "raphael-glucksmann"=13.5; "bruno-retailleau"=6.5; "eric-zemmour"=3; "fabien-roussel"=3; "marine-tondelier"=2.5; "nicolas-dupont-aignan"=2; "nathalie-arthaud"=0.5 })
)
# correction : Roussel (Ifop, scénario Attal) = 2,5 %
($polls[3].results | Where-Object { $_.candidateId -eq "roussel" }).candidateId = "fabien-roussel"
($polls[3].results | Where-Object { $_.candidateId -eq "fabien-roussel" }).percent = 2.5
$json = ConvertTo-Json -InputObject $polls -Depth 6
[System.IO.File]::WriteAllText((Join-Path $PSScriptRoot "..\..\src\Politikus.Web\Data\polls.json"), $json, (New-Object System.Text.UTF8Encoding($false)))
foreach ($p in $polls) { "{0} {1} -> somme {2}" -f $p.pollster, $p.scenario, (($p.results | Measure-Object percent -Sum).Sum) }
