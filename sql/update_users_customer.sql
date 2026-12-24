-- Расширение ролей: добавляем покупателя (customer)
ALTER TABLE users DROP CONSTRAINT IF EXISTS users_role_check;
ALTER TABLE users ADD CONSTRAINT users_role_check CHECK (role IN ('admin', 'manager', 'customer'));

-- Тестовый аккаунт покупателя
INSERT INTO users (login, password, role, full_name)
VALUES ('ivan', 'ivan123', 'customer', 'Иванов Иван Иванович')
ON CONFLICT (login) DO NOTHING;
