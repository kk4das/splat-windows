<#
.SYNOPSIS
  Stage G9: checks that SPLAT!'s path loss is the same both ways round, which the talk-in figure assumes.
.DESCRIPTION
  Runs the unchanged engine (dist\splat.exe) on each path twice, transmitter and receiver swapped:
  K4HTA to the test stations (KK4DAS at 30 ft, Legion Hall at 6 ft) and to 30 member-like points at
  6 ft, 3 to 40 miles away in six directions, with ITWOM (SPLAT!'s default) and Longley-Rice
  (-olditm), at 146.685 MHz and 446.0 MHz, on the project's 3-arc-second terrain (data\sdf3).
  Compares the model's path loss line from each pair of reports, against the G9 plan's 0.5 dB line.
  Result (2026-12-05): far from reciprocal (ITWOM by up to 24.6 dB, median 14.9, and lower loss with
  the member transmitting in 61 of 64 pairs; Longley-Rice by up to 28.9 dB, median 3.2), so the
  owner decided (G19) that talk-in uses the loss from the repeater's own run, both
  ways. This script is kept as the record of why; it reports, and no longer fails.
.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File scripts\g9_reciprocity.ps1 -Out tests\results\stageG9-reciprocity.txt
#>
param([string]$Out = '', [double]$Limit = 0.5)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$exe = Join-Path $root 'dist\splat.exe'
$sdf = Join-Path $root 'data\sdf3'
$inp = Join-Path $root 'tests\cases\inputs'
$work = Join-Path $root 'work\g9-reciprocity'
if (Test-Path $work) { Remove-Item -Recurse -Force $work -Confirm:$false }
New-Item -ItemType Directory $work | Out-Null
$ci = [Globalization.CultureInfo]::InvariantCulture

function Write-Qth([string]$name, [double]$lat, [double]$lonEast, [double]$feet) {
    # SPLAT!'s .qth: name, latitude, longitude west-positive, height (feet unless "m").
    $w = -$lonEast; if ($w -lt 0) { $w += 360 }
    $t = "$name`n$($lat.ToString('0.000000', $ci))`n$($w.ToString('0.000000', $ci))`n$($feet.ToString('0.0', $ci))`n"
    [IO.File]::WriteAllText((Join-Path $work ($name.ToLower() + '.qth')), $t.Replace("`n", "`r`n"))
}

$rpt = @{ Name = 'K4HTA'; Lat = 38.924216; Lon = -77.205793; Ft = 240.0 }
$sites = @(
    @{ Name = 'KK4DAS'; Lat = 38.96; Lon = -77.28; Ft = 30.0 },
    @{ Name = 'Legion_Hall'; Lat = 38.905259; Lon = -77.270717; Ft = 6.0 }
)
# Member-like points: 6 ft (a handheld or a car), on great circles from K4HTA.
$n = 0
foreach ($az in 0, 60, 120, 180, 240, 300) {
    foreach ($mi in 3, 8, 15, 25, 40) {
        $n++
        $d = $mi * 1.609344 / 6371.0; $b = $az * [Math]::PI / 180
        $la1 = $rpt.Lat * [Math]::PI / 180; $lo1 = $rpt.Lon * [Math]::PI / 180
        $la2 = [Math]::Asin([Math]::Sin($la1) * [Math]::Cos($d) + [Math]::Cos($la1) * [Math]::Sin($d) * [Math]::Cos($b))
        $lo2 = $lo1 + [Math]::Atan2([Math]::Sin($b) * [Math]::Sin($d) * [Math]::Cos($la1), [Math]::Cos($d) - [Math]::Sin($la1) * [Math]::Sin($la2))
        $sites += @{ Name = ('M{0:00}' -f $n); Lat = $la2 * 180 / [Math]::PI; Lon = $lo2 * 180 / [Math]::PI; Ft = 6.0; About = "$mi mi at $az deg" }
    }
}
Write-Qth $rpt.Name $rpt.Lat $rpt.Lon $rpt.Ft
foreach ($s in $sites) { Write-Qth $s.Name $s.Lat $s.Lon $s.Ft }

# The radio settings follow the transmitter's file name, so each site gets a copy of K4HTA's (ERP is
# irrelevant to path loss; the frequency is set per run with -f).
$lrp = Get-Content (Join-Path $inp 'k4hta.lrp') -Raw
foreach ($s in @($rpt) + $sites) { [IO.File]::WriteAllText((Join-Path $work ($s.Name.ToLower() + '.lrp')), $lrp) }

function Get-Loss([string]$tx, [string]$rx, [string[]]$extra) {
    $args_ = @('-t', $tx.ToLower(), '-r', $rx.ToLower(), '-d', $sdf) + $extra
    Push-Location $work
    try { & $exe @args_ *> $null } finally { Pop-Location }
    $rep = Join-Path $work "$tx-to-$rx.txt"
    if (-not (Test-Path $rep)) { throw "SPLAT! wrote no report for $tx to $rx ($($extra -join ' '))" }
    $line = Get-Content $rep | Where-Object { $_ -match '^(ITWOM Version [\d.]+|Longley-Rice) path loss: ([\d.]+) dB' } | Select-Object -First 1
    if (-not $line) { throw "No path loss line in $rep" }
    $null = $line -match ': ([\d.]+) dB'
    $v = [double]::Parse($Matches[1], $ci)
    Remove-Item $rep
    return $v
}

$rows = New-Object Collections.Generic.List[string]
$worst = 0.0; $worstAt = ''; $count = 0; $over = 0
foreach ($model in @(@{ Name = 'ITWOM'; Args = @() }, @{ Name = 'Longley-Rice'; Args = @('-olditm') })) {
    foreach ($f in '146.685', '446.0') {
        foreach ($s in $sites) {
            $x = @('-f', $f) + $model.Args
            $a = Get-Loss $rpt.Name $s.Name $x
            $b = Get-Loss $s.Name $rpt.Name $x
            $diff = [Math]::Abs($a - $b); $count++
            if ($diff -gt $Limit) { $over++ }
            if ($diff -gt $worst) { $worst = $diff; $worstAt = "$($s.Name) ($($s.About)), $($model.Name), $f MHz" }
            $rows.Add(('{0,-12} {1,-14} {2,-9} {3,-17} {4,8:0.00} {5,8:0.00} {6,6:0.00}' -f $model.Name, $s.Name, $f, $(if ($s.About) { $s.About } else { "$($s.Ft) ft" }), $a, $b, $diff))
        }
    }
}

$text = New-Object Collections.Generic.List[string]
$text.Add("Stage G9 reciprocity check, $(Get-Date -Format 'yyyy-MM-dd HH:mm'): SPLAT!'s path loss, K4HTA (240 ft) to each site and back.")
$text.Add("Engine: $exe. Terrain: data\sdf3 (3 arc-second). Limit: $Limit dB.")
$text.Add('')
$text.Add(('{0,-12} {1,-14} {2,-9} {3,-17} {4,8} {5,8} {6,6}' -f 'Model', 'Site', 'MHz', 'Where', 'Out dB', 'Back dB', 'Diff'))
$text.AddRange($rows)
$text.Add('')
$text.Add("Pairs: $count. Largest difference: $($worst.ToString('0.00', $ci)) dB ($worstAt). Over the limit: $over.")
$text.Add($(if ($over -eq 0) { 'RECIPROCAL within the limit.' } else { 'NOT RECIPROCAL within the limit. Owner decision G19 (2026-12-05): talk-in uses the loss from the repeater''s own run, both ways (real paths are reciprocal; the models are not).' }))
if ($Out) { [IO.File]::WriteAllLines($(if ([IO.Path]::IsPathRooted($Out)) { $Out } else { Join-Path $root $Out }), $text) }
$text | Select-Object -Last 3
