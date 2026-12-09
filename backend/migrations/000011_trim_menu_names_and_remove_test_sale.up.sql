UPDATE menu_items m
SET name = btrim(m.name), updated_at = now()
WHERE m.name <> btrim(m.name)
  AND NOT EXISTS (
      SELECT 1 FROM menu_items o
      WHERE o.id <> m.id AND o.active AND m.active AND o.name = btrim(m.name)
  );

UPDATE order_items SET name = btrim(name) WHERE name <> btrim(name);
UPDATE sale_items SET name = btrim(name) WHERE name <> btrim(name);

WITH test_sale AS (
    SELECT s.id, s.total_cents
    FROM sales s
    WHERE s.order_id IS NULL
      AND s.table_label = 'Mesa 5'
      AND s.total_cents = 6690
      AND s.created_at >= '2026-12-09 21:00:00+00'
      AND s.created_at <  '2026-12-10 03:00:00+00'
),
single AS (
    SELECT id, total_cents FROM test_sale WHERE (SELECT count(*) FROM test_sale) = 1
),
removed AS (
    DELETE FROM sales WHERE id IN (SELECT id FROM single) RETURNING total_cents
)
INSERT INTO audit_log (action, entity, description, user_id, user_email)
SELECT 'delete', 'sale',
       'removeu a venda de teste da ''Mesa 5'' (R$ 66,90) que ficou após a exclusão do pedido entregue',
       NULL, 'sistema'
FROM removed;
