CREATE OR REPLACE FUNCTION fn_stock_forecast(p_reference_date date, p_window_days integer)
RETURNS TABLE (
    product_id     bigint,
    sku            varchar,
    product_name   varchar,
    category_id    integer,
    category_name  varchar,
    stock_quantity integer,
    min_stock      integer,
    units_sold     bigint,
    daily_demand   numeric(12,2),
    coverage_days  numeric(12,1),
    stockout_date  date
)
LANGUAGE sql
STABLE
AS $$
    WITH sales AS (
        SELECT s.product_id,
               sum(s.units)::bigint AS units
        FROM vw_sales_by_product s
        WHERE s.sale_date BETWEEN p_reference_date - (p_window_days - 1) AND p_reference_date
        GROUP BY s.product_id
    ),
    demand AS (
        SELECT p.id                                              AS product_id,
               p.sku,
               p.name                                            AS product_name,
               p.category_id,
               c.name                                            AS category_name,
               p.stock_quantity,
               p.min_stock,
               coalesce(sa.units, 0)                             AS units_sold,
               coalesce(sa.units, 0)::numeric / p_window_days    AS exact_demand
        FROM products p
        JOIN categories c ON c.id = p.category_id
        LEFT JOIN sales sa ON sa.product_id = p.id
        WHERE p.active
    )
    SELECT d.product_id,
           d.sku,
           d.product_name,
           d.category_id,
           d.category_name,
           d.stock_quantity,
           d.min_stock,
           d.units_sold,
           round(d.exact_demand, 2),
           CASE WHEN d.exact_demand > 0 THEN round(d.stock_quantity / d.exact_demand, 1) END,
           CASE WHEN d.exact_demand > 0 THEN p_reference_date + floor(d.stock_quantity / d.exact_demand)::integer END
    FROM demand d;
$$;
