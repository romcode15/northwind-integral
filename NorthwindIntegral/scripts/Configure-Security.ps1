[CmdletBinding()]
param([switch]$BootstrapAdmin, [switch]$DemoSeller, [switch]$DemoCustomer, [switch]$DemoReader, [switch]$Google, [switch]$Smtp)

$ErrorActionPreference = 'Stop'
$projectFile = Join-Path (Split-Path -Parent $PSScriptRoot) 'NorthwindIntegral.csproj'

function Save-Setting([string]$Key, [string]$Prompt, [switch]$Secret, [switch]$IdentityPassword) {
    while ($true) {
        try {
            if ($Secret) {
                $secureValue = Read-Host $Prompt -AsSecureString
                $settingValue = [System.Net.NetworkCredential]::new('', $secureValue).Password
            } else { $settingValue = Read-Host $Prompt }
            if ($IdentityPassword) {
                $requirements = @()
                if ($settingValue.Length -lt 12) { $requirements += 'al menos 12 caracteres' }
                if ($settingValue -cnotmatch '[A-Z]') { $requirements += 'una mayuscula (A-Z)' }
                if ($settingValue -cnotmatch '[a-z]') { $requirements += 'una minuscula (a-z)' }
                if ($settingValue -notmatch '[0-9]') { $requirements += 'un numero (0-9)' }
                if ($settingValue -notmatch '[^a-zA-Z0-9]') { $requirements += 'un simbolo' }
                if ($requirements.Count -gt 0) {
                    Write-Host ('La contrasena necesita: ' + ($requirements -join ', ') + '. Intentalo de nuevo.') -ForegroundColor Yellow
                    continue
                }
            }
            if ([string]::IsNullOrWhiteSpace($settingValue)) { throw "Falta el valor de $Key." }
            & dotnet user-secrets set $Key $settingValue --project $projectFile
            if ($LASTEXITCODE -ne 0) { throw "No se pudo guardar $Key." }
            return
        } finally { Remove-Variable settingValue, secureValue, requirements -ErrorAction SilentlyContinue }
    }
}

if (-not ($BootstrapAdmin -or $DemoSeller -or $DemoCustomer -or $DemoReader -or $Google -or $Smtp)) {
    throw 'Indica -BootstrapAdmin, -DemoSeller, -DemoCustomer, -DemoReader, -Google o -Smtp. Puedes combinarlos.'
}
foreach ($account in @(@{Enabled=$BootstrapAdmin;Section='BootstrapAdmin'}, @{Enabled=$DemoSeller;Section='DemoSeller'},
    @{Enabled=$DemoCustomer;Section='DemoCustomer'}, @{Enabled=$DemoReader;Section='DemoReader'})) {
    if ($account.Enabled) {
        Save-Setting "$($account.Section):Email" "Correo de $($account.Section)"
        Save-Setting "$($account.Section):Password" 'Contrasena (minimo 12 caracteres, mayuscula, minuscula, numero y simbolo)' -Secret -IdentityPassword
    }
}
if ($Google) {
    Write-Host 'URI local autorizada: https://localhost:7093/signin-google'
    Save-Setting 'Authentication:Google:ClientId' 'Client ID de Google Cloud'
    Save-Setting 'Authentication:Google:ClientSecret' 'Client Secret de Google Cloud' -Secret
}
if ($Smtp) {
    Save-Setting 'Email:SmtpHost' 'Servidor SMTP (por ejemplo smtp.gmail.com)'
    Save-Setting 'Email:SmtpPort' 'Puerto SMTP (587 STARTTLS o 465 TLS)'
    Save-Setting 'Email:Username' 'Usuario SMTP'
    Save-Setting 'Email:Password' 'Contrasena SMTP / clave de aplicacion' -Secret
    Save-Setting 'Email:FromAddress' 'Correo del remitente autorizado'
    Save-Setting 'Email:NotificationRecipient' 'Buzon destinatario de las notificaciones de pedidos'
    & dotnet user-secrets set 'Email:Enabled' 'true' --project $projectFile
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo activar SMTP.' }
}
Write-Host 'Configuracion guardada fuera del repositorio. Reinicia la aplicacion para cargarla.'
if ($BootstrapAdmin -or $DemoSeller -or $DemoCustomer -or $DemoReader) { Write-Host 'Ejecuta scripts\Initialize-Security.ps1 para crear las cuentas del laboratorio.' }
