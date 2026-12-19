CREATE OR REPLACE FUNCTION fn_business_date(p_moment timestamptz)
RETURNS date
LANGUAGE sql
IMMUTABLE
PARALLEL SAFE
AS $$
    SELECT (p_moment AT TIME ZONE 'America/Sao_Paulo')::date;
$$;

CREATE OR REPLACE FUNCTION fn_allocate_order_discount(p_order_id bigint)
RETURNS void
LANGUAGE sql
AS $$
    WITH shares AS (
        SELECT oi.id,
               o.discount,
               CASE WHEN o.subtotal > 0 THEN o.discount * oi.line_total / o.subtotal ELSE 0 END AS exact_share
        FROM order_items oi
        JOIN orders o ON o.id = oi.order_id
        WHERE oi.order_id = p_order_id
    ),
    truncated AS (
        SELECT id, discount, exact_share, trunc(exact_share, 2) AS base_share
        FROM shares
    ),
    ranked AS (
        SELECT id,
               base_share,
               row_number() OVER (ORDER BY exact_share - base_share DESC, id) AS position,
               round((discount - sum(base_share) OVER ()) * 100)::int AS missing_cents
        FROM truncated
    )
    UPDATE order_items oi
    SET discount_amount = r.base_share + CASE WHEN r.position <= r.missing_cents THEN 0.01 ELSE 0 END
    FROM ranked r
    WHERE oi.id = r.id;
$$;

CREATE OR REPLACE PROCEDURE sp_confirm_order(p_order_id bigint)
LANGUAGE plpgsql
AS $$
DECLARE
    v_order orders%ROWTYPE;
    v_customer_active boolean;
    v_item record;
BEGIN
    SELECT * INTO v_order
    FROM orders
    WHERE id = p_order_id
    FOR UPDATE;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Pedido % não encontrado.', p_order_id
            USING ERRCODE = 'AQ001';
    END IF;

    IF v_order.status <> 'PENDING' THEN
        RAISE EXCEPTION 'Somente pedidos pendentes podem ser confirmados. Status atual: %.', v_order.status
            USING ERRCODE = 'AQ002';
    END IF;

    SELECT active INTO v_customer_active
    FROM customers
    WHERE id = v_order.customer_id
    FOR SHARE;

    IF NOT v_customer_active THEN
        RAISE EXCEPTION 'O cliente do pedido % está inativo.', p_order_id
            USING ERRCODE = 'AQ004';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM order_items WHERE order_id = p_order_id) THEN
        RAISE EXCEPTION 'O pedido % não possui itens.', p_order_id
            USING ERRCODE = 'AQ003';
    END IF;

    FOR v_item IN
        SELECT p.id, p.name, p.active, p.stock_quantity, oi.quantity
        FROM products p
        JOIN order_items oi ON oi.product_id = p.id
        WHERE oi.order_id = p_order_id
        ORDER BY p.id
        FOR UPDATE OF p
    LOOP
        IF NOT v_item.active THEN
            RAISE EXCEPTION 'O produto "%" está inativo.', v_item.name
                USING ERRCODE = 'AQ005';
        END IF;

        IF v_item.stock_quantity < v_item.quantity THEN
            RAISE EXCEPTION 'Estoque insuficiente para o produto "%": disponível %, solicitado %.',
                v_item.name, v_item.stock_quantity, v_item.quantity
                USING ERRCODE = 'AQ006';
        END IF;
    END LOOP;

    UPDATE order_items oi
    SET unit_price = p.price
    FROM products p
    WHERE oi.product_id = p.id
      AND oi.order_id = p_order_id
      AND oi.unit_price <> p.price;

    UPDATE products p
    SET stock_quantity = p.stock_quantity - oi.quantity,
        updated_at = now()
    FROM order_items oi
    WHERE oi.product_id = p.id
      AND oi.order_id = p_order_id;

    INSERT INTO stock_movements (product_id, order_id, type, quantity)
    SELECT product_id, order_id, 'SALE_OUT', quantity
    FROM order_items
    WHERE order_id = p_order_id;

    UPDATE orders o
    SET status = 'CONFIRMED',
        confirmed_at = now(),
        subtotal = t.subtotal,
        discount = t.discount,
        total = t.total
    FROM fn_order_totals(p_order_id) t
    WHERE o.id = p_order_id;

    PERFORM fn_allocate_order_discount(p_order_id);
END;
$$;

SELECT fn_allocate_order_discount(id)
FROM orders
WHERE status <> 'PENDING';

CREATE OR REPLACE VIEW vw_sales_items AS
SELECT oi.id                              AS order_item_id,
       o.id                               AS order_id,
       o.order_date,
       fn_business_date(o.order_date)     AS sale_date,
       o.customer_id,
       oi.product_id,
       p.category_id,
       oi.quantity                        AS units,
       oi.unit_price,
       oi.line_total                      AS gross_amount,
       oi.discount_amount,
       oi.line_total - oi.discount_amount AS net_amount
FROM orders o
JOIN order_items oi ON oi.order_id = o.id
JOIN products p ON p.id = oi.product_id
WHERE o.status = 'CONFIRMED';

CREATE OR REPLACE VIEW vw_sales_by_period AS
SELECT fn_business_date(o.order_date) AS sale_date,
       count(*)                       AS order_count,
       sum(u.units)                   AS units,
       sum(o.subtotal)                AS gross_amount,
       sum(o.discount)                AS discount_amount,
       sum(o.total)                   AS net_amount
FROM orders o
CROSS JOIN LATERAL (
    SELECT sum(oi.quantity) AS units
    FROM order_items oi
    WHERE oi.order_id = o.id
) u
WHERE o.status = 'CONFIRMED'
GROUP BY fn_business_date(o.order_date);

CREATE OR REPLACE VIEW vw_sales_by_product AS
SELECT s.sale_date,
       s.product_id,
       p.sku,
       p.name                 AS product_name,
       s.category_id,
       c.name                 AS category_name,
       count(*)               AS order_count,
       sum(s.units)           AS units,
       sum(s.gross_amount)    AS gross_amount,
       sum(s.discount_amount) AS discount_amount,
       sum(s.net_amount)      AS net_amount
FROM vw_sales_items s
JOIN products p ON p.id = s.product_id
JOIN categories c ON c.id = s.category_id
GROUP BY s.sale_date, s.product_id, p.sku, p.name, s.category_id, c.name;

CREATE OR REPLACE VIEW vw_sales_by_customer AS
SELECT fn_business_date(o.order_date) AS sale_date,
       o.customer_id,
       c.name                         AS customer_name,
       c.document                     AS customer_document,
       c.active                       AS customer_active,
       count(*)                       AS order_count,
       sum(u.units)                   AS units,
       sum(o.subtotal)                AS gross_amount,
       sum(o.discount)                AS discount_amount,
       sum(o.total)                   AS net_amount
FROM orders o
JOIN customers c ON c.id = o.customer_id
CROSS JOIN LATERAL (
    SELECT sum(oi.quantity) AS units
    FROM order_items oi
    WHERE oi.order_id = o.id
) u
WHERE o.status = 'CONFIRMED'
GROUP BY fn_business_date(o.order_date), o.customer_id, c.name, c.document, c.active;
