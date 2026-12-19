CREATE OR REPLACE FUNCTION pg_temp.rnd(p_key text)
RETURNS double precision
LANGUAGE sql
IMMUTABLE
AS $$
    SELECT ('x' || substr(md5(p_key), 1, 8))::bit(32)::bigint / 4294967296.0;
$$;

INSERT INTO categories (name, active) VALUES
    ('Eletrônicos', true),
    ('Informática', true),
    ('Escritório', true),
    ('Casa e Cozinha', true),
    ('Acessórios', true);

INSERT INTO products (category_id, sku, name, price, stock_quantity, min_stock, active, created_at, updated_at)
SELECT c.id, v.sku, v.name, v.price, v.stock, v.min_stock, v.active,
       now() - interval '400 days',
       CASE WHEN v.active THEN now() - interval '400 days' ELSE now() - interval '30 days' END
FROM (VALUES
    ('Eletrônicos', 'ELE-001', 'Smart TV 50 polegadas', 2899.90, 2, 5, true),
    ('Eletrônicos', 'ELE-002', 'Soundbar 2.1', 899.00, 35, 5, true),
    ('Eletrônicos', 'ELE-003', 'Fone Bluetooth', 249.90, 120, 15, true),
    ('Eletrônicos', 'ELE-004', 'Caixa de Som Portátil', 329.90, 80, 10, true),
    ('Eletrônicos', 'ELE-005', 'Smartwatch', 1199.00, 25, 5, true),
    ('Eletrônicos', 'ELE-006', 'Tablet 10 polegadas', 1599.00, 18, 4, true),
    ('Eletrônicos', 'ELE-007', 'Carregador Turbo', 89.90, 200, 20, true),
    ('Eletrônicos', 'ELE-008', 'Power Bank 10000mAh', 159.90, 90, 10, true),
    ('Eletrônicos', 'ELE-009', 'Câmera de Segurança Wi-Fi', 279.90, 12, 5, false),
    ('Eletrônicos', 'ELE-010', 'Assistente Virtual Smart', 399.00, 1, 3, false),
    ('Informática', 'INF-001', 'Notebook 14 polegadas', 3499.00, 0, 3, true),
    ('Informática', 'INF-002', 'Monitor 24 polegadas', 999.99, 1, 1, true),
    ('Informática', 'INF-003', 'Teclado Mecânico', 349.90, 60, 8, true),
    ('Informática', 'INF-004', 'Mouse sem Fio', 79.90, 250, 25, true),
    ('Informática', 'INF-005', 'SSD 1TB', 449.90, 45, 8, true),
    ('Informática', 'INF-006', 'Memória RAM 16GB', 299.90, 70, 10, true),
    ('Informática', 'INF-007', 'Webcam Full HD', 229.90, 0, 2, true),
    ('Informática', 'INF-008', 'Roteador Wi-Fi 6', 459.90, 30, 5, true),
    ('Informática', 'INF-009', 'HD Externo 2TB', 499.99, 40, 6, true),
    ('Informática', 'INF-010', 'Hub USB-C 7 em 1', 149.90, 5, 5, true),
    ('Escritório', 'ESC-001', 'Cadeira Ergonômica', 1299.00, 3, 3, true),
    ('Escritório', 'ESC-002', 'Mesa para Escritório', 500.00, 22, 4, true),
    ('Escritório', 'ESC-003', 'Luminária LED de Mesa', 119.90, 75, 10, true),
    ('Escritório', 'ESC-004', 'Organizador de Mesa', 49.90, 140, 15, true),
    ('Escritório', 'ESC-005', 'Caderno Universitário', 24.90, 400, 50, true),
    ('Escritório', 'ESC-006', 'Caneta Esferográfica (cx 50)', 39.90, 180, 20, true),
    ('Escritório', 'ESC-007', 'Papel A4 (resma)', 32.90, 350, 40, true),
    ('Escritório', 'ESC-008', 'Grampeador', 29.90, 110, 10, true),
    ('Escritório', 'ESC-009', 'Quadro Branco 90x60', 189.90, 28, 5, true),
    ('Escritório', 'ESC-010', 'Clipes (cx 100)', 4.99, 500, 60, true),
    ('Casa e Cozinha', 'CAS-001', 'Air Fryer 4L', 549.90, 4, 5, true),
    ('Casa e Cozinha', 'CAS-002', 'Cafeteira Elétrica', 199.90, 55, 8, true),
    ('Casa e Cozinha', 'CAS-003', 'Liquidificador', 179.90, 48, 8, true),
    ('Casa e Cozinha', 'CAS-004', 'Jogo de Panelas', 459.90, 26, 5, true),
    ('Casa e Cozinha', 'CAS-005', 'Aspirador Robô', 1499.00, 1, 2, true),
    ('Casa e Cozinha', 'CAS-006', 'Ventilador de Mesa', 149.90, 64, 10, true),
    ('Casa e Cozinha', 'CAS-007', 'Micro-ondas 20L', 649.90, 20, 4, true),
    ('Casa e Cozinha', 'CAS-008', 'Sanduicheira', 99.90, 85, 10, true),
    ('Casa e Cozinha', 'CAS-009', 'Chaleira Elétrica', 129.90, 58, 8, true),
    ('Casa e Cozinha', 'CAS-010', 'Purificador de Água', 699.00, 15, 3, true),
    ('Acessórios', 'ACE-001', 'Mochila para Notebook', 189.90, 66, 10, true),
    ('Acessórios', 'ACE-002', 'Capa para Celular', 39.90, 300, 30, true),
    ('Acessórios', 'ACE-003', 'Película de Vidro', 19.90, 450, 50, true),
    ('Acessórios', 'ACE-004', 'Suporte para Notebook', 99.90, 95, 10, true),
    ('Acessórios', 'ACE-005', 'Cabo USB-C 2m', 34.90, 380, 40, true),
    ('Acessórios', 'ACE-006', 'Mousepad Gamer', 59.90, 150, 15, true),
    ('Acessórios', 'ACE-007', 'Adaptador HDMI', 49.90, 170, 20, true),
    ('Acessórios', 'ACE-008', 'Fone com Fio', 29.90, 0, 10, false),
    ('Acessórios', 'ACE-009', 'Bolsa Térmica', 79.90, 72, 10, true),
    ('Acessórios', 'ACE-010', 'Chaveiro Rastreador', 149.90, 6, 8, true)
) AS v(category, sku, name, price, stock, min_stock, active)
JOIN categories c ON c.name = v.category;

INSERT INTO customers (name, document, email, phone, active, created_at, updated_at)
SELECT
    CASE WHEN g % 10 = 0
        THEN (ARRAY['Comercial', 'Distribuidora', 'Papelaria', 'Mercado', 'Soluções', 'Tecnologia'])[1 + (g / 10) % 6]
             || ' ' || n.last1 || ' Ltda'
        ELSE n.first || ' ' || n.last1 || ' ' || n.last2
    END,
    CASE WHEN g % 10 = 0
        THEN lpad((11111111000100 + g::bigint * 9973)::text, 14, '0')
        ELSE lpad((10000000000 + g::bigint * 89123)::text, 11, '0')
    END,
    CASE
        WHEN g % 15 = 0 THEN NULL
        WHEN g % 10 = 0 THEN 'contato' || g || '@empresa.com.br'
        ELSE translate(lower(n.first || '.' || n.last1), 'áàâãéêíóôõúç', 'aaaaeeiooouc') || g || '@email.com'
    END,
    CASE WHEN g % 8 = 0
        THEN NULL
        ELSE '(' || (ARRAY['11', '21', '31', '41', '51', '61', '71', '81'])[1 + g % 8] || ') 9'
             || substr(lpad((g::bigint * 48271 % 100000000)::text, 8, '0'), 1, 4) || '-'
             || substr(lpad((g::bigint * 48271 % 100000000)::text, 8, '0'), 5, 4)
    END,
    g % 12 <> 0,
    now() - interval '420 days' + (g % 30) * interval '1 day',
    CASE WHEN g % 12 = 0 THEN now() - interval '20 days' ELSE now() - interval '420 days' + (g % 30) * interval '1 day' END
FROM generate_series(1, 120) g
CROSS JOIN LATERAL (
    SELECT
        (ARRAY['Ana', 'Bruno', 'Carla', 'Diego', 'Eduarda', 'Felipe', 'Gabriela', 'Henrique', 'Isabela', 'João',
               'Larissa', 'Marcos', 'Natália', 'Otávio', 'Paula', 'Rafael', 'Sofia', 'Thiago', 'Vanessa', 'Wesley'])[1 + (g - 1) % 20] AS first,
        (ARRAY['Silva', 'Santos', 'Oliveira', 'Souza', 'Lima', 'Pereira', 'Costa', 'Rodrigues', 'Almeida', 'Nascimento',
               'Carvalho', 'Ribeiro', 'Gomes', 'Martins', 'Araújo'])[1 + (g * 7) % 15] AS last1,
        (ARRAY['Silva', 'Santos', 'Oliveira', 'Souza', 'Lima', 'Pereira', 'Costa', 'Rodrigues', 'Almeida', 'Nascimento',
               'Carvalho', 'Ribeiro', 'Gomes', 'Martins', 'Araújo'])[1 + (g * 11 + 3) % 15] AS last2
) n;

CREATE TEMP TABLE seed_customers AS
SELECT id,
       active,
       row_number() OVER (ORDER BY id) AS rn,
       row_number() OVER (PARTITION BY active ORDER BY id) AS arn
FROM customers;

CREATE TEMP TABLE seed_orders AS
SELECT
    g AS n,
    floor(364 * power(pg_temp.rnd('date-' || g), 1.3))::int + 1 AS offset_days,
    pg_temp.rnd('hour-' || g) AS r_hour,
    pg_temp.rnd('customer-' || g) AS r_customer,
    pg_temp.rnd('status-' || g) AS r_status,
    pg_temp.rnd('cancel-' || g) AS r_cancel,
    pg_temp.rnd('user-' || g) AS r_user,
    1 + floor(power(pg_temp.rnd('items-' || g), 1.5) * 5)::int AS item_count,
    pg_temp.rnd('confirm-' || g) AS r_confirm,
    pg_temp.rnd('cancel-delay-' || g) AS r_cancel_delay
FROM generate_series(1, 1000) g;

ALTER TABLE seed_orders
    ADD COLUMN order_date timestamptz,
    ADD COLUMN status varchar(20),
    ADD COLUMN confirmed_before_cancel boolean NOT NULL DEFAULT false,
    ADD COLUMN customer_id bigint,
    ADD COLUMN user_id bigint,
    ADD COLUMN confirmed_at timestamptz,
    ADD COLUMN cancelled_at timestamptz;

UPDATE seed_orders
SET order_date = date_trunc('day', now())
                 - offset_days * interval '1 day'
                 + (8 * 3600 + floor(r_hour * 12 * 3600)) * interval '1 second',
    status = CASE
        WHEN offset_days <= 15 AND r_status < 0.4 THEN 'PENDING'
        WHEN r_status < 0.12 THEN 'CANCELLED'
        ELSE 'CONFIRMED'
    END,
    confirmed_before_cancel = r_status < 0.12 AND r_cancel < 0.5,
    user_id = CASE
        WHEN r_user < 0.6 THEN (SELECT id FROM users WHERE email = 'operador@aquila.local')
        ELSE (SELECT id FROM users WHERE email = 'admin@aquila.local')
    END;

UPDATE seed_orders o
SET customer_id = c.id
FROM seed_customers c
WHERE o.offset_days >= 30
  AND c.rn = 1 + floor(power(o.r_customer, 1.8) * (SELECT count(*) FROM seed_customers));

UPDATE seed_orders o
SET customer_id = c.id
FROM seed_customers c
WHERE o.offset_days < 30
  AND c.active
  AND c.arn = 1 + floor(power(o.r_customer, 1.8) * (SELECT count(*) FROM seed_customers WHERE active));

UPDATE seed_orders
SET confirmed_at = CASE
        WHEN status = 'CONFIRMED' OR (status = 'CANCELLED' AND confirmed_before_cancel)
        THEN least(order_date + (5 + floor(r_confirm * 600)) * interval '1 minute', now())
    END;

UPDATE seed_orders
SET cancelled_at = least(coalesce(confirmed_at, order_date) + (1 + floor(r_cancel_delay * 7)) * interval '1 day', now())
WHERE status = 'CANCELLED';

INSERT INTO seed_orders (n, offset_days, item_count, order_date, status, customer_id, user_id, confirmed_at)
SELECT e.n,
       e.offset_days,
       0,
       date_trunc('day', now()) - e.offset_days * interval '1 day' + interval '10 hours',
       e.status,
       (SELECT id FROM seed_customers WHERE active AND arn = 1),
       (SELECT id FROM users WHERE email = 'admin@aquila.local'),
       CASE WHEN e.status = 'CONFIRMED'
            THEN date_trunc('day', now()) - e.offset_days * interval '1 day' + interval '10 hours 30 minutes'
       END
FROM (VALUES
    (1001, 3, 'CONFIRMED'),
    (1002, 2, 'CONFIRMED'),
    (1003, 2, 'CONFIRMED'),
    (1004, 1, 'CONFIRMED'),
    (1005, 1, 'PENDING'),
    (1006, 1, 'PENDING'),
    (1007, 1, 'PENDING')
) AS e(n, offset_days, status);

CREATE TEMP TABLE seed_order_ids AS
SELECT n, (SELECT coalesce(max(id), 0) FROM orders) + n AS id
FROM seed_orders;

INSERT INTO orders (id, customer_id, user_id, order_date, status, subtotal, discount, total, confirmed_at, cancelled_at)
OVERRIDING SYSTEM VALUE
SELECT i.id, o.customer_id, o.user_id, o.order_date, o.status, 0, 0, 0, o.confirmed_at, o.cancelled_at
FROM seed_orders o
JOIN seed_order_ids i ON i.n = o.n
ORDER BY o.n;

SELECT setval(pg_get_serial_sequence('orders', 'id'), (SELECT max(id) FROM orders));

INSERT INTO order_items (order_id, product_id, quantity, unit_price)
SELECT picked.order_id,
       picked.product_id,
       1 + floor(power(pg_temp.rnd('qty-' || picked.n || '-' || picked.sku), 2.2) * 5)::int,
       round(picked.price * (1 - 0.08 * picked.offset_days / 365.0), 2)
FROM (
    SELECT i.id AS order_id,
           o.n,
           o.offset_days,
           o.item_count,
           p.id AS product_id,
           p.sku,
           p.price,
           row_number() OVER (
               PARTITION BY o.n
               ORDER BY -ln(greatest(pg_temp.rnd('pick-' || o.n || '-' || p.sku), 1e-9))
                        / ((0.5 + 2 * pg_temp.rnd('popularity-' || p.sku)) * (1 + 300 / (p.price + 100)))
           ) AS position
    FROM seed_orders o
    JOIN seed_order_ids i ON i.n = o.n
    JOIN products p ON (o.status = 'PENDING' AND p.active)
                    OR (o.status <> 'PENDING' AND (p.active OR o.offset_days >= 30))
    WHERE o.item_count > 0
) picked
WHERE picked.position <= picked.item_count;

INSERT INTO order_items (order_id, product_id, quantity, unit_price)
SELECT i.id, p.id, e.quantity, p.price
FROM (VALUES
    (1001, 'INF-009', 1),
    (1002, 'ESC-002', 1),
    (1003, 'INF-002', 1),
    (1004, 'ESC-002', 2),
    (1005, 'INF-001', 1),
    (1006, 'INF-002', 1),
    (1007, 'INF-002', 1)
) AS e(n, sku, quantity)
JOIN seed_order_ids i ON i.n = e.n
JOIN products p ON p.sku = e.sku;

UPDATE orders o
SET subtotal = t.subtotal,
    discount = fn_calculate_discount(t.subtotal),
    total = fn_calculate_total(t.subtotal)
FROM (
    SELECT oi.order_id, sum(oi.line_total) AS subtotal
    FROM order_items oi
    JOIN seed_order_ids i ON i.id = oi.order_id
    GROUP BY oi.order_id
) t
WHERE o.id = t.order_id;

INSERT INTO stock_movements (product_id, order_id, type, quantity, created_at)
SELECT oi.product_id, oi.order_id, 'SALE_OUT', oi.quantity, o.confirmed_at
FROM order_items oi
JOIN orders o ON o.id = oi.order_id
JOIN seed_order_ids i ON i.id = o.id
WHERE o.confirmed_at IS NOT NULL;

INSERT INTO stock_movements (product_id, order_id, type, quantity, created_at)
SELECT oi.product_id, oi.order_id, 'CANCEL_IN', oi.quantity, o.cancelled_at
FROM order_items oi
JOIN orders o ON o.id = oi.order_id
JOIN seed_order_ids i ON i.id = o.id
WHERE o.status = 'CANCELLED'
  AND o.confirmed_at IS NOT NULL;

INSERT INTO stock_movements (product_id, order_id, type, quantity, created_at)
SELECT p.id, NULL, 'ADJUSTMENT', b.initial_quantity, now() - interval '400 days'
FROM products p
CROSS JOIN LATERAL (
    SELECT p.stock_quantity
           + coalesce(sum(m.quantity) FILTER (WHERE m.type = 'SALE_OUT'), 0)
           - coalesce(sum(m.quantity) FILTER (WHERE m.type = 'CANCEL_IN'), 0) AS initial_quantity
    FROM stock_movements m
    WHERE m.product_id = p.id
) b
WHERE b.initial_quantity > 0;

SELECT fn_allocate_order_discount(o.id)
FROM orders o
JOIN seed_order_ids i ON i.id = o.id
WHERE o.status <> 'PENDING';

DROP TABLE seed_order_ids;
DROP TABLE seed_orders;
DROP TABLE seed_customers;
DROP FUNCTION pg_temp.rnd(text);
