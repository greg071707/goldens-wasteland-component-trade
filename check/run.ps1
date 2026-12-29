param($label, $wait)
$exe = Join-Path $PWD 'se_ds/DedicatedServer64/DsHarness.exe'; $out = "stdout-$label.txt"
Get-ChildItem inst -Filter *.log | Remove-Item
$p = Start-Process $exe -ArgumentList @('-console', '-ignorelastsession', '-path', "`"$PWD\inst`"") -WorkingDirectory (Split-Path $exe) -PassThru -RedirectStandardOutput $out
$end = (Get-Date).AddMinutes(5); $hit = $false
while ((Get-Date) -lt $end -and -not $p.HasExited) { Start-Sleep 3; if (Select-String -Path $out -Pattern $wait -Quiet) { $hit = $true; Start-Sleep 5; break } }
"RESULT $label reached=$hit exited=$($p.HasExited)"
if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }; Start-Sleep 3
Get-ChildItem inst -Filter *.log | Get-Content | Select-String 'HARNESS|ERROR Entity|No definition found|Exceptions? |Exception:|Entities Load|LoadEntities End|ShowLoadingError|may be corrupted|restart the game|Game ready|List of used mods|No storage' | Select-Object -First 60 | ForEach-Object { $_.Line }
