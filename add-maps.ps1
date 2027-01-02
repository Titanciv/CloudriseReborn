# Makes a copy of the game that also has the maps of a later version you have installed. Both games stay as they are. See docs/03-Systems/Later-Maps.md
param(
    [string]$Client = '',      # folder of the western game, if it is not found by itself
    [string]$Target = '',      # folder of the copy, normally data\game on the drive of the game
    [string]$Second = '',      # folder of the later version, if it is not found by itself
    [switch]$Pause             # started by the launcher: the window stays open if something went wrong
)
$ErrorActionPreference = 'Stop'
# A folder of its own for the build: a running game server holds the files of the normal one.
try { $exe = & (Join-Path $PSScriptRoot 'get-server.ps1') -Output (Join-Path $PSScriptRoot 'server\bin\Pack') }
catch { Write-Host $_.Exception.Message -ForegroundColor Red; if ($Pause) { $null = Read-Host 'Press Enter to close this window' }; exit 1 }
$more = @('--add-maps')
if ($Target) { $more += $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Target) }
if ($Client) { $more += '--client', $Client }
if ($Second) { $more += '--second-client', $Second }
& $exe @more --data (Join-Path $PSScriptRoot 'data')
if ($LASTEXITCODE -eq 0) { Write-Host 'The launcher starts this copy from now on. The next start of the server takes a few minutes longer.' -ForegroundColor Green }
$code = $LASTEXITCODE
if ($Pause -and $code -ne 0) { $null = Read-Host 'Press Enter to close this window' }
exit $code
