# Builds the mods and runs their tests. -Mod picks one. -Install also copies them into the game (close the game first).
param([string[]]$Mod = @('PlanetFaster', 'LockedMoon'), [string]$GameDir = 'F:\SteamLibrary\steamapps\common\The Planet Crafter', [string]$Core = "$GameDir\BepInEx\core", [switch]$Install)
$ErrorActionPreference = 'Stop'
$dotnet = "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = 'dotnet' }
foreach ($m in $Mod) {
    foreach ($p in "$m\$m.csproj", "$m\tests\$m.Tests.csproj") {
        & $dotnet build "$PSScriptRoot\$p" -c Release -v q -nologo "-p:GameDir=$GameDir" "-p:BepInExCore=$Core"
        if ($LASTEXITCODE) { throw "build failed: $p" }
    }
    python "$PSScriptRoot\tools\run-tests.py" $GameDir $Core $m
    if ($LASTEXITCODE) { throw "tests failed: $m" }
}
if ($Install) {
    New-Item -ItemType Directory -Force "$GameDir\BepInEx\plugins" | Out-Null
    foreach ($m in $Mod) { Copy-Item "$PSScriptRoot\$m\bin\Release\net472\$m.dll" "$GameDir\BepInEx\plugins\" -Force; "Installed $m." }
}
