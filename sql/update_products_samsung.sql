-- Чистка дублей, обновление описаний, добавление товаров Samsung
-- Дата: 2026-12-07

-- 1) Убираем дубликаты: оставляем товары с id 1-8,
--    заказы, ссылавшиеся на дубль 17, переносим на оригинал 8
UPDATE order_items SET product_id = 8 WHERE product_id = 17;
DELETE FROM products WHERE id BETWEEN 10 AND 17;

-- 2) Исправляем опечатку в названии товара пользователя
UPDATE products SET name = 'Смартфон Samsung Galaxy A56'
WHERE id = 18;

-- 3) Подробные описания существующих товаров
UPDATE products SET description = '6.6" Super AMOLED, 120 Гц · Exynos 1480 · 8/128 ГБ · камера 50+12+5 Мп, OIS · батарея 5000 мА·ч, 25 Вт · IP67 · Android 14, One UI 6.1' WHERE id = 1;
UPDATE products SET description = '6.1" Super Retina XDR, OLED · Apple A18 · 8/128 ГБ · камера 48+12 Мп · батарея до 22 ч видео · USB-C · iOS 18 · Face ID' WHERE id = 2;
UPDATE products SET description = '14" IPS, 1920×1200 · Intel Core Ultra 5 125U · 16/512 ГБ SSD · Intel Graphics · Wi-Fi 6E, Thunderbolt 4 · Windows 11 Pro · 1.41 кг' WHERE id = 3;
UPDATE products SET description = '13.6" Liquid Retina, 2560×1664 · Apple M3 (8 ядер) · 8/256 ГБ SSD · до 18 ч работы · MagSafe 3 · macOS Sequoia · 1.24 кг · безвентиляторный' WHERE id = 4;
UPDATE products SET description = '10.9" Liquid Retina, 2360×1640 · Apple A14 Bionic · 64 ГБ · камера 12 Мп · Touch ID · поддержка Apple Pencil (1 пок.) и клавиатуры · iPadOS' WHERE id = 5;
UPDATE products SET description = '11" IPS, 2880×1800, 144 Гц · Snapdragon 870 · 8/256 ГБ · батарея 8840 мА·ч, 33 Вт · камера 13 Мп · Dolby Vision · Android 14, HyperOS' WHERE id = 6;
UPDATE products SET description = 'вкладыши TWS, чип H2 · активное шумоподавление до 2× сильнее · пространственное аудио · до 6 ч (до 30 ч с кейсом) · IP54 · MagSafe, Lightning/USB-C' WHERE id = 7;
UPDATE products SET description = 'беспроводная, эргономичная · сенсор 8000 DPI (Darkfield, работает на стекле) · 7 кнопок, колёсико MagSpeed · до 70 дней от батареи · USB-C, Bluetooth, приёмник 2.4 ГГц' WHERE id = 8;
UPDATE products SET description = '6.7" Super AMOLED, 120 Гц · Exynos 1580 · 8/128 ГБ · камера 50+12+5 Мп с OIS · батарея 5000 мА·ч, 45 Вт · IP67 · Android 15, One UI 7' WHERE id = 18;

-- 4) Новые товары Samsung
INSERT INTO products (name, description, price, stock_quantity, category_id) VALUES
('Смартфон Samsung Galaxy S24 Ultra',
 '6.8" Dynamic AMOLED 2X, 3120×1440, 120 Гц, 2600 нит · Snapdragon 8 Gen 3 · 12/256 ГБ · камера 200+50+12+10 Мп, 100× Space Zoom, 8K-видео · батарея 5000 мА·ч, 45 Вт · титановый корпус, стилус S Pen · IP68 · Galaxy AI',
 119990.00, 7, 1),
('Смартфон Samsung Galaxy S24',
 '6.2" Dynamic AMOLED 2X, 2340×1080, 120 Гц · Exynos 2400 · 8/128 ГБ · камера 50+12+10 Мп, 30× зум · батарея 4000 мА·ч, 25 Вт · IP68 · Galaxy AI, обновления 7 лет',
 89990.00, 9, 1),
('Смартфон Samsung Galaxy Z Flip5',
 '6.7" Dynamic AMOLED 2X, складной · Snapdragon 8 Gen 2 · 8/256 ГБ · внешний экран 3.4" Flex Window · камера 12+12 Мп · батарея 3700 мА·ч · IPX8 · 187 г',
 99990.00, 5, 1),
('Смартфон Samsung Galaxy A35',
 '6.6" Super AMOLED, 120 Гц · Exynos 1380 · 8/128 ГБ · камера 50+8+5 Мп, OIS · батарея 5000 мА·ч, 25 Вт · IP67 · Samsung Knox Vault · Android 14',
 29990.00, 14, 1),
('Планшет Samsung Galaxy Tab S9',
 '11" Dynamic AMOLED 2X, 2560×1600, 120 Гц · Snapdragon 8 Gen 2 · 12/256 ГБ · стилус S Pen в комплекте · батарея 8400 мА·ч, 45 Вт · IP68 · DeX-режим',
 74990.00, 6, 3),
('Наушники Samsung Galaxy Buds2 Pro',
 'вкладыши TWS · активное шумоподавление, 3 микрофона · звук 24 бит/48 кГц (SSC HiFi) · до 5 ч (до 29 ч с кейсом) · IPX7 · 360-градусное аудио · беспроводная зарядка кейса',
 16990.00, 18, 4),
('Смарт-часы Samsung Galaxy Watch6 Classic',
 '1.5" Super AMOLED, 480×480, всегда включён · вращающийся безель · BioActive Sensor: ЭКГ, давление, пульс, сон, температура · Wear OS + One UI Watch · до 40 ч работы, 5 ATM + IP68 · LTE',
 27990.00, 11, 4);
