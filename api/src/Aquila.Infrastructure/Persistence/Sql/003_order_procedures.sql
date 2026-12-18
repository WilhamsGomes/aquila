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
END;
$$;

CREATE OR REPLACE PROCEDURE sp_cancel_order(p_order_id bigint)
LANGUAGE plpgsql
AS $$
DECLARE
    v_order orders%ROWTYPE;
BEGIN
    SELECT * INTO v_order
    FROM orders
    WHERE id = p_order_id
    FOR UPDATE;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Pedido % não encontrado.', p_order_id
            USING ERRCODE = 'AQ001';
    END IF;

    IF v_order.status = 'CANCELLED' THEN
        RAISE EXCEPTION 'O pedido % já está cancelado.', p_order_id
            USING ERRCODE = 'AQ002';
    END IF;

    IF v_order.status = 'CONFIRMED' THEN
        PERFORM 1
        FROM products p
        JOIN order_items oi ON oi.product_id = p.id
        WHERE oi.order_id = p_order_id
        ORDER BY p.id
        FOR UPDATE OF p;

        UPDATE products p
        SET stock_quantity = p.stock_quantity + oi.quantity,
            updated_at = now()
        FROM order_items oi
        WHERE oi.product_id = p.id
          AND oi.order_id = p_order_id;

        INSERT INTO stock_movements (product_id, order_id, type, quantity)
        SELECT product_id, order_id, 'CANCEL_IN', quantity
        FROM order_items
        WHERE order_id = p_order_id;
    END IF;

    UPDATE orders
    SET status = 'CANCELLED',
        cancelled_at = now()
    WHERE id = p_order_id;
END;
$$;
