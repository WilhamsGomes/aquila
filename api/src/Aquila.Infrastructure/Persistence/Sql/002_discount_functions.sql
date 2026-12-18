CREATE OR REPLACE FUNCTION fn_calculate_discount(p_subtotal numeric)
RETURNS numeric(12,2)
LANGUAGE plpgsql
IMMUTABLE
STRICT
AS $$
BEGIN
    IF p_subtotal < 0 THEN
        RAISE EXCEPTION 'O subtotal não pode ser negativo: %', p_subtotal
            USING ERRCODE = 'invalid_parameter_value';
    END IF;

    RETURN round(
        p_subtotal * CASE
            WHEN p_subtotal >= 1000.00 THEN 0.10
            WHEN p_subtotal >= 500.00 THEN 0.05
            ELSE 0
        END,
        2);
END;
$$;

CREATE OR REPLACE FUNCTION fn_calculate_total(p_subtotal numeric)
RETURNS numeric(12,2)
LANGUAGE sql
IMMUTABLE
STRICT
AS $$
    SELECT round(p_subtotal, 2) - fn_calculate_discount(p_subtotal);
$$;

CREATE OR REPLACE FUNCTION fn_order_totals(p_order_id bigint)
RETURNS TABLE (subtotal numeric(12,2), discount numeric(12,2), total numeric(12,2))
LANGUAGE sql
STABLE
AS $$
    SELECT s.subtotal,
           fn_calculate_discount(s.subtotal),
           fn_calculate_total(s.subtotal)
    FROM (
        SELECT COALESCE(sum(oi.line_total), 0)::numeric(12,2) AS subtotal
        FROM order_items oi
        WHERE oi.order_id = p_order_id
    ) s;
$$;
