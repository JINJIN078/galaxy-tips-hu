$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root 'wwwroot'
$dst = Join-Path $root 'android-app\app\src\main\assets\www'
if (Test-Path $dst) { Remove-Item $dst -Recurse -Force }
Copy-Item -Path $src -Destination $dst -Recurse -Force
Write-Output "Synced wwwroot -> $dst"
