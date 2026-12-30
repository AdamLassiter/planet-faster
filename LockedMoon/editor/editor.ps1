# Opens the map editor. The first time it also copies the look of the game's models to this computer (needs Python).
param([string]$GameDir = 'F:\SteamLibrary\steamapps\common\The Planet Crafter', [string]$Unity, [switch]$Models, [switch]$NoOpen)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$dotnet = "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = 'dotnet' }
& $dotnet build "$here\shape\LockedMoon.Shape.csproj" -c Release -v q -nologo -o "$here\shape\bin\out"
if ($LASTEXITCODE) { throw 'The shape of the moon does not build.' }
New-Item -ItemType Directory -Force "$here\Assets\Plugins" | Out-Null
Copy-Item "$here\shape\bin\out\LockedMoon.Shape.dll" "$here\Assets\Plugins\" -Force
if ($Models -or -not (Test-Path "$here\Assets\Game~\rocks.txt")) {
    if (-not (Test-Path "$here\.venv\Scripts\python.exe")) { python -m venv "$here\.venv"; & "$here\.venv\Scripts\python.exe" -m pip install --quiet UnityPy numpy }
    & "$here\.venv\Scripts\python.exe" "$here\tools\export-models.py" $GameDir "$here\Assets\Game~"
    if ($LASTEXITCODE) { throw 'The models could not be copied.' }
}
if (-not $Unity) {
    $found = Get-ChildItem 'C:\Program Files\Unity\Hub\Editor' -Directory | Where-Object { $_.Name -like '6000.3.*' -and (Test-Path "$($_.FullName)\Editor\Unity.exe") } | Sort-Object { [int](($_.Name -split '[.fabp]')[2]) } | Select-Object -Last 1
    if (-not $found) { throw 'No Unity 6000.3 found. Install one with Unity Hub, or name it with -Unity.' }
    $Unity = "$($found.FullName)\Editor\Unity.exe"
}
if ($NoOpen) { $Unity } else { Start-Process $Unity -ArgumentList '-projectPath', "`"$here`""; 'Unity is starting. Then: Locked Moon > Open window > Load the moon.' }
