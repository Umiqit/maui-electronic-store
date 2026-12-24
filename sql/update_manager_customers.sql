-- Миграция: личные кабинеты, регистрация, привязка клиентов к менеджерам
-- Дата: 2026-12-07

-- Пользователи: контакты для личного кабинета и регистрации
ALTER TABLE users
    ADD COLUMN IF NOT EXISTS phone varchar(20),
    ADD COLUMN IF NOT EXISTS email varchar(120);

-- Покупатели: привязка к аккаунту приложения (один аккаунт = один профиль покупателя)
ALTER TABLE customers
    ADD COLUMN IF NOT EXISTS user_id integer,
    ADD COLUMN IF NOT EXISTS manager_id integer;

-- Профиль покупателя принадлежит одному аккаунту
CREATE UNIQUE INDEX IF NOT EXISTS idx_customers_user_id ON customers(user_id);

-- Ответственный менеджер (кто работал с клиентом)
ALTER TABLE customers
    ADD CONSTRAINT customers_user_id_fkey FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE SET NULL;

ALTER TABLE customers
    ADD CONSTRAINT customers_manager_id_fkey FOREIGN KEY (manager_id) REFERENCES users(id) ON DELETE SET NULL;

-- Существующие аккаунты покупателей связываем с их профилями по логину
UPDATE customers c SET user_id = u.id FROM users u WHERE u.login = 'ivan' AND c.name ILIKE '%Иван%';
UPDATE customers c SET user_id = u.id FROM users u WHERE c.user_id IS NULL AND u.login = 'ivan';

-- Текущему менеджеру привяжем всех клиентов, с которыми он уже работал
-- (клиенты, у которых есть заказы)
UPDATE customers c SET manager_id = (SELECT id FROM users WHERE role = 'manager' ORDER BY id LIMIT 1)
WHERE c.manager_id IS NULL AND EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.id);
