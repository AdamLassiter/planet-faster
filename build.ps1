# Builds the mod and runs its tests. -Install also copies it into the game (close the game first).
param([string]$GameDir = 'F:\SteamLibrary\steamapps\common\The Planet Crafter', [string]$Core = "$GameDir\BepInEx\core", [switch]$Install)
$ErrorActionPreference = 'Stop'
$dotnet = "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = 'dotnet' }
foreach ($p in 'PlanetFaster.csproj', 'tests\PlanetFaster.Tests.csproj') {
    & $dotnet build "$PSScriptRoot\$p" -c Release -v q -nologo "-p:GameDir=$GameDir" "-p:BepInExCore=$Core"
    if ($LASTEXITCODE) { throw "build failed: $p" }
}
python "$PSScriptRoot\tests\run.py" $GameDir $Core
if ($LASTEXITCODE) { throw 'tests failed' }
if ($Install) {
    New-Item -ItemType Directory -Force "$GameDir\BepInEx\plugins" | Out-Null
    Copy-Item "$PSScriptRoot\bin\Release\net472\PlanetFaster.dll" "$GameDir\BepInEx\plugins\" -Force
    'Installed.'
}
