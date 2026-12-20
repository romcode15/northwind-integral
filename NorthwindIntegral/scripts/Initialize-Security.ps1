[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$projectFolder = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $projectFolder
try {
    & dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron restaurar las herramientas.' }
    & dotnet build
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar el proyecto.' }
    # Only the Identity and notification contexts own migrations. Business tables remain Database First.
    & dotnet run --no-build --launch-profile https -- --initialize-database
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo inicializar Identity y la cola de correo.' }
    Write-Host 'Identity, roles y cola de notificaciones preparados. Las tablas comerciales se han conservado.'
} finally { Pop-Location }
