param($world, $ids)
foreach ($f in 'Sandbox.sbc', 'Sandbox_config.sbc') {
  $p = Join-Path $world $f; if (-not (Test-Path $p)) { continue }
  [xml]$x = Get-Content $p; $root = $x.DocumentElement; $mods = $root.SelectSingleNode('Mods')
  if ($null -eq $mods) { $mods = $x.CreateElement('Mods'); $root.AppendChild($mods) | Out-Null }
  $mods.RemoveAll()
  foreach ($i in $ids) { $mi = $x.CreateElement('ModItem'); $mi.SetAttribute('FriendlyName', "m$i")
    foreach ($kv in @(@('Name', "m$i"), @('PublishedFileId', '0'), @('PublishedServiceName', 'Steam'))) { $e = $x.CreateElement($kv[0]); $e.InnerText = $kv[1]; $mi.AppendChild($e) | Out-Null }
    $mods.AppendChild($mi) | Out-Null }
  $x.Save($p)
}
