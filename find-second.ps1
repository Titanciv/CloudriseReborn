# Looks for the China version of the game: in the folder somebody has chosen, or where WeGame installs games, as the server does (server/Original.cs).
# Returns nothing if it is not there.
param([string]$In = '')
function Test-Game([string]$Folder) {
    (Test-Path -LiteralPath (Join-Path $Folder 'bin64\gujianol.exe') -PathType Leaf) -and (Test-Path -LiteralPath (Join-Path $Folder 'data\_index') -PathType Leaf)
}
# WeGame keeps each game in a folder of its own, and that is the one people look for.
function Find-Below([string]$Folder) { Get-ChildItem -LiteralPath $Folder -Directory -ErrorAction SilentlyContinue | Where-Object { Test-Game $_.FullName } | Select-Object -First 1 -ExpandProperty FullName }
if ($In) {
    if (-not (Test-Path -LiteralPath $In -PathType Container)) { return }
    if (Test-Game $In) { return $In }
    return Find-Below $In
}
foreach ($drive in [IO.DriveInfo]::GetDrives() | Where-Object { $_.DriveType -eq 'Fixed' -and $_.IsReady }) {
    foreach ($place in 'WeGameApps\rail_apps','Program Files (x86)\WeGameApps\rail_apps','Program Files\WeGameApps\rail_apps') {
        $apps = Join-Path $drive.Name $place
        if ((Test-Path -LiteralPath $apps -PathType Container) -and ($found = Find-Below $apps)) { return $found }
    }
}
