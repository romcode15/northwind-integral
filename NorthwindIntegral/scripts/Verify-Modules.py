"""Integration checks against a running local Northwind app.

Creates uniquely named temporary records through the public MVC forms and removes
only those records in finally. Requires the example database, not production data.
Uses the Python standard library; never reads or prints the connection secret.
"""
import argparse
import os
from collections import defaultdict
from html import unescape
from html.parser import HTMLParser
from http.cookiejar import CookieJar
from pathlib import Path
import re
import urllib.error
import urllib.parse
import urllib.request
import uuid


class Page(HTMLParser):
    def __init__(self, text):
        super().__init__(convert_charrefs=True)
        self.text = text
        self.tokens = []
        self.rows = []
        self.row = None
        self.cell = None
        self.links = []
        self.hidden = {}
        self.feed(text)

    def handle_starttag(self, tag, attributes):
        attrs = dict(attributes)
        if tag == 'input' and attrs.get('type') == 'hidden' and attrs.get('name'):
            self.hidden[attrs['name']] = attrs.get('value', '')
        if tag == 'input' and attrs.get('name') == '__RequestVerificationToken':
            self.tokens.append(attrs['value'])
        if tag == 'tr':
            key = attrs.get('data-record-key', attrs.get('data-category-id'))
            if key is not None:
                self.row = dict(key=key, text='', links=[], cells=[])
        if tag == 'td' and self.row is not None:
            self.cell = ''
        if tag == 'a' and attrs.get('href'):
            self.links.append(attrs['href'])
            if self.row is not None:
                self.row['links'].append(attrs['href'])

    def handle_endtag(self, tag):
        if tag == 'td' and self.row is not None and self.cell is not None:
            self.row['cells'].append(' '.join(self.cell.split()))
            self.cell = None
        if tag == 'tr' and self.row is not None:
            self.rows.append(self.row)
            self.row = None

    def handle_data(self, data):
        if self.row is not None:
            self.row['text'] += data + ' '
        if self.cell is not None:
            self.cell += data + ' '

    @property
    def total(self):
        match = re.search(r'Total de registros:\s*<strong>(\d+)</strong>', self.text)
        if not match:
            raise AssertionError('El listado no muestra el total de registros.')
        return int(match.group(1))

    @property
    def errors(self):
        return 'field-validation-error' in self.text or 'validation-summary-errors' in self.text

    @property
    def token(self):
        if not self.tokens:
            raise AssertionError('No se encontró el token antiforgery.')
        return self.tokens[0]


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, request, fp, code, message, headers, target):
        return None


class Checks:
    modules = ['Categories','Customers','Employees','Products','Suppliers','Shippers',
               'Regions','Territories','UsStates','Orders','OrderDetails','EmployeeTerritories']
    keynames = {'Categories':['CategoryId'], 'Customers':['CustomerId'], 'Employees':['EmployeeId'],
                'Products':['ProductId'], 'Suppliers':['SupplierId'], 'Shippers':['ShipperId'],
                'Regions':['RegionId'], 'Territories':['TerritoryId'], 'UsStates':['StateId'],
                'Orders':['OrderId'], 'OrderDetails':['OrderId','ProductId'],
                'EmployeeTerritories':['EmployeeId','TerritoryId']}

    def __init__(self, base):
        self.base = base.rstrip('/')
        self.http = urllib.request.build_opener(urllib.request.ProxyHandler({}), urllib.request.HTTPCookieProcessor(CookieJar()), NoRedirect())
        self.fixtures = []
        self.logs = []
        self.results = defaultdict(set)
        self.baseline = {}
        self.marker = 'LAB' + uuid.uuid4().hex[:8].upper()
        self.logs.append('Identificador de los registros temporales: ' + self.marker)

    def request(self, path, fields=None):
        data = None if fields is None else urllib.parse.urlencode(fields).encode()
        request = urllib.request.Request(self.base + path, data=data)
        try:
            response = self.http.open(request,timeout=30)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            return response.status, Page(response.read().decode('utf-8'))

    def log(self, module, feature):
        self.results[module].add(feature)
        line = f'OK | {module} | {feature}'
        self.logs.append(line)
        print(line,flush=True)

    def expect(self, condition, message):
        if not condition:
            raise AssertionError(message)

    def path(self, fixture, action):
        module, keys = fixture['module'], fixture['keys']
        if len(keys) == 1:
            return '/' + module + '/' + action + '/' + urllib.parse.quote(str(next(iter(keys.values()))),safe='')
        query = {key[0].lower() + key[1:]:value for key,value in keys.items()}
        return '/' + module + '/' + action + '?' + urllib.parse.urlencode(query)

    def post(self,path,values):
        status,page = self.request(path)
        self.expect(status == 200,f'GET {path}: HTTP {status}')
        return self.request(path,dict(page.hidden, **values, __RequestVerificationToken=page.token))

    def login(self, email, password):
        status, page = self.post('/Identity/Account/Login', {'Input.Email': email, 'Input.Password': password})
        self.expect(status == 302, 'No se pudo iniciar sesion con la cuenta de pruebas.')

    def inspect_all(self):
        status,home = self.request('/')
        self.expect(status == 200,'La página inicial no está disponible.')
        totals = dict(re.findall(r'data-total-module="([^"]+)">(\d+)</strong>',home.text))
        self.expect(len(totals) == 12,'Faltan indicadores en la página inicial.')
        for module in self.modules:
            self.expect(any(link in ('/' + module,'/' + module + '/Index') for link in home.links),f'Falta navegación a {module}.')
            status,first = self.request('/' + module)
            self.expect(status == 200,f'No abre {module}.')
            self.baseline[module] = first.total
            self.expect(int(totals[module]) == first.total,'El indicador no coincide con el total del listado en ' + module)
            self.log(module,'Indicador principal coherente con el total real')
            self.expect(len(first.rows) == min(5,first.total),f'Cantidad incorrecta de filas en {module}.')
            self.log(module,'Acceso desde la navegación y listado de hasta cinco registros')
            for number in (-3,1,2,999999):
                status,page = self.request('/' + module + '?page=' + str(number))
                self.expect(status == 200 and len(page.rows) <= 5,f'Página {number} incorrecta en {module}.')
                if number == 2 and first.total > 5:
                    self.expect(not set(row['key'] for row in first.rows) & set(row['key'] for row in page.rows),f'Registros repetidos entre páginas en {module}.')
            self.log(module,'Paginación y límites de primera y última página')
            if first.rows:
                for action in ('Details','Edit','Delete'):
                    links = [link for link in first.rows[0]['links'] if '/' + action in link]
                    self.expect(len(links) == 1,f'Falta enlace {action} en {module}.')
                    status,_ = self.request(links[0])
                    self.expect(status == 200,f'No abre {module}/{action}.')
                self.log(module,'Vistas Details, Edit y Delete accesibles')

    def create(self,module,values,invalid=None):
        if invalid is not None:
            status,page = self.post('/' + module + '/Create',dict(values,**invalid))
            self.expect(status == 200 and page.errors,f'La validación del servidor no rechazó datos inválidos en {module}.')
            self.log(module,'Validación del servidor con datos inválidos')
        status,page = self.post('/' + module + '/Create',values)
        self.expect(status == 302,f'No se creó {module}: HTTP {status}, errores={page.errors}.')
        keys = {key:values[key] for key in self.keynames[module] if key in values}
        if len(keys) != len(self.keynames[module]):
            label_field = {'Categories':'CategoryName', 'Suppliers':'CompanyName', 'Shippers':'CompanyName',
                           'Regions':'RegionDescription', 'Employees':'LastName', 'Products':'ProductName',
                           'Orders':None, 'UsStates':'StateName'}[module]
            expected = values[label_field] if label_field else self.marker
            route = '/Products?search=' + urllib.parse.quote(expected) if module == 'Products' else '/' + module + '?page=999999'
            status,last = self.request(route)
            rows = [row for row in last.rows if expected in row['cells']]
            self.expect(len(rows) == 1,f'No se localizó el registro temporal de {module}.')
            keys = {self.keynames[module][0]:rows[0]['key']}
        fixture = dict(module=module,keys=keys,values=dict(values,**keys),deleted=False)
        self.fixtures.append(fixture)
        status,details = self.request(self.path(fixture,'Details'))
        self.expect(status == 200,f'No se pueden consultar los detalles de {module}.')
        self.log(module,'Create persistido y consulta Details')
        return fixture

    def edit(self,fixture,changes,expected=None):
        new_values = dict(fixture['values'],**changes)
        status,page = self.post(self.path(fixture,'Edit'),new_values)
        self.expect(status == 302,f'No se editó {fixture["module"]}: HTTP {status}, errores={page.errors}.')
        fixture['values'] = new_values
        fixture['keys'] = {key:new_values[key] for key in self.keynames[fixture['module']]}
        status,details = self.request(self.path(fixture,'Details'))
        self.expect(status == 200,'El registro editado no se puede consultar.')
        if expected is not None:
            self.expect(expected in unescape(details.text),f'El cambio no se persistió en {fixture["module"]}.')
        self.log(fixture['module'],'Edit persistido')

    def duplicate(self,fixture):
        status,page = self.post('/' + fixture['module'] + '/Create',fixture['values'])
        self.expect(status == 200 and page.errors,'Se aceptó una clave duplicada en ' + fixture['module'])
        self.log(fixture['module'],'Rechazo de clave duplicada')

    def restricted_delete(self,fixture):
        status,page = self.post(self.path(fixture,'Delete'),fixture['keys'])
        self.expect(status == 200 and page.errors,'Se eliminó un registro temporal con dependencias en ' + fixture['module'])
        status,_ = self.request(self.path(fixture,'Details'))
        self.expect(status == 200,'El registro con relaciones no se conservó.')
        self.log(fixture['module'],'Delete restringido por relaciones sin perder el registro')

    def delete(self,fixture):
        if fixture['deleted']:
            return
        status,page = self.post(self.path(fixture,'Delete'),fixture['keys'])
        self.expect(status == 302,f'No se pudo retirar el registro temporal de {fixture["module"]} {fixture["keys"]}.')
        fixture['deleted'] = True
        status,_ = self.request(self.path(fixture,'Details'))
        self.expect(status == 404,'El registro temporal eliminado sigue existiendo.')
        self.log(fixture['module'],'Delete persistido y limpieza del registro temporal')

    def scenario(self):
        m = self.marker
        category = self.create('Categories',dict(CategoryName=m,Description=m),dict(CategoryName=''))
        status,home = self.request('/')
        totals = dict(re.findall(r'data-total-module="([^"]+)">(\d+)</strong>',home.text))
        self.expect(status == 200 and int(totals['Categories']) == self.baseline['Categories'] + 1,'El indicador de categorías no se actualizó después de crear.')
        self.log('Categories','Indicador actualizado después de crear y volver al inicio')
        supplier = self.create('Suppliers',dict(CompanyName=m,Phone='+593 999999999'),dict(CompanyName=''))
        shipper = self.create('Shippers',dict(CompanyName=m,Phone='+593 999999999'),dict(CompanyName=''))
        region = self.create('Regions',dict(RegionDescription=m),dict(RegionDescription=''))
        employee = self.create('Employees',dict(FirstName='Lab',LastName=m),dict(LastName=''))
        customer = self.create('Customers',dict(CustomerId='Z'+uuid.uuid4().hex[:4].upper(),CompanyName=m),dict(CompanyName=''))
        product = self.create('Products',dict(ProductName=m,SupplierId=supplier['keys']['SupplierId'],CategoryId=category['keys']['CategoryId'],UnitPrice='12.50',UnitsInStock='10',UnitsOnOrder='0',ReorderLevel='1',Discontinued='false'),dict(UnitPrice='-1'))
        territory = self.create('Territories',dict(TerritoryId=m,TerritoryDescription=m,RegionId=region['keys']['RegionId']),dict(RegionId='32767'))
        order = self.create('Orders',dict(CustomerId=customer['keys']['CustomerId'],EmployeeId=employee['keys']['EmployeeId'],ShipVia=shipper['keys']['ShipperId'],OrderDate='2026-11-30',RequiredDate='2026-12-05',Freight='3.20',ShipName=m),dict(Freight='-1'))
        state = self.create('UsStates',dict(StateName=m,StateAbbr='ZZ',StateRegion='Laboratorio'),dict(StateAbbr='TOOLONG'))
        detail = self.create('OrderDetails',dict(OrderId=order['keys']['OrderId'],ProductId=product['keys']['ProductId'],UnitPrice='12.50',Quantity='2',Discount='0.100'),dict(Quantity='0'))
        assignment = self.create('EmployeeTerritories',dict(EmployeeId=employee['keys']['EmployeeId'],TerritoryId=territory['keys']['TerritoryId']),dict(EmployeeId='32767'))

        self.edit(category,dict(Description='Actualizado'),expected='Actualizado')
        self.edit(supplier,dict(ContactName='Actualizado'),expected='Actualizado')
        self.edit(shipper,dict(Phone='+593 988888888'),expected='+593 988888888')
        self.edit(region,dict(RegionDescription=m+' edit'),expected=m+' edit')
        self.edit(employee,dict(Title='Actualizado'),expected='Actualizado')
        self.edit(customer,dict(ContactName='Actualizado'),expected='Actualizado')
        self.edit(product,dict(UnitPrice='20.25'),expected='20.25')
        self.edit(territory,dict(TerritoryDescription=m+' edit'),expected=m+' edit')
        self.edit(order,dict(Freight='4.50'),expected='4.50')
        self.edit(state,dict(StateRegion='Actualizado'),expected='Actualizado')
        self.edit(detail,dict(Quantity='3'))

        for fixture in (customer,territory,detail,assignment):
            self.duplicate(fixture)
        for fixture in (category,supplier,shipper,region,employee,customer,product,territory,order):
            self.restricted_delete(fixture)

        # Move a composite key, then verify that the old key is gone.
        product2 = self.create('Products',dict(ProductName=m+' B',SupplierId=supplier['keys']['SupplierId'],CategoryId=category['keys']['CategoryId'],UnitPrice='6.00',Discontinued='false'))
        old_detail_path = self.path(detail,'Details')
        self.edit(detail,dict(ProductId=product2['keys']['ProductId']))
        self.expect(self.request(old_detail_path)[0] == 404,'La clave compuesta anterior de OrderDetails sigue existiendo.')
        self.log('OrderDetails','Cambio transaccional de clave compuesta; desaparece la clave anterior')
        territory2 = self.create('Territories',dict(TerritoryId=m+'B',TerritoryDescription=m+' B',RegionId=region['keys']['RegionId']))
        old_assignment_path = self.path(assignment,'Details')
        self.edit(assignment,dict(TerritoryId=territory2['keys']['TerritoryId']))
        self.expect(self.request(old_assignment_path)[0] == 404,'La clave compuesta anterior de EmployeeTerritories sigue existiendo.')
        self.log('EmployeeTerritories','Cambio transaccional de clave compuesta; desaparece la clave anterior')

        # A conflicting new key must retain both existing records.
        collision_detail = self.create('OrderDetails',dict(OrderId=order['keys']['OrderId'],ProductId=product['keys']['ProductId'],UnitPrice='1.00',Quantity='1',Discount='0'))
        collision_assignment = self.create('EmployeeTerritories',dict(EmployeeId=employee['keys']['EmployeeId'],TerritoryId=territory['keys']['TerritoryId']))
        for original,collision in ((detail,collision_detail),(assignment,collision_assignment)):
            values = dict(original['values'],**collision['keys'])
            status,page = self.post(self.path(original,'Edit'),values)
            self.expect(status == 200 and page.errors,'Se aceptó una clave compuesta de destino duplicada.')
            self.expect(self.request(self.path(original,'Details'))[0] == 200,'Se perdió el registro original al rechazar el cambio de clave.')
            self.expect(self.request(self.path(collision,'Details'))[0] == 200,'Se perdió el registro de destino al rechazar el cambio de clave.')
            self.log(original['module'],'Rechazo de cambio a clave compuesta duplicada sin pérdida de datos')

        # A self-referencing supervisor must be rejected.
        status,page = self.post(self.path(employee,'Edit'),dict(employee['values'],ReportsTo=employee['keys']['EmployeeId']))
        self.expect(status == 200 and page.errors,'Se aceptó un empleado como su propio supervisor.')
        self.log('Employees','Rechazo de ciclo en la jerarquía de supervisores')
        status,page = self.post(self.path(order,'Edit'),dict(order['values'],RequiredDate='2026-11-01'))
        self.expect(status == 200 and page.errors,'Se aceptó fecha requerida anterior al pedido.')
        self.log('Orders','Validación de coherencia entre fechas')

    def cleanup(self):
        priority = ['OrderDetails','EmployeeTerritories','Orders','Products','Territories',
                    'Customers','Employees','Suppliers','Shippers','Regions','UsStates','Categories']
        failures = []
        for module in priority:
            for fixture in self.fixtures:
                if fixture['module'] == module and not fixture['deleted']:
                    try:
                        self.delete(fixture)
                    except Exception as error:
                        failures.append(str(error))
        for module,total in self.baseline.items():
            status,page = self.request('/' + module)
            if status == 200 and page.total == total:
                self.log(module,'Total original conservado después de las pruebas')
            else:
                failures.append('El total final difiere del inicial en ' + module)
        if self.baseline:
            status,home = self.request('/')
            totals = dict(re.findall(r'data-total-module="([^"]+)">(\d+)</strong>',home.text))
            for module,total in self.baseline.items():
                if status == 200 and int(totals.get(module,-1)) == total:
                    self.log(module,'Indicador principal actualizado después de eliminar')
                else:
                    failures.append('El indicador final difiere del total en ' + module)
        if failures:
            raise AssertionError('\n'.join(failures))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--base-url',default='http://127.0.0.1:5186')
    parser.add_argument('--report',type=Path)
    args = parser.parse_args()
    url = urllib.parse.urlparse(args.base_url)
    if url.hostname not in ('localhost','127.0.0.1','::1'):
        parser.error('Estas pruebas están limitadas a una aplicación local de laboratorio.')
    checks = Checks(args.base_url)
    failure = None
    try:
        email, password = os.environ.get('NORTHWIND_TEST_EMAIL'), os.environ.get('NORTHWIND_TEST_PASSWORD')
        if email and password:
            checks.login(email, password)
        checks.inspect_all()
        checks.scenario()
    except Exception as error:
        failure = error
    finally:
        try:
            checks.cleanup()
        except Exception as error:
            failure = RuntimeError(f'{failure or ""}\nLimpieza: {error}')
    if failure:
        checks.logs.append('FALLO: ' + str(failure))
        print(checks.logs[-1],flush=True)
    else:
        checks.logs.append('RESULTADO: correctos los doce módulos; retirados todos los registros temporales.')
        print(checks.logs[-1],flush=True)
    checks.logs.append('Las secuencias pueden presentar saltos normales por la creación y eliminación de registros temporales.')
    if args.report:
        args.report.parent.mkdir(parents=True,exist_ok=True)
        args.report.write_text('\n'.join(checks.logs)+'\n',encoding='utf-8')
    if failure:
        raise SystemExit(1)


if __name__ == '__main__':
    main()
