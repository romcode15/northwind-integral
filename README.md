# Northwind Integral

Aplicación web para administrar el catálogo, las ventas y la organización de Northwind. Desarrollada con **ASP.NET Core MVC, .NET 10, Entity Framework Core y PostgreSQL**, conserva el modelo comercial mediante Database First e incorpora gestión de cuentas, autenticación multifactor, acceso con Google y notificaciones por correo.

## Funcionalidades

- **Gestión comercial:** doce módulos CRUD con validaciones, relaciones legibles, indicadores y paginación de cinco registros por página.
- **Experiencia por perfil:** navegación, panel y botones adaptados a Administrador, Vendedor, Cliente y Consulta. El catálogo de Cliente incorpora búsqueda y filtros por categoría.
- **Análisis de datos:** cincuenta consultas y reportes en una sección independiente del catálogo, con filtros, agrupaciones, proyecciones y relaciones entre entidades.
- **Identidad y permisos:** registro, confirmación de correo, recuperación de contraseña y autorización por roles.
- **Autenticación multifactor:** vinculación mediante QR, códigos TOTP y códigos de recuperación de un solo uso.
- **Acceso con Google:** asociación de la identidad externa con una cuenta local, conservando los requisitos de confirmación y MFA.
- **Notificaciones:** correos HTML de confirmación y de registro de pedidos, con cola persistente, reintentos y consulta administrativa de estados.

## Tecnologías

| Componente | Implementación |
|---|---|
| Aplicación | ASP.NET Core MVC y Razor Pages sobre .NET 10 |
| Persistencia | Entity Framework Core 10 y Npgsql 10.0.3 |
| Cuentas y acceso externo | ASP.NET Core Identity y Authentication.Google 10.0.16 |
| Correo | MailKit 5.0.0 y plantillas HTML independientes |
| Autenticador | Proveedor TOTP de Identity y QRCoder 1.9.0 |
| Interfaz | Bootstrap, Razor y JavaScript |
| Verificación | Scripts PowerShell, Python y consultas SQL |

Las versiones utilizadas están fijadas en [`NorthwindIntegral.csproj`](NorthwindIntegral/NorthwindIntegral.csproj) y en el [manifiesto de herramientas locales](NorthwindIntegral/.config/dotnet-tools.json).

## Requisitos

- SDK de .NET 10.
- PostgreSQL; el entorno de desarrollo utiliza PostgreSQL 18.
- `psql` y `pg_restore`, o pgAdmin para restaurar la base.
- Acceso a NuGet para restaurar paquetes y herramientas.
- Python 3, únicamente para ejecutar los verificadores funcionales.

Los scripts de configuración de los ejemplos utilizan PowerShell. Google y SMTP son integraciones opcionales para el arranque local; requieren sus propias credenciales para realizar las operaciones externas.

## Instalación y ejecución

### 1. Descargar el proyecto

```powershell
git clone https://github.com/romcode15/northwind-integral.git
cd northwind-integral
```

### 2. Preparar la base de datos

Para una instalación nueva, crear una base vacía y restaurar el respaldo incluido:

```powershell
psql -h localhost -U postgres -d postgres -W -v ON_ERROR_STOP=1 -c "CREATE DATABASE northwind_integral;"
pg_restore -h localhost -U postgres -W --no-owner --no-privileges --exit-on-error -d northwind_integral .\Northwind_Postgres.backup
```

En pgAdmin, el procedimiento equivalente es crear `northwind_integral`, abrir **Restore** sobre esa base y seleccionar `Northwind_Postgres.backup`.

Si Northwind ya está restaurada, utilizar esa base al configurar la conexión. [`Northwind_Postgres.sql`](Northwind_Postgres.sql) es una alternativa al respaldo: elimina y recrea las tablas comerciales conocidas, por lo que debe reservarse para una instalación nueva. No es necesario ejecutar ambos recursos.

### 3. Configurar la conexión y la cuenta inicial

```powershell
cd .\NorthwindIntegral
dotnet tool restore
dotnet restore
.\scripts\Initialize-Northwind.ps1
.\scripts\Configure-Security.ps1 -BootstrapAdmin
.\scripts\Initialize-Security.ps1
```

`Initialize-Northwind.ps1` solicita la contraseña de PostgreSQL con entrada oculta, guarda `ConnectionStrings:NorthwindDb` en User Secrets y compila el proyecto. Sus valores predeterminados son `localhost`, puerto `5432`, base `northwind_integral` y usuario `postgres`. Para utilizar otros valores:

```powershell
.\scripts\Initialize-Northwind.ps1 -Server localhost -Port 5432 -Database northwind_integral -Username postgres
```

`Configure-Security.ps1 -BootstrapAdmin` solicita las credenciales del administrador de desarrollo. La contraseña requiere un mínimo de doce caracteres, mayúscula, minúscula, número y símbolo. No existen credenciales predeterminadas.

`Initialize-Security.ps1` aplica las migraciones de Identity y de notificaciones, crea los roles y provisiona las cuentas configuradas en **Development**. Es repetible y no restablece contraseñas de cuentas existentes. La cuenta inicial queda confirmada para permitir el acceso local antes de configurar SMTP.

### 4. Iniciar la aplicación

```powershell
dotnet dev-certs https --trust
dotnet run --launch-profile https
```

Abrir **https://localhost:7093** e ingresar con la cuenta inicial. El perfil también expone `http://localhost:5110`. Detener la aplicación con `Ctrl+C`.

Las credenciales se guardan fuera del repositorio. User Secrets es una herramienta de desarrollo y no cifra los valores. Las mismas claves pueden configurarse mediante variables de entorno, sustituyendo `:` por `__`, por ejemplo `ConnectionStrings__NorthwindDb`.

## Módulos comerciales

| Área | Módulos |
|---|---|
| Catálogo | Productos y Categorías |
| Ventas | Clientes, Pedidos y Detalles de pedidos |
| Proveedores y envíos | Proveedores y Transportistas |
| Equipo y territorios | Empleados, Asignaciones de territorios, Territorios, Regiones y Estados de EE. UU. |
| Análisis | Consultas avanzadas, disponibles para Administrador, Vendedor y Consulta |
| Administración | Usuarios y perfiles, matriz de permisos y notificaciones |

Los módulos incluyen listado, consulta de detalle, creación, edición y eliminación. Las relaciones se presentan con nombres descriptivos y se impide eliminar registros con dependencias. Detalles de pedidos y Asignaciones de territorios conservan sus claves compuestas; los cambios de asociación se realizan de forma transaccional.

## Acceso y autorización

| Cuenta o rol | Permisos |
|---|---|
| Sin sesión | Páginas públicas de cuenta y recursos estáticos |
| Cliente | Consulta de productos y categorías, sin acceso a datos comerciales internos |
| Consulta | Lectura de catálogo, ventas, proveedores, transportistas y análisis |
| Vendedor | Consulta comercial; creación y edición de productos, categorías, clientes, pedidos y detalles |
| Administrador | Gestión completa, eliminaciones, usuarios, perfiles, equipo, territorios y notificaciones |

Las cuentas registradas con contraseña o Google deben confirmar su correo y reciben únicamente el perfil **Cliente**. Los usuarios existentes sin roles también reciben ese perfil al ejecutar la inicialización. Los usuarios de aplicación son cuentas Identity: no se vinculan automáticamente con los registros comerciales de clientes o empleados.

**Usuarios y perfiles** permite al administrador reemplazar el perfil de otra cuenta. Se retiran los roles anteriores, se invalida la sesión en su siguiente solicitud y se mantiene la protección del último administrador. Un administrador no puede cambiar su propio perfil. La matriz visible se obtiene de la misma definición que utilizan las políticas del servidor y los botones.

Los permisos se aplican tanto a GET como a POST. Ocultar opciones de navegación no sustituye la autorización de las rutas. `Security/ModulePermissions.cs` contiene la matriz central y `Security/PermissionSessionValidator.cs` comprueba la versión de permisos de cada sesión. Esta verificación añade una consulta por solicitud autenticada y permite retirar permisos sin interrumpir la configuración de MFA.

Para preparar cuentas de desarrollo de los demás perfiles:

```powershell
.\scripts\Configure-Security.ps1 -DemoSeller -DemoCustomer -DemoReader
.\scripts\Initialize-Security.ps1
```

### Autenticación multifactor

Desde **Mi cuenta → Autenticación multifactor**, vincular una aplicación como Google Authenticator o Microsoft Authenticator mediante el QR y verificar un código de seis dígitos. La imagen se genera localmente. Guardar los códigos de recuperación en un lugar privado; cada código se utiliza una sola vez.

En un nuevo acceso se solicita el segundo factor, salvo que el dispositivo ya se haya marcado como confiable. Mantener sincronizada la hora del equipo y del teléfono. Google Authenticator funciona independientemente del inicio de sesión con Google.

### Inicio de sesión con Google

1. Crear un cliente OAuth de tipo **Aplicación web** en Google Auth Platform.
2. Configurar la información de la aplicación y el público; en modo de prueba, añadir las cuentas autorizadas cuando corresponda.
3. Registrar exactamente `https://localhost:7093/signin-google` como URI de retorno.
4. Guardar el Client ID y el Client Secret mediante el script y reiniciar la aplicación:

```powershell
.\scripts\Configure-Security.ps1 -Google
dotnet run --launch-profile https
```

El botón **Continuar con Google** aparece cuando existen ambas credenciales. El flujo debe comenzar desde ese botón: `/signin-google` es el retorno del proveedor. Identity persiste la asociación en `AspNetUserLogins` y conserva el MFA local si está activado. Para vincular una cuenta local existente, iniciar sesión y utilizar **Mi cuenta → Cuentas externas**.

## Correo y notificaciones

Configurar un servidor SMTP y reiniciar la aplicación:

```powershell
.\scripts\Configure-Security.ps1 -Smtp
dotnet run --launch-profile https
```

El script solicita servidor, puerto, credenciales, remitente autorizado y buzón de notificaciones de pedidos. El transporte utiliza STARTTLS en el puerto `587` o TLS desde la conexión en el `465`. Con Gmail, utilizar una contraseña de aplicación cuando la configuración de la cuenta lo permita.

Al registrar un pedido, su cabecera y el evento de notificación se guardan en la misma transacción de PostgreSQL. Un servicio en segundo plano envía el correo HTML y registra `Pending`, `Failed` o `Sent`. Los fallos SMTP conservan el pedido y se reintentan con espera exponencial. El administrador puede consultar y reactivar mensajes fallidos desde **Notificaciones**.

El destinatario comercial se configura con `Email:NotificationRecipient`, porque el modelo Northwind original no contiene correo del cliente. La notificación describe la cabecera registrada; los productos e importes se gestionan en Detalles de pedidos. La confirmación de cuentas utiliza una plantilla propia y se envía al correo de cada usuario.

La clave de operación y el índice único del evento evitan duplicar el pedido por reenvío del formulario. Las reservas coordinan el procesamiento de la cola, pero SMTP no garantiza entrega exactamente una vez si se produce un fallo después de aceptar el mensaje y antes de registrar su estado.

## Estructura del proyecto

```text
NorthwindIntegral/
  .config/               Herramientas locales de .NET
  Areas/Identity/        Páginas de cuenta, acceso externo y MFA
  CodeTemplates/EFCore/  Plantillas de ingeniería inversa
  Controllers/          Gestión comercial, permisos y notificaciones
  Data/                 Contextos, relaciones y migraciones delimitadas
  EmailTemplates/       Plantillas HTML de pedidos y confirmación
  Models/               Entidades, validaciones y modelos de reportes
  Security/             Matriz de permisos, sesiones, roles e inicialización
  Services/             Renderizado, cola y transporte SMTP
  TagHelpers/           Visibilidad de acciones según la matriz de permisos
  Views/                Vistas MVC y diseños de cuenta y panel
  scripts/              Configuración y verificadores funcionales
  wwwroot/              Estilos, scripts y dependencias de interfaz
database/               Consultas de verificación de datos y seguridad
Northwind_Postgres.*     Recursos de instalación de la base comercial
```

`NorthwindContext` conserva el modelo Database First. `ApplicationIdentityContext` administra las cuentas y `NotificationContext` administra la cola, con historiales de migraciones separados. No es necesario regenerar los modelos para ejecutar el proyecto ni aplicar migraciones al contexto comercial.

## Verificación

Desde `NorthwindIntegral`:

```powershell
dotnet build
python -X utf8 .\scripts\Verify-Security.py
python -X utf8 .\scripts\Verify-Authorization.py
```

El verificador crea una base PostgreSQL temporal con prefijo `nw_security_`, restaura Northwind y elimina únicamente esa base al finalizar. Requiere permiso local para crear bases y las herramientas PostgreSQL disponibles; también busca la instalación habitual de PostgreSQL 18 en Windows.

Las pruebas utilizan cuentas efímeras y un receptor SMTP de loopback. Comprueban confirmación, permisos, bloqueo temporal, MFA, recuperación, notificaciones, reintentos, concurrencia y regresión CRUD. El segundo verificador comprueba los cuatro perfiles, los botones, los accesos directos GET/POST, las consultas y la retirada de permisos con una sesión iniciada. Sus resultados se generan en `artifacts/security-verification.json` y `artifacts/authorization-verification.json`, excluidos de Git. La autorización real de Google y la entrega a un buzón externo se comprueban manualmente.

El verificador independiente `Verify-Modules.py` necesita una sesión de Administrador para comprobar los doce CRUD completos. Los permisos de Vendedor ya no incluyen eliminaciones ni administración de equipo o referencias.

## Preparar publicación local en IIS

Desde `NorthwindIntegral`, generar los archivos de publicación:

```powershell
.\scripts\Publish-Application.ps1
```

El script ejecuta `dotnet publish --configuration Release` y verifica el ensamblado, `web.config` y las plantillas de correo. El resultado se guarda en `artifacts/iis-publish`, fuera de Git.

Para ejecutarlo en IIS se requiere habilitar IIS en Windows e instalar el Hosting Bundle compatible con .NET 10. Crear un sitio con una carpeta física de publicación y un Application Pool dedicado en **No Managed Code**. Configurar HTTPS y conceder a la identidad del sitio los permisos de lectura necesarios; preparar también la persistencia de Data Protection para conservar las claves de cookies y confirmación entre reinicios.

Para mantener `https://localhost:7093` en el laboratorio, configurar enlaces HTTPS de loopback para `127.0.0.1` y `::1`, ambos con puerto `7093`, nombre de host `localhost` y un certificado local válido para ese nombre. El enlace IPv6 debe conservar el mismo puerto que el IPv4; un enlace dejado en `443` no atiende las solicitudes a `7093`. Verificar la dirección en el navegador después de guardar ambos enlaces.

Configurar `ConnectionStrings__NorthwindDb` para el proceso de IIS mediante una configuración externa con acceso limitado. User Secrets no se publica ni se carga automáticamente en Production. Las cuentas de prueba se provisionan antes, desde Development: la publicación no crea administradores predeterminados. Si cambia la dirección del sitio, actualizar la URI de retorno autorizada de Google y comprobar las direcciones de los enlaces de correo.

Para un IIS local con el grupo `NorthwindIntegral`, el siguiente script transfiere desde User Secrets únicamente la conexión, Google y SMTP a las variables de entorno de ese grupo. Ejecutarlo en PowerShell **como administrador, con el mismo usuario que configuró los secretos**, desde `NorthwindIntegral`:

```powershell
.\scripts\Configure-IisEnvironment.ps1 -ValidateOnly
.\scripts\Configure-IisEnvironment.ps1
```

La primera orden valida los ajustes sin modificar IIS. La segunda activa `Production`, configura la carga del perfil para persistir las claves de Data Protection y recicla el grupo. No copia las contraseñas de las cuentas de aprovisionamiento ni muestra valores secretos. Los valores se guardan en la configuración de IIS con acceso administrativo, fuera de los archivos publicados y de Git; el script no los cifra. Se puede volver a ejecutar tras actualizar Google, SMTP o la conexión. Admite `-ApplicationPool` y `-HttpsPort` para otra configuración local. Las variables por grupo están documentadas por [Microsoft](https://learn.microsoft.com/en-us/iis/configuration/system.applicationhost/applicationpools/add/environmentvariables/).

La validación de IIS debe realizarse con `dotnet run` detenido y repetir inicio y cierre de sesión, navegación, datos y restricciones de los cuatro perfiles. Generar una carpeta de publicación no acredita por sí solo que el sitio funcione en IIS. Consultar la [guía oficial de publicación de ASP.NET Core en IIS](https://learn.microsoft.com/en-us/aspnet/core/tutorials/publish-to-iis?view=aspnetcore-10.0).

[`database/verify_northwind.sql`](database/verify_northwind.sql) permite revisar cantidades, relaciones y claves comerciales. [`database/verify_security.sql`](database/verify_security.sql) consulta estados de Identity, asociaciones externas, roles y notificaciones sin seleccionar secretos.

## Base de referencia

La base comercial deriva de [`pthom/northwind_psql`](https://github.com/pthom/northwind_psql). Los recursos incluidos utilizan las doce tablas de esta implementación y columnas IDENTITY.
