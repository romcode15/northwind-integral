-- Ejecutar en la base northwind_integral. Consultas de solo lectura.

SELECT 'categories' AS tabla, COUNT(*) AS registros FROM public.categories
UNION ALL
SELECT 'customers' AS tabla, COUNT(*) AS registros FROM public.customers
UNION ALL
SELECT 'employees' AS tabla, COUNT(*) AS registros FROM public.employees
UNION ALL
SELECT 'products' AS tabla, COUNT(*) AS registros FROM public.products
UNION ALL
SELECT 'suppliers' AS tabla, COUNT(*) AS registros FROM public.suppliers
UNION ALL
SELECT 'shippers' AS tabla, COUNT(*) AS registros FROM public.shippers
UNION ALL
SELECT 'region' AS tabla, COUNT(*) AS registros FROM public.region
UNION ALL
SELECT 'territories' AS tabla, COUNT(*) AS registros FROM public.territories
UNION ALL
SELECT 'us_states' AS tabla, COUNT(*) AS registros FROM public.us_states
UNION ALL
SELECT 'orders' AS tabla, COUNT(*) AS registros FROM public.orders
UNION ALL
SELECT 'order_details' AS tabla, COUNT(*) AS registros FROM public.order_details
UNION ALL
SELECT 'employee_territories' AS tabla, COUNT(*) AS registros FROM public.employee_territories
ORDER BY tabla;

-- Claves primarias, incluidas las compuestas, y restricciones de relacion.
SELECT conrelid::regclass::text AS tabla,
       conname AS restriccion,
       pg_get_constraintdef(oid) AS definicion
FROM pg_constraint
WHERE connamespace = 'public'::regnamespace
  AND contype IN ('p', 'f')
ORDER BY tabla, contype, conname;

-- Columnas cuyo identificador es generado por PostgreSQL.
SELECT table_name, column_name, is_identity, identity_generation
FROM information_schema.columns
WHERE table_schema = 'public' AND is_identity = 'YES'
ORDER BY table_name, ordinal_position;
