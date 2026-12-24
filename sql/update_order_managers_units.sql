BEGIN;

ALTER TABLE orders ADD COLUMN IF NOT EXISTS manager_id integer REFERENCES users(id) ON DELETE SET NULL;
CREATE INDEX IF NOT EXISTS idx_orders_manager_id ON orders(manager_id);

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = current_schema()
        AND table_name = 'customers' AND column_name = 'manager_id') THEN
        UPDATE orders o SET manager_id = c.manager_id
        FROM customers c JOIN users u ON u.id = c.manager_id AND u.role = 'manager'
        WHERE o.customer_id = c.id AND o.manager_id IS NULL;
        ALTER TABLE customers DROP COLUMN manager_id;
    END IF;
END $$;

ALTER TABLE products ADD COLUMN IF NOT EXISTS unit varchar(20) NOT NULL DEFAULT 'шт.';
ALTER TABLE order_items ADD COLUMN IF NOT EXISTS unit varchar(20);

UPDATE order_items oi SET unit = p.unit FROM products p
WHERE p.id = oi.product_id AND oi.unit IS NULL;
ALTER TABLE order_items ALTER COLUMN unit SET DEFAULT 'шт.';
ALTER TABLE order_items ALTER COLUMN unit SET NOT NULL;

COMMIT;
