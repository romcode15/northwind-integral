[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [ValidateNotNullOrEmpty()][string]$ApplicationPool = 'NorthwindIntegral',
    [ValidateRange(1, 65535)][int]$HttpsPort = 7093,
    [switch]$ValidateOnly
)

$ErrorActionPreference = 'Stop'
$projectFolder = Split-Path -Parent $PSScriptRoot
$serverManager = $null
$runtimeSettings = @{}
$localSettings = @{}

try {
    [xml]$project = Get-Content -LiteralPath (Join-Path $projectFolder 'NorthwindIntegral.csproj') -Raw
    $secretsId = [string]$project.Project.PropertyGroup.UserSecretsId
    if ([string]::IsNullOrWhiteSpace($secretsId)) { throw 'Falta UserSecretsId en el proyecto.' }
    $secretsFile = Join-Path $env:APPDATA ('Microsoft\UserSecrets\' + $secretsId + '\secrets.json')
    if (-not (Test-Path -LiteralPath $secretsFile)) {
        throw 'No se encontro User Secrets. Ejecuta el script con el usuario que configuro el proyecto.'
    }
    try {
        $secretsObject = Get-Content -LiteralPath $secretsFile -Raw | ConvertFrom-Json
    } catch { throw 'No se pudo leer el archivo local de User Secrets.' }
    foreach ($property in $secretsObject.PSObject.Properties) {
        $localSettings[$property.Name] = [string]$property.Value
    }

    # Only runtime settings belong in IIS. Never transfer account provisioning passwords.
    $allowedKeys = @(
        'ConnectionStrings:NorthwindDb', 'ConnectionStrings:NorthwindIdentity',
        'Authentication:Google:ClientId', 'Authentication:Google:ClientSecret',
        'Email:Enabled', 'Email:SmtpHost', 'Email:SmtpPort', 'Email:Username',
        'Email:Password', 'Email:FromAddress', 'Email:FromName',
        'Email:NotificationRecipient', 'Email:PollSeconds', 'Email:RetrySeconds', 'Email:MaxAttempts'
    )
    if ([string]::IsNullOrWhiteSpace($localSettings['ConnectionStrings:NorthwindDb'])) {
        throw 'Falta ConnectionStrings:NorthwindDb en User Secrets.'
    }
    $hasGoogleId = -not [string]::IsNullOrWhiteSpace($localSettings['Authentication:Google:ClientId'])
    $hasGoogleSecret = -not [string]::IsNullOrWhiteSpace($localSettings['Authentication:Google:ClientSecret'])
    if ($hasGoogleId -ne $hasGoogleSecret) { throw 'La configuracion de Google esta incompleta.' }
    $emailEnabled = $false
    if ($localSettings.ContainsKey('Email:Enabled') -and
        -not [bool]::TryParse($localSettings['Email:Enabled'], [ref]$emailEnabled)) {
        throw 'Email:Enabled debe ser true o false.'
    }
    if ($emailEnabled) {
        foreach ($requiredKey in @('Email:SmtpHost', 'Email:Username', 'Email:Password',
            'Email:FromAddress', 'Email:NotificationRecipient')) {
            if ([string]::IsNullOrWhiteSpace($localSettings[$requiredKey])) {
                throw "Falta $requiredKey para habilitar el correo en IIS."
            }
        }
        if ($localSettings.ContainsKey('Email:SmtpPort') -and
            $localSettings['Email:SmtpPort'] -notin @('465', '587')) {
            throw 'El correo en IIS requiere el puerto 465 o 587 con TLS.'
        }
    }
    foreach ($key in $allowedKeys) {
        if (-not [string]::IsNullOrWhiteSpace($localSettings[$key])) {
            $runtimeSettings[$key.Replace(':', '__')] = $localSettings[$key]
        }
    }
    $runtimeSettings['ASPNETCORE_ENVIRONMENT'] = 'Production'
    $runtimeSettings['DOTNET_ENVIRONMENT'] = 'Production'
    $runtimeSettings['ASPNETCORE_HTTPS_PORT'] = [string]$HttpsPort
    $runtimeSettings['Email__AllowUnencryptedLocalhost'] = 'false'
    if ($ValidateOnly) {
        Write-Host "Validacion correcta: $($runtimeSettings.Count) ajustes de ejecucion. No se modifico IIS."
        Write-Host "Google configurado: $hasGoogleId. Correo habilitado: $emailEnabled."
        return
    }

    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Abre PowerShell como administrador con el mismo usuario y ejecuta este script.'
    }
    $administrationLibrary = Join-Path $env:windir 'System32\inetsrv\Microsoft.Web.Administration.dll'
    if (-not (Test-Path -LiteralPath $administrationLibrary)) {
        throw 'Instala IIS y su consola de administracion antes de continuar.'
    }
    Add-Type -Path $administrationLibrary
    $serverManager = [Microsoft.Web.Administration.ServerManager]::new()
    $pool = $serverManager.ApplicationPools[$ApplicationPool]
    if ($null -eq $pool) { throw "No existe el grupo de aplicaciones $ApplicationPool." }
    if (-not [string]::IsNullOrEmpty($pool.ManagedRuntimeVersion)) {
        throw 'El grupo de aplicaciones debe usar Sin codigo administrado.'
    }
    if (-not $PSCmdlet.ShouldProcess($ApplicationPool, 'Configurar variables de ejecucion y reciclar el grupo de IIS')) {
        return
    }

    $variables = $pool.GetCollection('environmentVariables')
    foreach ($key in $allowedKeys) {
        $environmentName = $key.Replace(':', '__')
        if (-not $runtimeSettings.ContainsKey($environmentName)) {
            $stale = @($variables | Where-Object { $_.GetAttributeValue('name') -eq $environmentName })
            foreach ($entry in $stale) { $null = $variables.Remove($entry) }
        }
    }
    foreach ($environmentName in $runtimeSettings.Keys) {
        $entry = $variables | Where-Object { $_.GetAttributeValue('name') -eq $environmentName } | Select-Object -First 1
        if ($null -eq $entry) {
            $entry = $variables.CreateElement('add')
            $null = $entry.SetAttributeValue('name', $environmentName)
            $null = $entry.SetAttributeValue('value', $runtimeSettings[$environmentName])
            $null = $variables.Add($entry)
        } else {
            $null = $entry.SetAttributeValue('value', $runtimeSettings[$environmentName])
        }
    }
    # A persistent profile allows ASP.NET Core to persist its Data Protection keys.
    $pool.ProcessModel.LoadUserProfile = $true
    $null = $pool.ProcessModel.SetAttributeValue('setProfileEnvironment', $true)
    try { $null = $serverManager.CommitChanges() }
    catch { throw 'No se pudo guardar la configuracion de IIS. Revisa los permisos administrativos.' }
    Write-Host "Configuracion guardada para $ApplicationPool en IIS, fuera del repositorio."
    if ($pool.State -eq [Microsoft.Web.Administration.ObjectState]::Started) {
        try { $null = $pool.Recycle() }
        catch { throw 'La configuracion se guardo. Recicla manualmente el grupo desde el Administrador de IIS.' }
        Write-Host 'Grupo de aplicaciones reciclado.'
    } else {
        Write-Host 'Inicia el grupo de aplicaciones desde el Administrador de IIS.'
    }
    Write-Host "Google configurado: $hasGoogleId. Correo habilitado: $emailEnabled."
    Write-Host "Abre https://localhost:$HttpsPort/ con dotnet run detenido."
} finally {
    if ($null -ne $serverManager) { $serverManager.Dispose() }
    $runtimeSettings.Clear()
    $localSettings.Clear()
    Remove-Variable secretsObject, property, entry, project -ErrorAction SilentlyContinue
}
