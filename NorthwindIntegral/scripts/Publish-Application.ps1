[CmdletBinding()]
param([string]$OutputDirectory = '')

$ErrorActionPreference = 'Stop'
$projectFolder = Split-Path -Parent $PSScriptRoot
$repositoryFolder = Split-Path -Parent $projectFolder
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $repositoryFolder 'artifacts\iis-publish'
}
$publishFolder = [IO.Path]::GetFullPath($OutputDirectory)
$projectFile = Join-Path $projectFolder 'NorthwindIntegral.csproj'

& dotnet publish $projectFile --configuration Release --output $publishFolder --nologo
if ($LASTEXITCODE -ne 0) { throw 'No se pudo publicar la aplicacion.' }
foreach ($requiredFile in @('NorthwindIntegral.dll', 'NorthwindIntegral.runtimeconfig.json', 'web.config',
    'EmailTemplates\OrderCreated.html', 'EmailTemplates\IdentityMessage.html')) {
    if (-not (Test-Path -LiteralPath (Join-Path $publishFolder $requiredFile))) {
        throw "Falta un archivo necesario para IIS: $requiredFile"
    }
}
Write-Host "Publicacion preparada: $publishFolder"
Write-Host 'En IIS, utiliza esta carpeta como ruta fisica y un Application Pool dedicado con No Managed Code.'
Write-Host 'Configura ConnectionStrings__NorthwindDb para la identidad del sitio. User Secrets no se publica.'
Write-Host 'Utiliza HTTPS y comprueba los cuatro perfiles sin mantener dotnet run abierto.'
