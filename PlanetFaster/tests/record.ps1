# After reviewing a game update: writes the current method fingerprints into src\Features.cs.
param([Parameter(Mandatory)][string]$GameDir, [string]$Core = "$GameDir\BepInEx\core")
$file = "$PSScriptRoot\..\src\Features.cs"; $s = [IO.File]::ReadAllText($file)
python "$PSScriptRoot\..\..\tools\run-tests.py" $GameDir $Core PlanetFaster | Where-Object { $_ -like 'HASH *' } | ForEach-Object {
    $p = $_.Substring(5).Split('|')
    $s = [regex]::Replace($s, '(typeof\([\w.]*\b' + $p[1] + '\), "' + [regex]::Escape($p[2]) + '", ")[^"]*"', { param($m) $m.Groups[1].Value + $p[3] + '"' })
}
[IO.File]::WriteAllText($file, $s)
