# Northwind Integral

Aplicación web de administración de Northwind desarrollada con **ASP.NET Core MVC
(.NET 10), Entity Framework Core 10 y PostgreSQL**, mediante Database First.
Incluye CRUD para las doce tablas, validaciones, relaciones legibles, indicadores
de registros y paginación del servidor con cinco filas por página.

Repositorio: [romcode15/northwind-integral](https://github.com/romcode15/northwind-integral).

## Requisitos

- .NET SDK 10.
- PostgreSQL 18 y pgAdmin, o las herramientas `psql` y `pg_restore`.
- Acceso a NuGet para restaurar los paquetes y herramientas locales.
- Python 3, solamente para las pruebas HTTP opcionales.

Las versiones de los paquetes están fijadas en `NorthwindIntegral.csproj` y las
herramientas en `dotnet-tools.json`.

## Descargar el proyecto

```powershell
git clone https://github.com/romcode15/northwind-integral.git
cd northwind-integral
```

## Preparar PostgreSQL

El repositorio incluye dos recursos equivalentes de la versión docente:

- `Northwind_Postgres.backup`: respaldo Custom para restaurar con pgAdmin o `pg_restore`.
- `Northwind_Postgres.sql`: script de instalación sobre una base destinada a Northwind.

La distribución original de referencia es
[pthom/northwind_psql](https://github.com/pthom/northwind_psql). La versión docente
incluida utiliza columnas IDENTITY y contiene las doce tablas del laboratorio.

### Restauración con pgAdmin

1. Crear una base vacía llamada `northwind_integral`.
2. Abrir **Restore** sobre esa base.
3. Seleccionar `Northwind_Postgres.backup` y ejecutar la restauración.
4. Comprobar que finalice correctamente y actualizar **Schemas → public → Tables**.
5. Verificar que aparezcan doce tablas.

### Restauración con PowerShell

Desde la raíz del repositorio, si las herramientas de PostgreSQL están en PATH:

```powershell
psql -h localhost -U postgres -d postgres -W -v ON_ERROR_STOP=1 -c "CREATE DATABASE northwind_integral;"
pg_restore -h localhost -U postgres -W --no-owner --no-privileges --exit-on-error -d northwind_integral .\Northwind_Postgres.backup
```

Si ya existe una base con datos, elegir otro nombre y utilizarlo también al
configurar la conexión de la aplicación. No hace falta restaurar otra vez si
Northwind ya está preparada correctamente.

El SQL es una **alternativa** al respaldo: elimina y vuelve a crear las tablas
Northwind conocidas. Utilizarlo para una instalación nueva; no ejecutarlo después
de restaurar el respaldo. Las consultas de solo lectura de
`database/verify_northwind.sql` permiten verificar cantidades, claves, relaciones
e identificadores automáticos.

## Configurar la conexión y ejecutar

Desde la raíz del repositorio:

```powershell
cd .\NorthwindIntegral
dotnet tool restore
dotnet restore
.\scripts\Initialize-Northwind.ps1
dotnet run
```

El script solicita la contraseña con entrada oculta y guarda la conexión en
**User Secrets**, fuera del código fuente. Usa estos valores predeterminados:

| Parámetro | Valor |
|---|---|
| Servidor | localhost |
| Puerto | 5432 |
| Base de datos | northwind_integral |
| Usuario | postgres |
| Clave de configuración | ConnectionStrings:NorthwindDb |

Para cambiar la configuración:

```powershell
.\scripts\Initialize-Northwind.ps1 -Server localhost -Port 5432 -Database northwind_integral -Username postgres
```

Los modelos Database First ya están incluidos. El script configura la conexión
y compila sin sobrescribirlos. El perfil HTTP de `dotnet run` usa el entorno
Development y la dirección **http://localhost:5110**. Abrir la URL que indique la
terminal; detener la aplicación con `Ctrl+C`.

También puede configurarse la variable de entorno
`ConnectionStrings__NorthwindDb` en el entorno donde se ejecute la aplicación.

## Módulos disponibles

| Tabla | Módulo | Clave primaria |
|---|---|---|
| categories | Categorías | category_id, IDENTITY |
| customers | Clientes | customer_id, texto |
| employees | Empleados | employee_id, IDENTITY |
| employee_territories | Asignaciones de territorios | employee_id + territory_id |
| order_details | Detalles de pedidos | order_id + product_id |
| orders | Pedidos | order_id, IDENTITY |
| products | Productos | product_id, IDENTITY |
| region | Regiones | region_id, IDENTITY |
| shippers | Transportistas | shipper_id, IDENTITY |
| suppliers | Proveedores | supplier_id, IDENTITY |
| territories | Territorios | territory_id, texto |
| us_states | Estados de EE. UU. | state_id, IDENTITY |

Cada módulo dispone de **Index, Details, Create, Edit y Delete**, y es accesible
desde el menú y la pantalla principal. Los listados muestran el total de registros,
la página actual, el total de páginas y controles Anterior/Siguiente. Una tabla
con menos de cinco filas muestra únicamente los registros existentes.

## Funcionamiento

- **Database First:** entidades y contexto obtenidos por ingeniería inversa.
  `Program.cs` registra `NorthwindContext` con `AddDbContext` y `UseNpgsql`.
- **Generación MVC:** controladores y vistas generados con
  `dotnet aspnet-codegenerator controller --databaseProvider postgres` y luego
  adaptados a las particularidades de Northwind.
- **Validaciones:** campos requeridos, longitudes, teléfonos, rangos numéricos,
  fechas coherentes y claves foráneas existentes. Las reglas de metadatos se
  mantienen separadas de los archivos generados.
- **Relaciones:** listas con nombres legibles y consultas con `Include`.
  Se impide eliminar registros con dependencias y se muestra un mensaje explicativo.
- **Claves compuestas:** se conservan ambas columnas. Los enlaces y acciones
  transportan las dos claves; el cambio de asociación se ejecuta en una transacción.
  Un destino duplicado se rechaza sin perder el registro original.
- **Paginación:** `CountAsync`, orden por toda la PK, `Skip`, `Take(5)` y después
  `ToListAsync`. El controlador no carga todos los registros antes de paginar.
- **Indicadores:** el inicio consulta con `CountAsync` los totales de las doce
  tablas y los presenta con ViewBag. Al volver al inicio se recalculan los totales.
- **Interfaz:** Bootstrap con fondo claro, navegación adaptable, formularios y
  mensajes consistentes. Los decimales de entrada utilizan punto.
- **Formularios:** vinculación explícita de propiedades editables y protección
  antiforgery. Las imágenes binarias originales se conservan al editar otros campos.

La aplicación corresponde a un laboratorio local y no incluye autenticación de usuarios.

## Estructura del código

```text
NorthwindIntegral/
  CodeTemplates/EFCore/   Plantillas de ingeniería inversa
  Controllers/           Acciones MVC y paginación compartida
  Data/                  Contexto y configuración parcial de relaciones
  Models/                Entidades y metadatos de validación
  Views/                 Vistas Razor de los doce módulos
  scripts/               Configuración local y pruebas HTTP
  wwwroot/               Bootstrap, JavaScript y estilos
database/                Consultas de verificación
```

`EmployeeTerritory` se genera explícitamente mediante las plantillas de
`CodeTemplates/EFCore`. Su contexto y sus navegaciones parciales completan la
relación muchos a muchos sin agregar una clave artificial.

Comando de referencia utilizado para Database First, con la conexión local configurada:

```powershell
dotnet ef dbcontext scaffold "Name=ConnectionStrings:NorthwindDb" Npgsql.EntityFrameworkCore.PostgreSQL --schema public --output-dir Models --context-dir Data --context NorthwindContext --no-onconfiguring
```

No es necesario regenerar modelos para ejecutar el proyecto. Revisar cualquier
regeneración antes de aplicarla, porque los controladores y vistas contienen ajustes.

## Comprobaciones

Compilación, desde `NorthwindIntegral`:

```powershell
dotnet build
```

Con la aplicación ejecutándose en otra terminal:

```powershell
python .\scripts\Verify-Modules.py --base-url http://localhost:5110
```

Para guardar el resultado localmente:

```powershell
python .\scripts\Verify-Modules.py --base-url http://localhost:5110 --report ..\artifacts\verification.txt
```

Las pruebas utilizan la base de ejemplo local: crean registros temporales
relacionados, comprueban CRUD, validaciones, paginación, indicadores y claves
compuestas, y retiran esos registros al finalizar. Las secuencias pueden presentar
saltos normales por estas operaciones. También se verifican los bloqueos por FK,
los duplicados, los ciclos de supervisión y la coherencia de las fechas.

La compilación y las pruebas funcionales de las doce tablas fueron verificadas
durante el desarrollo. Los archivos locales de trabajo, informes, evidencias,
resultados generados, `bin/`, `obj/` y credenciales están excluidos de Git.
