"""Role, server authorization and interface regression on a disposable local database.

Uses the isolated database and HTTP helpers from Verify-Security.py. No external
email is sent, no real account is modified, and credentials stay in memory.
"""
import argparse
import importlib.util
import json
import os
from pathlib import Path
import re
import secrets
import socket
import subprocess
import time
import urllib.parse

PROJECT = Path(__file__).resolve().parents[1]
ROOT = PROJECT.parent
spec = importlib.util.spec_from_file_location('security_checks', PROJECT / 'scripts/Verify-Security.py')
helpers = importlib.util.module_from_spec(spec)
spec.loader.exec_module(helpers)
require, Browser, Form, Database = helpers.require, helpers.Browser, helpers.Form, helpers.Database

MODULES = ['Products', 'Categories', 'Customers', 'Orders', 'OrderDetails', 'Suppliers', 'Shippers',
           'Employees', 'EmployeeTerritories', 'Territories', 'Regions', 'UsStates']
CATALOG = {'Products', 'Categories'}
COMMERCIAL = CATALOG | {'Customers', 'Orders', 'OrderDetails', 'Suppliers', 'Shippers'}
EDITABLE = CATALOG | {'Customers', 'Orders', 'OrderDetails'}
ROLES = ['Administrador', 'Vendedor', 'Cliente', 'Consulta']


def expected(role, module, operation):
    read = role == 'Administrador' or (role in ('Vendedor', 'Consulta') and module in COMMERCIAL) or (role == 'Cliente' and module in CATALOG)
    if operation == 'Read': return read
    if operation == 'Delete': return role == 'Administrador'
    return role == 'Administrador' or (role == 'Vendedor' and module in EDITABLE)


def denied(response):
    return response[0] == 403 or (response[0] == 302 and '/AccessDenied' in response[2].get('Location', ''))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--app-dll', type=Path, default=PROJECT / 'bin/Debug/net10.0/NorthwindIntegral.dll')
    parser.add_argument('--report', type=Path, default=ROOT / 'artifacts/authorization-verification.json')
    parser.add_argument('--preview-dir', type=Path, default=ROOT / 'artifacts/role-previews')
    parser.add_argument('--skip-route-matrix', action='store_true', help='Run profile-change and analysis regressions after a verified route matrix.')
    parser.add_argument('--account-safety-only', action='store_true', help='Verify administrator self-deletion protection without repeating the CRUD matrix.')
    args = parser.parse_args()
    db, process, rows = Database(), None, []

    def preview(name, body):
        # Offline visual previews contain only disposable test accounts, no cookies or form tokens.
        body = re.sub(r'<script\b[^>]*>.*?</script>', '', body, flags=re.S | re.I)
        body = re.sub(r'<link\b[^>]*>', '', body, flags=re.I)
        body = re.sub(r'<input\b[^>]*name="__RequestVerificationToken"[^>]*>', '', body, flags=re.I)
        css = (PROJECT / 'wwwroot/lib/bootstrap/dist/css/bootstrap.min.css').read_text(encoding='utf-8')
        css += '\n' + (PROJECT / 'wwwroot/css/site.css').read_text(encoding='utf-8')
        body = body.replace('</head>', '<style>' + css + '</style></head>')
        args.preview_dir.mkdir(parents=True, exist_ok=True)
        (args.preview_dir / (name + '.html')).write_text(body, encoding='utf-8')

    def passed(role, module, operation, expectation, obtained):
        rows.append(dict(usuario=role + ' de prueba', rol=role, modulo=module, operacion=operation,
                         esperado=expectation, obtenido=obtained, estado='Correcto', evidencia='HTTP/HTML/SQL en PostgreSQL temporal'))

    try:
        db.prepare()
        with socket.socket() as sock:
            sock.bind(('127.0.0.1', 0)); port = sock.getsockname()[1]
        base = f'http://127.0.0.1:{port}'
        password = secrets.token_urlsafe(24) + 'aA1!'
        accounts = dict(zip(ROLES, ['admin@roles.example.test', 'seller@roles.example.test', 'customer@roles.example.test', 'reader@roles.example.test']))
        environment = dict(os.environ, ASPNETCORE_ENVIRONMENT='Development', DOTNET_ENVIRONMENT='Development',
            ConnectionStrings__NorthwindDb=db.connection, ConnectionStrings__NorthwindIdentity=db.connection,
            Email__Enabled='false', Authentication__Google__ClientId='', Authentication__Google__ClientSecret='',
            Logging__LogLevel__Default='Error', Logging__EventLog__LogLevel__Default='None')
        for section, role in zip(['BootstrapAdmin', 'DemoSeller', 'DemoCustomer', 'DemoReader'], ROLES):
            environment[section + '__Email'] = accounts[role]
            environment[section + '__Password'] = password
        dll = args.app_dll.resolve()
        require(dll.exists(), 'Compila el proyecto antes de ejecutar la verificacion.')
        initialized = subprocess.run(['dotnet', str(dll), '--initialize-database'], cwd=PROJECT, env=environment, capture_output=True, timeout=60)
        require(initialized.returncode == 0, 'Fallo la inicializacion de los cuatro perfiles en la base temporal.')
        process = subprocess.Popen(['dotnet', str(dll), '--urls', base], cwd=PROJECT, env=environment, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        anonymous = Browser(base)
        def ready():
            require(process.poll() is None, 'La aplicacion de pruebas se detuvo.')
            try: return anonymous.request('/Identity/Account/Login')[0] == 200
            except OSError: return False
        helpers.wait_for(ready, 'La aplicacion de pruebas no inicio.')
        require(anonymous.request('/Products')[0] == 302, 'El catalogo acepta acceso sin autenticar.')
        clients = {}
        routes = {
            'Products': '/1', 'Categories': '/1', 'Customers': '/ALFKI', 'Orders': '/10248',
            'OrderDetails': '?orderId=10248&productId=11', 'Suppliers': '/1', 'Shippers': '/1',
            'Employees': '/1', 'EmployeeTerritories': '?employeeId=1&territoryId=06897',
            'Territories': '/01581', 'Regions': '/1', 'UsStates': '/1'
        }
        for role, account in accounts.items():
            browser = clients[role] = Browser(base)
            require(browser.login(account, password)[0] == 302, f'No inicia sesion el perfil {role}.')
            status, home, _ = browser.request('/')
            require(status == 200, f'No abre el espacio del perfil {role}.')
            deletion = browser.request('/Identity/Account/Manage/DeletePersonalData')
            require(denied(deletion) if role == 'Administrador' else deletion[0] == 200,
                    'La eliminacion personal no respeta la proteccion del perfil administrador.')
            passed(role, 'Identity', 'GET eliminacion personal', 'Denegado para Administrador; formulario para los otros perfiles', str(deletion[0]))
            if args.account_safety_only:
                if role == 'Administrador':
                    blocked = browser.post('/Identity/Account/Manage/DeletePersonalData', get_route='/')
                    require(denied(blocked), 'El administrador puede eludir la proteccion personal mediante POST.')
                personal = browser.request('/Identity/Account/Manage/PersonalData')
                require(personal[0] == 200 and (('href="/Identity/Account/Manage/DeletePersonalData"' in personal[1]) == (role != 'Administrador')),
                        'La pagina personal presenta una accion de eliminacion indebida.')
                continue
            preview(role.lower() + '-panel', home)
            if args.skip_route_matrix:
                continue
            visible = set(re.findall(r'data-total-module="([^"]+)"', home))
            require(visible == {m for m in MODULES if expected(role, m, 'Read')}, f'El panel muestra areas indebidas para {role}.')
            token = Form(home).hidden['__RequestVerificationToken']
            for module in MODULES:
                response = browser.request('/' + module)
                allow = expected(role, module, 'Read')
                require(response[0] == 200 if allow else denied(response), f'Lectura incorrecta: {role}/{module}.')
                passed(role, module, 'GET listado', 'Permitido' if allow else 'Denegado', str(response[0]))
                if allow:
                    if module == 'Products': preview(role.lower() + '-productos', response[1])
                    links = re.findall(r'href="([^"]+)"', response[1])
                    for operation in ('Create', 'Edit', 'Delete'):
                        actual = any('/' + module + '/' + operation in link for link in links)
                        require(actual == expected(role, module, operation), f'Boton incorrecto: {role}/{module}/{operation}.')
                    require('nw-permission' not in response[1], 'La interfaz contiene atributos internos sin procesar.')
                for operation in ('Create', 'Edit', 'Delete'):
                    route = '/' + module + '/' + operation + ('' if operation == 'Create' else routes[module])
                    allow = expected(role, module, operation)
                    response = browser.request(route)
                    require(response[0] == 200 if allow else denied(response), f'GET directo incorrecto: {role}/{module}/{operation}.')
                    passed(role, module, 'GET ' + operation, 'Permitido' if allow else 'Denegado', str(response[0]))
                    if not allow:
                        response = browser.request(route, {'__RequestVerificationToken': token})
                        require(denied(response), f'POST directo no autorizado: {role}/{module}/{operation}.')
                        passed(role, module, 'POST ' + operation, 'Denegado en servidor', str(response[0]))
            for route in ['/Access', '/Access/Permissions', '/Notifications']:
                response = browser.request(route)
                require(response[0] == 200 if role == 'Administrador' else denied(response), f'Administracion expuesta a {role}.')
            response = browser.request('/Reports/Linq?ejercicio=42')
            require(denied(response) if role == 'Cliente' else response[0] == 200, 'Una consulta comercial elude la matriz de permisos.')
            legacy = browser.request('/Products?ejercicio=42')
            require(denied(legacy) if role == 'Cliente' else legacy[0] == 302, 'La ruta anterior de consultas elude los permisos.')
            print('OK | ' + role + ' | panel, botones y autorizacion GET/POST', flush=True)

        if args.account_safety_only:
            print('RESULTADO: proteccion de cuenta y formulario personal correctos en los cuatro perfiles.', flush=True)
            return
        admin = clients['Administrador']
        preview('usuarios', admin.request('/Access')[1])
        preview('permisos', admin.request('/Access/Permissions')[1])
        for number in range(1, 51):
            require(admin.request('/Reports/Linq?ejercicio=' + str(number))[0] == 200, f'La consulta {number} no responde.')
        passed('Administrador', 'Reports', '50 consultas', 'Consultas conservadas y separadas del catalogo', '50 respuestas HTTP 200')
        customer_page = clients['Cliente'].request('/Products?search=Chai&category=1')[1]
        require('Chai' in customer_page and '/Suppliers' not in customer_page and 'product-card' in customer_page, 'El catalogo cliente no filtra o muestra gestion interna.')
        passed('Cliente', 'Products', 'Catalogo y filtros', 'Busqueda disponible sin gestion interna', 'Correcto')

        # A seller can create/edit an allowed entity, but cannot delete it.
        seller = clients['Vendedor']
        marker = 'AUTH' + secrets.token_hex(4)
        require(seller.post('/Categories/Create', {'CategoryName': marker, 'Description': 'Temporal'})[0] == 302, 'El vendedor no pudo crear una categoria.')
        category = db.sql("SELECT category_id FROM categories WHERE category_name='" + marker + "'")
        require(category.isdigit(), 'No persistio la categoria del vendedor.')
        require(seller.post('/Categories/Edit/' + category, {'CategoryId': category, 'CategoryName': marker, 'Description': 'Editado'})[0] == 302, 'El vendedor no pudo editar la categoria.')
        require(denied(seller.post('/Categories/Delete/' + category, get_route='/')), 'El vendedor elimino una categoria.')
        require(admin.post('/Categories/Delete/' + category)[0] == 302, 'El administrador no pudo eliminar la categoria temporal.')
        passed('Vendedor', 'Categories', 'Crear, editar y eliminar', 'Creacion/edicion permitidas y eliminacion denegada', 'Persistencia SQL y eliminacion posterior por Administrador')

        ids = {role: db.sql('SELECT "Id" FROM "AspNetUsers" WHERE "Email"=\'' + account + "'") for role, account in accounts.items()}
        result = clients['Vendedor'].post('/Access/Edit', {'Id': ids['Vendedor'], 'Role': 'Administrador'}, get_route='/')
        require(denied(result), 'Un vendedor se asigno Administrador.')
        result = admin.post('/Access/Edit', {'Id': ids['Administrador'], 'Role': 'Cliente'}, get_route='/Access/Edit/' + ids['Administrador'])
        require(result[0] == 200 and 'otro administrador' in result[1].lower(), 'El administrador pudo retirarse su propio perfil.')
        result = admin.post('/Access/Edit', {'Id': ids['Cliente'], 'Role': 'Administrador,Vendedor'}, get_route='/Access/Edit/' + ids['Cliente'])
        require(result[0] == 200, 'No se rechazo un perfil fuera de la lista.')
        # Change a live customer session, then withdraw the granted seller role.
        result = admin.post('/Access/Edit', {'Id': ids['Cliente'], 'Role': 'Vendedor'}, get_route='/Access/Edit/' + ids['Cliente'])
        require(result[0] == 302, 'No se pudo cambiar el perfil Cliente a Vendedor.')
        stale = clients['Cliente'].request('/Orders')
        require(stale[0] == 302 and '/Login' in stale[2].get('Location', ''), 'La cookie anterior sobrevivio al cambio de perfil.')
        require(clients['Cliente'].login(accounts['Cliente'], password)[0] == 302, 'No se pudo renovar el acceso.')
        require(clients['Cliente'].request('/Orders/Create')[0] == 200, 'El nuevo perfil no tiene los permisos concedidos.')
        result = admin.post('/Access/Edit', {'Id': ids['Cliente'], 'Role': 'Consulta'}, get_route='/Access/Edit/' + ids['Cliente'])
        require(result[0] == 302, 'No se pudo retirar Vendedor.')
        require(clients['Cliente'].request('/Orders/Create')[0] == 302, 'La sesion retuvo el permiso retirado.')
        clients['Cliente'].login(accounts['Cliente'], password)
        require(denied(clients['Cliente'].request('/Orders/Create')), 'Consulta conservo acceso de escritura.')
        current = db.sql('SELECT r."Name" FROM "AspNetUserRoles" ur JOIN "AspNetRoles" r ON r."Id"=ur."RoleId" WHERE ur."UserId"=\'' + ids['Cliente'] + "'")
        require(current == 'Consulta', 'El cambio acumula perfiles anteriores.')
        passed('Administrador', 'Access', 'Asignar y retirar perfiles', 'Sin autoescalado; reemplazo e invalidacion de sesion', 'Verificado por HTTP y SQL')
        no_csrf = admin.request('/Access/Edit', {'Id': ids['Vendedor'], 'Role': 'Administrador'})
        require(no_csrf[0] == 400, 'La administracion acepta solicitudes sin antiforgery.')
        passed('Administrador', 'Access', 'Antiforgery', 'Cambio rechazado sin token', 'HTTP 400')
        print(f'RESULTADO: {len(rows)} comprobaciones de autorizacion correctas.', flush=True)
    finally:
        if process is not None:
            process.terminate()
            try: process.wait(timeout=10)
            except subprocess.TimeoutExpired: process.kill(); process.wait(timeout=10)
        db.cleanup()
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps(rows, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


if __name__ == '__main__': main()
