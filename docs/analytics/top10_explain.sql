EXPLAIN (ANALYZE, BUFFERS)
WITH current_sales AS (
    SELECT s.product_id,
           sum(s.units)      AS units,
           sum(s.net_amount) AS revenue
    FROM vw_sales_by_product s
    WHERE s.sale_date BETWEEN DATE '2026-11-19' AND DATE '2026-12-18'
    GROUP BY s.product_id
),
previous_sales AS (
    SELECT s.product_id,
           sum(s.units)                              AS units,
           rank() OVER (ORDER BY sum(s.units) DESC)  AS position
    FROM vw_sales_by_product s
    WHERE s.sale_date BETWEEN DATE '2026-10-20' AND DATE '2026-11-18'
    GROUP BY s.product_id
),
ranked AS (
    SELECT cs.product_id,
           cs.units,
           cs.revenue,
           rank() OVER (ORDER BY cs.units DESC)                   AS position,
           round(100.0 * cs.units / sum(cs.units) OVER (), 2)     AS unit_share
    FROM current_sales cs
)
SELECT r.position, r.product_id, p.sku, p.name AS product_name, c.name AS category_name,
       r.units, r.revenue, r.unit_share, ps.position AS previous_position, ps.units AS previous_units
FROM ranked r
JOIN products p ON p.id = r.product_id
JOIN categories c ON c.id = p.category_id
LEFT JOIN previous_sales ps ON ps.product_id = r.product_id
ORDER BY r.position, r.revenue DESC, r.product_id
LIMIT 10
;
