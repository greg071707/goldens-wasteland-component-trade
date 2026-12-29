# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Loads an empty world with the mods named, once, and prints how long it took.
param($label, $mode, $names)
$world = Join-Path $PWD 'inst/Saves/T'
if (Test-Path $world) { Remove-Item -Recurse -Force $world }
$src = Get-ChildItem se_ds/Content/CustomWorlds -Directory | Where-Object Name -match 'Empty' | Select-Object -First 1
Copy-Item -Recurse $src.FullName $world
foreach ($f in 'Sandbox.sbc', 'Sandbox_config.sbc') {
  $p = Join-Path $world $f; if (-not (Test-Path $p)) { continue }
  [xml]$x = Get-Content $p; $root = $x.DocumentElement; $mods = $root.SelectSingleNode('Mods')
  if ($null -eq $mods) { $mods = $x.CreateElement('Mods'); $root.AppendChild($mods) | Out-Null }
  $mods.RemoveAll()
  foreach ($n in $names) { $mi = $x.CreateElement('ModItem'); $mi.SetAttribute('FriendlyName', $n)
    foreach ($kv in @(@('Name', $n), @('PublishedFileId', '0'), @('PublishedServiceName', 'Steam'))) { $e = $x.CreateElement($kv[0]); $e.InnerText = $kv[1]; $mi.AppendChild($e) | Out-Null }
    $mods.AppendChild($mi) | Out-Null }
  $x.Save($p)
}
"<?xml version=`"1.0`"?><MyConfigDedicated xmlns:xsd=`"http://www.w3.org/2001/XMLSchema`" xmlns:xsi=`"http://www.w3.org/2001/XMLSchema-instance`"><LoadWorld>$world</LoadWorld><IP>0.0.0.0</IP><SteamPort>8766</SteamPort><ServerPort>27016</ServerPort><ServerName>ci</ServerName><WorldName>T</WorldName><PauseGameWhenEmpty>false</PauseGameWhenEmpty><IgnoreLastSession>true</IgnoreLastSession></MyConfigDedicated>" | Set-Content -Encoding utf8 inst/SpaceEngineers-Dedicated.cfg
Get-ChildItem inst -Filter *.log | Remove-Item
$exe = Join-Path $PWD 'se_ds/DedicatedServer64/DsHarness.exe'; $out = "stdout-$label.txt"; $env:ZIPMODE = $mode
$p = Start-Process $exe -ArgumentList @('-console', '-ignorelastsession', '-path', "`"$PWD\inst`"") -WorkingDirectory (Split-Path $exe) -PassThru -RedirectStandardOutput $out
$end = (Get-Date).AddMinutes(20); $peak = 0; $done = $false
while ((Get-Date) -lt $end -and -not $p.HasExited) {
  Start-Sleep 3; $p.Refresh(); if (-not $p.HasExited) { $peak = [Math]::Max($peak, $p.PrivateMemorySize64) }
  if (Select-String -Path $out -Pattern 'HARNESS DONE' -Quiet) { $done = $true; break }
}
"RESULT $label mode=$mode mods=$($names.Count) done=$done exited=$($p.HasExited) peakMB=$([int]($peak/1MB))"
if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }; Start-Sleep 3
$log = Get-ChildItem inst -Filter *.log | Sort-Object Length -Descending | Select-Object -First 1
python -I repo/check/phases.py $label $log.FullName
Get-Content $log.FullName | Select-String 'HARNESS' | ForEach-Object { '  ' + ($_.Line -replace '^.*?HARNESS ', '') }
"  mod errors: " + @(Get-Content $log.FullName | Select-String 'MOD_ERROR|Resource not found').Count
$e = @(Get-Content $log.FullName | Select-String 'MOD_ERROR|Resource not found' | ForEach-Object { $_.Line -replace '^.*?->\s*', '' -replace '(part\d+|6633491)(\.zip|\.z)?', 'PACK' -replace 'in file:.*$', '' })
$e | Group-Object | ForEach-Object { "$($_.Name)" } | Sort-Object | Set-Content "errs-$label.txt"
"  different error lines: " + @(Get-Content "errs-$label.txt").Count
if (-not (Test-Path errs-first.txt)) { Copy-Item "errs-$label.txt" errs-first.txt }
else { $x = @(Compare-Object (Get-Content errs-first.txt) (Get-Content "errs-$label.txt")); "  error lines only in one of the two: $($x.Count)"; $x | Select-Object -First 12 | ForEach-Object { "    $($_.SideIndicator) $($_.InputObject.Substring(0, [Math]::Min(230, $_.InputObject.Length)))" } }
$e | Select-Object -First 3 | ForEach-Object { "    sample: " + $_.Substring(0, [Math]::Min(230, $_.Length)) }
if (Test-Path inst/defs.txt) {
  Move-Item -Force inst/defs.txt "defs-$label.txt"
  if (-not (Test-Path defs-first.txt)) { Copy-Item "defs-$label.txt" defs-first.txt }
  else { $d = @(Compare-Object (Get-Content defs-first.txt) (Get-Content "defs-$label.txt")); "  definitions that differ from the first run: $($d.Count)"; $d | Select-Object -First 12 | ForEach-Object { "    $($_.SideIndicator) $($_.InputObject)" } }
}
