[CmdletBinding()]
param(
    [string]$Database = 'northwind_integral',
    [string]$Server = 'localhost',
    [int]$Port = 5432,
    [string]$Username = 'postgres'
)

$ErrorActionPreference = 'Stop'
$projectFolder = Split-Path -Parent $PSScriptRoot
$previousLocation = Get-Location
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT

try {
    Set-Location -LiteralPath $projectFolder
    $generateModels = -not (Test-Path -LiteralPath 'Data\NorthwindContext.cs')

    Write-Host "Database First: $Server`:$Port / $Database / $Username"
    $databasePassword = Read-Host 'Contrasena de PostgreSQL (entrada oculta)' -AsSecureString
    $connectionBuilder = [System.Data.Common.DbConnectionStringBuilder]::new()
    $connectionBuilder['Host'] = $Server
    $connectionBuilder['Port'] = $Port
    $connectionBuilder['Database'] = $Database
    $connectionBuilder['Username'] = $Username
    $connectionBuilder['Password'] = [System.Net.NetworkCredential]::new('', $databasePassword).Password
    $connectionBuilder['Timeout'] = 10

    try {
        & dotnet user-secrets set 'ConnectionStrings:NorthwindDb' $connectionBuilder.ConnectionString
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo guardar la conexion local.' }
    }
    finally {
        $connectionBuilder.Clear()
        Remove-Variable databasePassword, connectionBuilder -ErrorAction SilentlyContinue
    }

    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    if ($generateModels) {
        & dotnet ef dbcontext scaffold 'Name=ConnectionStrings:NorthwindDb' Npgsql.EntityFrameworkCore.PostgreSQL --schema public --output-dir Models --context-dir Data --context NorthwindContext --no-onconfiguring
        if ($LASTEXITCODE -ne 0) {
            throw 'Fallo Database First. Comprobar servidor, base de datos, usuario y contrasena.'
        }
    } else {
        Write-Host 'Se usan los modelos Database First incluidos en el repositorio.'
    }

    & dotnet build
    if ($LASTEXITCODE -ne 0) { throw 'Revisar los errores de compilacion de los modelos.' }

    $entityNames = @('Category', 'Customer', 'Employee', 'EmployeeTerritory', 'Order', 'OrderDetail', 'Product', 'Region', 'Shipper', 'Supplier', 'Territory', 'UsState')
    foreach ($entityName in $entityNames) {
        if (-not (Test-Path -LiteralPath (Join-Path 'Models' ($entityName + '.cs')))) {
            throw "Falta el modelo $entityName. Revisar Database First."
        }
    }
    Write-Host "Entidades disponibles: $($entityNames.Count)"
    Write-Host 'Contexto: Data\NorthwindContext.cs'
    Write-Host 'Conexion local configurada y proyecto compilado correctamente.'

}
finally {
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    Set-Location -LiteralPath $previousLocation.Path
}
