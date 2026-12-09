ALTER TABLE orders ADD COLUMN idempotency_key TEXT;
CREATE UNIQUE INDEX idx_orders_idempotency_key ON orders (idempotency_key) WHERE idempotency_key IS NOT NULL;

ALTER TABLE sales ADD COLUMN idempotency_key TEXT;
CREATE UNIQUE INDEX idx_sales_idempotency_key ON sales (idempotency_key) WHERE idempotency_key IS NOT NULL;
