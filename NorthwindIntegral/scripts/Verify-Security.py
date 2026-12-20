"""Functional checks against a disposable PostgreSQL database and loopback SMTP.

Uses only Python's standard library, the installed .NET SDK and PostgreSQL tools.
Never prints credentials, MFA keys, recovery codes, cookies or confirmation URLs.
Google's real authorization/consent and delivery to a real mailbox remain manual.
"""
import argparse
import base64
from concurrent.futures import ThreadPoolExecutor
import email
import email.policy
import hashlib
import hmac
from html import unescape
from html.parser import HTMLParser
from http.cookiejar import CookieJar
import importlib.util
import json
import os
from pathlib import Path
import re
import secrets
import shutil
import socket
import socketserver
import struct
import subprocess
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid


PROJECT = Path(__file__).resolve().parents[1]
ROOT = PROJECT.parent


def require(condition, message):
    if not condition:
        raise AssertionError(message)


def wait_for(predicate, message, seconds=30):
    deadline = time.monotonic() + seconds
    while time.monotonic() < deadline:
        result = predicate()
        if result:
            return result
        time.sleep(0.2)
    raise AssertionError(message)


def connection_values(value):
    parts, current, quote, i = [], [], None, 0
    while i < len(value):
        char = value[i]
        if quote:
            if char == quote:
                if i + 1 < len(value) and value[i + 1] == quote:
                    current.append(char)
                    i += 1
                else:
                    quote = None
            else:
                current.append(char)
        elif char in "\"'":
            quote = char
        elif char == ';':
            parts.append(''.join(current))
            current = []
        else:
            current.append(char)
        i += 1
    parts.append(''.join(current))
    return {k.strip().lower(): v.strip() for part in parts if '=' in part for k, v in [part.split('=', 1)]}


def local_connection():
    value = os.environ.get('NORTHWIND_TEST_CONNECTION') or os.environ.get('ConnectionStrings__NorthwindDb')
    if not value:
        project = (PROJECT / 'NorthwindIntegral.csproj').read_text(encoding='utf-8')
        secret_id = re.search(r'<UserSecretsId>([^<]+)', project).group(1)
        secret_path = Path(os.environ['APPDATA']) / 'Microsoft' / 'UserSecrets' / secret_id / 'secrets.json'
        value = json.loads(secret_path.read_text(encoding='utf-8-sig')).get('ConnectionStrings:NorthwindDb')
    require(bool(value), 'Configura primero la conexion local de Northwind.')
    values = connection_values(value)
    require(values.get('host', 'localhost') in ('localhost', '127.0.0.1', '::1'), 'Las pruebas solo admiten PostgreSQL local.')
    return values


class Database:
    def __init__(self):
        self.values = local_connection()
        self.name = 'nw_security_' + uuid.uuid4().hex[:12]
        self.created = False
        self.environment = dict(os.environ, PGPASSWORD=self.values.get('password', ''))
        self.arguments = ['-h', self.values.get('host', 'localhost'), '-p', self.values.get('port', '5432'),
                          '-U', self.values.get('username', self.values.get('user id', 'postgres')), '-w']
        pg_bin = Path(os.environ.get('ProgramFiles', r'C:\Program Files')) / 'PostgreSQL' / '18' / 'bin'
        self.psql = shutil.which('psql') or str(pg_bin / 'psql.exe')
        self.restore = shutil.which('pg_restore') or str(pg_bin / 'pg_restore.exe')

    def sql(self, statement, database=None):
        result = subprocess.run([self.psql, *self.arguments, '-d', database or self.name,
                                 '-X', '-A', '-t', '-v', 'ON_ERROR_STOP=1', '-c', statement],
                                env=self.environment, capture_output=True, text=True, encoding='utf-8', errors='replace')
        require(result.returncode == 0, 'Fallo una consulta SQL de verificacion (salida sensible omitida).')
        return result.stdout.strip()

    def prepare(self):
        self.sql(f'CREATE DATABASE "{self.name}"', 'postgres')
        self.created = True
        result = subprocess.run([self.restore, *self.arguments, '--no-owner', '--no-privileges',
                                 '--exit-on-error', '-d', self.name, str(ROOT / 'Northwind_Postgres.backup')],
                                env=self.environment, capture_output=True)
        require(result.returncode == 0, 'No se pudo restaurar Northwind en la base temporal.')

    @property
    def connection(self):
        values = {**self.values, 'database': self.name, 'pooling': 'false'}
        return ';'.join(k + '="' + v.replace('"', '""') + '"' for k, v in values.items())

    def cleanup(self):
        if self.created:
            require(bool(re.fullmatch(r'nw_security_[0-9a-f]{12}', self.name)), 'Nombre de base temporal no valido.')
            self.sql(f'DROP DATABASE "{self.name}" WITH (FORCE)', 'postgres')


class SmtpHandler(socketserver.StreamRequestHandler):
    def handle(self):
        self.wfile.write(b'220 localhost Northwind test SMTP\r\n')
        while True:
            line = self.rfile.readline()
            if not line:
                return
            command = line.decode('ascii', errors='ignore').strip().upper()
            if command.startswith(('EHLO', 'HELO')):
                self.wfile.write(b'250-localhost\r\n250 SIZE 10485760\r\n')
            elif command.startswith(('MAIL FROM', 'RCPT TO', 'RSET', 'NOOP')):
                self.wfile.write(b'250 OK\r\n')
            elif command == 'DATA':
                self.wfile.write(b'354 End data with CRLF.CRLF\r\n')
                body = bytearray()
                while True:
                    part = self.rfile.readline()
                    if not part or part == b'.\r\n':
                        break
                    body.extend(part[1:] if part.startswith(b'..') else part)
                if self.server.fail_delivery:
                    self.wfile.write(b'451 4.3.0 Simulated temporary failure\r\n')
                else:
                    self.server.messages.append(email.message_from_bytes(bytes(body), policy=email.policy.default))
                    self.wfile.write(b'250 2.0.0 Accepted\r\n')
            elif command == 'QUIT':
                self.wfile.write(b'221 Bye\r\n')
                return
            else:
                self.wfile.write(b'502 Unsupported command\r\n')


class SmtpSink(socketserver.ThreadingTCPServer):
    allow_reuse_address = True
    daemon_threads = True

    def __init__(self):
        super().__init__(('127.0.0.1', 0), SmtpHandler)
        self.messages = []
        self.fail_delivery = False


class Form(HTMLParser):
    def __init__(self, body):
        super().__init__(convert_charrefs=True)
        self.hidden = {}
        self.uri = None
        self.feed(body)

    def handle_starttag(self, tag, attributes):
        attrs = dict(attributes)
        if tag == 'input' and attrs.get('type') == 'hidden' and attrs.get('name'):
            self.hidden[attrs['name']] = attrs.get('value', '')
        if attrs.get('id') == 'qrCodeData':
            self.uri = attrs.get('data-url')


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


class Browser:
    def __init__(self, base):
        self.base = base
        self.http = urllib.request.build_opener(urllib.request.ProxyHandler({}),
            urllib.request.HTTPCookieProcessor(CookieJar()), NoRedirect())

    def request(self, route, values=None):
        require(not route.startswith(('http://', 'https://')) or route.startswith(self.base + '/'),
                'La prueba no puede navegar a un proveedor externo.')
        url = route if route.startswith(self.base) else self.base + route
        request = urllib.request.Request(url, data=None if values is None else urllib.parse.urlencode(values).encode())
        try:
            response = self.http.open(request, timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            return response.status, response.read().decode('utf-8'), response.headers

    def post(self, route, values=None, get_route=None):
        status, body, _ = self.request(get_route or route)
        require(status == 200, f'No se pudo cargar un formulario de pruebas: HTTP {status}.')
        fields = dict(Form(body).hidden)
        fields.update(values or {})
        return self.request(route, fields)

    def login(self, email_address, password):
        return self.post('/Identity/Account/Login', {'Input.Email': email_address, 'Input.Password': password})

    def logout(self):
        status, body, _ = self.request('/')
        require(status == 200, 'No hay sesion para cerrar.')
        fields = Form(body).hidden
        return self.request('/Identity/Account/Logout', {'__RequestVerificationToken': fields['__RequestVerificationToken']})


def totp(secret, timestamp=None):
    counter = int((timestamp or time.time()) // 30)
    key = base64.b32decode(secret.upper() + '=' * ((8 - len(secret) % 8) % 8))
    digest = hmac.new(key, struct.pack('>Q', counter), hashlib.sha1).digest()
    offset = digest[-1] & 15
    return str((struct.unpack('>I', digest[offset:offset + 4])[0] & 0x7fffffff) % 1000000).zfill(6)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--report', type=Path, default=ROOT / 'artifacts' / 'security-verification.json')
    parser.add_argument('--skip-crud', action='store_true')
    parser.add_argument('--app-dll', type=Path, default=PROJECT / 'bin' / 'Debug' / 'net10.0' / 'NorthwindIntegral.dll')
    args = parser.parse_args()
    rows = []

    def passed(feature, scenario, expected):
        rows.append(dict(funcionalidad=feature, escenario=scenario, esperado=expected,
                         obtenido='Correcto', evidencia='Prueba HTTP/SQL/SMTP local automatizada'))
        print(f'OK | {feature} | {scenario}', flush=True)

    db, smtp, process = Database(), SmtpSink(), None
    threading.Thread(target=smtp.serve_forever, daemon=True).start()
    try:
        db.prepare()
        with socket.socket() as port_socket:
            port_socket.bind(('127.0.0.1', 0))
            port = port_socket.getsockname()[1]
        base = f'http://127.0.0.1:{port}'
        password = secrets.token_urlsafe(24) + 'aA1!'
        admin, seller, reader = 'admin@example.test', 'seller@example.test', 'reader@example.test'
        environment = dict(os.environ, ASPNETCORE_ENVIRONMENT='Development', DOTNET_ENVIRONMENT='Development',
            ConnectionStrings__NorthwindDb=db.connection, ConnectionStrings__NorthwindIdentity=db.connection,
            BootstrapAdmin__Email=admin, BootstrapAdmin__Password=password,
            DemoSeller__Email=seller, DemoSeller__Password=password,
            Email__Enabled='true', Email__SmtpHost='127.0.0.1', Email__SmtpPort=str(smtp.server_address[1]),
            Email__Username='', Email__Password='', Email__FromAddress='northwind@example.test',
            Email__NotificationRecipient='notifications@example.test', Email__AllowUnencryptedLocalhost='true',
            Email__PollSeconds='1', Email__RetrySeconds='2', Email__MaxAttempts='5',
            Authentication__Google__ClientId='local-test-client', Authentication__Google__ClientSecret=secrets.token_urlsafe(24),
            Logging__LogLevel__Default='Error', Logging__EventLog__LogLevel__Default='None')
        dll = args.app_dll.resolve()
        require(dll.exists(), 'Compila el proyecto antes de ejecutar las pruebas.')
        initialized = subprocess.run(['dotnet', str(dll), '--initialize-database'], cwd=PROJECT,
            env=environment, capture_output=True, timeout=60)
        require(initialized.returncode == 0, 'No se pudo inicializar la base temporal de pruebas.')
        process = subprocess.Popen(['dotnet', str(dll), '--urls', base], cwd=PROJECT, env=environment,
                                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        anonymous = Browser(base)

        def ready():
            require(process.poll() is None, 'La aplicacion de pruebas se detuvo al iniciar.')
            try:
                return anonymous.request('/Identity/Account/Login')[0] == 200
            except (OSError, urllib.error.URLError):
                return False
        wait_for(ready, 'La aplicacion de pruebas no inicio.')
        for asset, content_type in [('/css/site.css', 'text/css'),
                                    ('/lib/bootstrap/dist/css/bootstrap.min.css', 'text/css'),
                                    ('/lib/jquery/dist/jquery.min.js', 'javascript'),
                                    ('/lib/bootstrap/dist/js/bootstrap.bundle.min.js', 'javascript'),
                                    ('/lib/jquery-validation/dist/jquery.validate.min.js', 'javascript'),
                                    ('/lib/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js', 'javascript'),
                                    ('/js/site.js', 'javascript')]:
            status, body, headers = anonymous.request(asset)
            require(status == 200 and content_type in headers.get('Content-Type', '')
                    and bool(body.strip()) and not headers.get('Location'),
                    'Los estilos o scripts estan bloqueados para usuarios anonimos.')
        passed('Interfaz', 'Recursos estaticos sin sesion', 'CSS y JavaScript disponibles antes de iniciar sesion')
        require(anonymous.request('/Orders')[0] == 302, 'Northwind permite acceso anonimo.')
        require(anonymous.request('/Identity/Account/LoginWith2fa')[0] == 302,
                'El segundo factor sin sesion provisional debe volver al acceso.')
        require(anonymous.request('/Identity/Account/LoginWithRecoveryCode')[0] == 302,
                'La recuperacion sin sesion provisional debe volver al acceso.')
        passed('Acceso', 'Usuario anonimo', 'Redireccion al inicio de sesion')
        admin_browser = Browser(base)
        require(admin_browser.login(admin, password)[0] == 302, 'Fallo el acceso del administrador.')
        require(admin_browser.request('/Access')[0] == 200, 'El administrador no puede gestionar permisos.')
        passed('Identity', 'Cuenta local y rol Administrador', 'Acceso confirmado y permiso administrativo')
        for module in ['Categories', 'Customers', 'Employees', 'EmployeeTerritories', 'OrderDetails',
                       'Orders', 'Products', 'Regions', 'Shippers', 'Suppliers', 'Territories', 'UsStates']:
            require(admin_browser.request('/' + module)[0] == 200, 'No abre un modulo comercial existente.')
        require(admin_browser.request('/Reports/Linq?ejercicio=1')[0] == 200, 'No abre la consulta LINQ.')
        passed('Regresion', 'Doce modulos y LINQ', 'Listados disponibles con autenticacion')

        registration = Browser(base)
        require(registration.post('/Identity/Account/Register', {'Input.Email': reader,
            'Input.Password': password, 'Input.ConfirmPassword': password})[0] == 302, 'Fallo el registro local.')
        require(registration.request('/Identity/Account/RegisterConfirmation?email=' + reader)[1].find('ConfirmEmail?') < 0,
                'La pagina de confirmacion expone un enlace para omitir el correo.')
        require(registration.login(reader, password)[0] == 200, 'Una cuenta no confirmada pudo iniciar sesion.')
        passed('Identity', 'Confirmacion obligatoria', 'Cuenta no confirmada sin acceso y sin enlace publico de confirmacion')

        queued_before = db.sql('SELECT count(*) FROM "EmailNotifications" WHERE "Kind"=\'Identity\'')
        status, unknown_page, _ = registration.post('/Identity/Account/ResendEmailConfirmation', {'Input.Email': 'absent@example.test'})
        require(status == 200 and 'Si la cuenta existe y necesita' in unknown_page,
                'El reenvio expuso si una cuenta existe.')
        require(db.sql('SELECT count(*) FROM "EmailNotifications" WHERE "Kind"=\'Identity\'') == queued_before,
                'Se encolo un correo para una cuenta inexistente.')
        status, resend_page, _ = registration.post('/Identity/Account/ResendEmailConfirmation', {'Input.Email': reader})
        require(status == 200 and 'Si la cuenta existe y necesita' in resend_page, 'No se pudo reenviar la confirmacion.')
        wait_for(lambda: len([m for m in smtp.messages if reader in str(m['To'])]) == 2,
                 'No llegaron registro y reenvio al SMTP local.')
        for message in [m for m in smtp.messages if reader in str(m['To'])]:
            confirmation_html = message.get_body(preferencelist=('html',)).get_content()
            require('Confirmar mi correo' in confirmation_html and '¿El botón no funciona?' in confirmation_html
                    and 'Northwind Integral' in confirmation_html and 'UTC' in confirmation_html,
                    'Registro y reenvio no usan la plantilla completa de confirmacion.')
        passed('Identity', 'Plantilla y reenvio de confirmacion', 'Registro y reenvio con boton, enlace alternativo, fecha y respuesta generica')

        def confirmation():
            for message in smtp.messages:
                if reader in str(message['To']):
                    body = message.get_body(preferencelist=('html',)).get_content()
                    match = re.search(r'href="([^"]+ConfirmEmail[^\"]+)"', body)
                    if match:
                        preview = body.replace(match.group(1), 'https://localhost:7093/Identity/Account/ConfirmEmail?preview=1')
                        require('code=' not in preview and 'userId=' not in preview, 'La vista previa contiene datos de vinculacion.')
                        preview_file = ROOT / 'artifacts' / 'mail-preview' / 'confirmation.html'
                        preview_file.parent.mkdir(parents=True, exist_ok=True)
                        preview_file.write_text(preview, encoding='utf-8')
                        return unescape(match.group(1))
            return None
        link = wait_for(confirmation, 'No llego el correo de confirmacion al SMTP local.')
        require(registration.request(link)[0] == 200, 'No se pudo confirmar la cuenta.')
        require(registration.login(reader, password)[0] == 302, 'No se pudo acceder tras confirmar el correo.')
        require(db.sql('SELECT count(*) FROM "AspNetUserRoles" ur JOIN "AspNetUsers" u ON u."Id"=ur."UserId" JOIN "AspNetRoles" r ON r."Id"=ur."RoleId" WHERE u."Email"=\'reader@example.test\' AND r."Name"=\'Cliente\'') == '1', 'El registro no asigno el perfil restringido de Cliente.')
        require('AccessDenied' in registration.request('/Access')[2].get('Location', ''), 'Una cuenta nueva obtuvo acceso administrativo.')
        require('AccessDenied' in registration.post('/Orders/Create', {'OrderDate': '2026-12-19'}, get_route='/')[2].get('Location', ''), 'Una cuenta de cliente pudo modificar pedidos.')
        passed('Autorizacion', 'Cuenta nueva con perfil Cliente', 'Catalogo permitido; escritura y administracion denegadas')

        status, body, _ = admin_browser.request('/Identity/Account/Login')
        token = Form(body).hidden['__RequestVerificationToken']
        status, _, headers = admin_browser.request('/Identity/Account/ExternalLogin', {'provider': 'Google', '__RequestVerificationToken': token})
        require(status == 302 and urllib.parse.urlparse(headers['Location']).hostname == 'accounts.google.com', 'No se genero el challenge de Google.')
        redirect = urllib.parse.parse_qs(urllib.parse.urlparse(headers['Location']).query)['redirect_uri'][0]
        require(redirect == base + '/signin-google', 'Callback de Google incorrecto.')
        require(anonymous.request('/Identity/Account/ExternalLogin?handler=Callback')[0] == 302, 'El callback sin identidad externa no fue rechazado.')
        status, _, failed_headers = anonymous.request('/signin-google')
        require(status == 302 and failed_headers.get('Location') == '/Identity/Account/Login?externalError=google',
                'Un callback OAuth incompleto expuso una excepcion o no fue rechazado.')
        status, failure_page, _ = anonymous.request(failed_headers['Location'])
        require(status == 200 and 'No se pudo completar el acceso con Google' in failure_page,
                'No se mostro una indicacion segura para reiniciar el acceso externo.')
        require(anonymous.request('/Orders')[0] == 302, 'Un callback incompleto creo una sesion autenticada.')
        passed('Google', 'Challenge y callback sin identidad', 'Redireccion a Google con signin-google; callback incompleto rechazado')

        # Log in again: GET Login intentionally clears any external-authentication cookie only.
        require(admin_browser.request('/Orders')[0] == 200, 'Se perdio la sesion local.')
        status, page, headers = admin_browser.request('/Identity/Account/Manage/EnableAuthenticator')
        require(status == 200 and 'no-store' in headers.get('Cache-Control', ''), 'No se protege la pagina de vinculacion MFA.')
        form = Form(page)
        require(form.uri and 'data:image/png;base64,' in page, 'No se genero el QR de MFA.')
        key = urllib.parse.parse_qs(urllib.parse.urlparse(form.uri).query)['secret'][0]
        current = totp(key)
        wrong = '000000' if current != '000000' else '111111'
        require(admin_browser.post('/Identity/Account/Manage/EnableAuthenticator', {'Input.Code': wrong})[0] == 200,
                'Se activo MFA con un codigo incorrecto.')
        status, _, headers = admin_browser.post('/Identity/Account/Manage/EnableAuthenticator', {'Input.Code': totp(key)})
        require(status == 302 and 'ShowRecoveryCodes' in headers['Location'], 'No se activo MFA con el codigo correcto.')
        status, recovery_page, _ = admin_browser.request(headers['Location'])
        recovery_codes = re.findall(r'<code class="recovery-code">([^<]+)</code>', recovery_page)
        require(status == 200 and len(recovery_codes) == 10, 'No se generaron los diez codigos de recuperacion.')
        require(db.sql('SELECT "TwoFactorEnabled" FROM "AspNetUsers" WHERE "Email"=\'admin@example.test\'') == 't', 'MFA no persistio en PostgreSQL.')
        passed('MFA', 'QR, codigo invalido y activacion', 'QR privado, rechazo incorrecto y MFA persistido con diez recuperaciones')
        require(admin_browser.logout()[0] == 302, 'No se pudo cerrar sesion.')
        require(admin_browser.request('/Orders')[0] == 302, 'El cierre de sesion dejo acceso comercial.')
        status, _, headers = admin_browser.login(admin, password)
        require(status == 302 and 'LoginWith2fa' in headers['Location'], 'El nuevo inicio no pidio segundo factor.')
        two_factor_route = headers['Location']
        require(admin_browser.post(two_factor_route, {'Input.TwoFactorCode': totp(key, time.time() - 600)})[0] == 200,
                'Se acepto un codigo fuera de la ventana temporal.')
        require(admin_browser.post(two_factor_route, {'Input.TwoFactorCode': totp(key)})[0] == 302,
                'No se acepto un codigo TOTP correcto.')
        passed('MFA', 'Nuevo acceso y codigo caducado', 'Segundo factor obligatorio; rechazo caducado y acceso correcto')
        admin_browser.logout()
        admin_browser.login(admin, password)
        recovery_route = '/Identity/Account/LoginWithRecoveryCode'
        require(admin_browser.post(recovery_route, {'Input.RecoveryCode': recovery_codes[0]})[0] == 302,
                'No funciono el codigo de recuperacion.')
        admin_browser.logout()
        admin_browser.login(admin, password)
        require(admin_browser.post(recovery_route, {'Input.RecoveryCode': recovery_codes[0]})[0] == 200,
                'Se acepto dos veces el mismo codigo de recuperacion.')
        passed('MFA', 'Recuperacion de un solo uso', 'Primer uso aceptado; reutilizacion rechazada')
        admin_browser.post('/Identity/Account/LoginWith2fa', {'Input.TwoFactorCode': totp(key)})

        sender = Browser(base)
        require(sender.login(seller, password)[0] == 302, 'No se pudo acceder como vendedor.')
        status, order_page, _ = sender.request('/Orders/Create')
        order_form = Form(order_page).hidden
        operation = order_form['operationId']
        before = int(db.sql('SELECT count(*) FROM orders'))
        payload = dict(order_form, CustomerId='ALFKI', OrderDate='2026-12-19', RequiredDate='2026-12-22',
                       ShipName='<script>alert(1)</script>', ShipCity='Quito', ShipCountry='Ecuador', Freight='12.50')
        require(sender.request('/Orders/Create', payload)[0] == 302, 'No se registro el pedido real.')
        event_key = 'order.created:' + uuid.UUID(operation).hex
        record_query = f'SELECT "Status" FROM "EmailNotifications" WHERE "EventKey"=\'{event_key}\''
        wait_for(lambda: db.sql(record_query) == 'Sent', 'No se envio el correo del pedido.')
        order_id = db.sql(f'SELECT "OrderId" FROM "EmailNotifications" WHERE "EventKey"=\'{event_key}\'')
        require(int(db.sql('SELECT count(*) FROM orders')) == before + 1, 'El pedido no esta en PostgreSQL.')
        body = db.sql(f'SELECT "HtmlBody" FROM "EmailNotifications" WHERE "EventKey"=\'{event_key}\'')
        require('<script>' not in body and '&lt;script&gt;' in body and order_id in body and '12.50' in body,
                'La plantilla no codifico el contenido dinamico.')
        message = next((m for m in smtp.messages if f'Pedido {order_id} ' in str(m['Subject'])), None)
        require(message is not None and message.get_body(preferencelist=('html',)) is not None, 'El SMTP no recibio correo HTML del pedido.')
        passed('SMTP', 'Pedido persistido y correo HTML', 'Operacion real, datos dinamicos y contenido de usuario codificado')
        require(sender.request('/Orders/Create', payload)[0] == 302, 'Fallo el reintento idempotente del formulario.')
        require(int(db.sql('SELECT count(*) FROM orders')) == before + 1, 'El reintento duplico el pedido.')
        require(db.sql(f'SELECT count(*) FROM "EmailNotifications" WHERE "EventKey"=\'{event_key}\'') == '1', 'Se duplico la notificacion.')
        passed('SMTP', 'Reenvio del mismo formulario', 'Un pedido y una notificacion por operacion')

        concurrent_browsers = [Browser(base), Browser(base)]
        for browser in concurrent_browsers:
            require(browser.login(seller, password)[0] == 302, 'No se pudo preparar el reintento concurrente.')
        concurrent_operation = uuid.uuid4()
        concurrent_payloads = []
        for browser in concurrent_browsers:
            status, body, _ = browser.request('/Orders/Create')
            concurrent_payloads.append(dict(Form(body).hidden, operationId=str(concurrent_operation),
                CustomerId='ALFKI', OrderDate='2026-12-19', ShipName='Concurrent retry test'))
        concurrent_before = int(db.sql('SELECT count(*) FROM orders'))
        with ThreadPoolExecutor(max_workers=2) as executor:
            futures = [executor.submit(browser.request, '/Orders/Create', payload)
                       for browser, payload in zip(concurrent_browsers, concurrent_payloads)]
            require(all(future.result()[0] == 302 for future in futures), 'Fallo el reintento concurrente.')
        require(int(db.sql('SELECT count(*) FROM orders')) == concurrent_before + 1,
                'Dos solicitudes concurrentes duplicaron el pedido.')
        concurrent_key = 'order.created:' + concurrent_operation.hex
        require(db.sql(f'SELECT count(*) FROM "EmailNotifications" WHERE "EventKey"=\'{concurrent_key}\'') == '1',
                'Dos solicitudes concurrentes duplicaron el evento.')
        passed('SMTP', 'Reintentos concurrentes', 'Una transaccion comercial y un evento persistido')

        smtp.fail_delivery = True
        status, page, _ = sender.request('/Orders/Create')
        failed_payload = dict(Form(page).hidden, CustomerId='ALFKI', OrderDate='2026-12-19', ShipName='SMTP failure test')
        failed_key = 'order.created:' + uuid.UUID(failed_payload['operationId']).hex
        require(sender.request('/Orders/Create', failed_payload)[0] == 302, 'El fallo SMTP cancelo la operacion comercial.')
        failure_query = f'SELECT "Status" FROM "EmailNotifications" WHERE "EventKey"=\'{failed_key}\''
        wait_for(lambda: db.sql(failure_query) == 'Failed', 'No se registro la falla de envio.')
        require(db.sql(f'SELECT count(*) FROM orders WHERE order_id=(SELECT "OrderId" FROM "EmailNotifications" WHERE "EventKey"=\'{failed_key}\')') == '1', 'La falla de correo elimino el pedido.')
        passed('SMTP', 'Error temporal del servidor', 'Pedido conservado y falla registrada')
        smtp.fail_delivery = False
        wait_for(lambda: db.sql(failure_query) == 'Sent', 'No se reintento el correo despues de la falla.')
        require(int(db.sql(f'SELECT "AttemptCount" FROM "EmailNotifications" WHERE "EventKey"=\'{failed_key}\'')) >= 2,
                'No se registro el reintento SMTP.')
        passed('SMTP', 'Recuperacion automatica', 'Reintento persistente y entrega tras restablecer el servidor')
        require(admin_browser.request('/Notifications')[0] == 200, 'No abre la vista administrativa de notificaciones.')
        require('AccessDenied' in sender.request('/Notifications')[2].get('Location', ''),
                'El vendedor obtuvo administracion de notificaciones.')
        passed('Autorizacion', 'Estado de notificaciones', 'Vista disponible solo para Administrador')

        # Account lockout is tested on a separate account without MFA to avoid disturbing the MFA checks.
        failed_login = Browser(base)
        for _ in range(5):
            status, _, lock_headers = failed_login.login(reader, 'wrong-password-for-lockout-only')
        require(status == 302 and 'Lockout' in lock_headers.get('Location', ''), 'No se bloqueo la cuenta tras cinco fallos.')
        passed('Identity', 'Cinco contrasenas incorrectas', 'Bloqueo temporal de cinco minutos')

        if not args.skip_crud:
            spec = importlib.util.spec_from_file_location('verify_modules', PROJECT / 'scripts' / 'Verify-Modules.py')
            module = importlib.util.module_from_spec(spec)
            spec.loader.exec_module(module)
            checks = module.Checks(base)
            # Reuse the administrator session already verified with MFA.
            checks.http = admin_browser.http
            try:
                checks.inspect_all()
                checks.scenario()
            finally:
                checks.cleanup()
            passed('Regresion', 'CRUD de los doce modulos', 'Creacion, edicion, validacion, eliminacion y limpieza correctas')

        rows.append(dict(funcionalidad='Google', escenario='Consentimiento real y AspNetUserLogins',
            esperado='Cuenta autorizada, identidad externa persistida y cierre de sesion', obtenido='Pendiente: credenciales Google del usuario',
            evidencia='Prueba manual requerida; el challenge local no acredita un acceso real'))
        rows.append(dict(funcionalidad='SMTP', escenario='Buzon real', esperado='Correo recibido en un buzon real',
            obtenido='Pendiente: credenciales SMTP del usuario', evidencia='El SMTP local acredita protocolo y contenido, no entrega externa'))
        print('RESULTADO: pruebas locales correctas. Google real y buzon real pendientes de configuracion.', flush=True)
    finally:
        if process is not None:
            process.terminate()
            try:
                process.wait(timeout=10)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait(timeout=10)
        smtp.shutdown()
        smtp.server_close()
        db.cleanup()
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps(rows, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


if __name__ == '__main__':
    main()
