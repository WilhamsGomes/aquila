\echo '1) rateio: pedidos confirmados/cancelados cuja soma dos descontos dos itens difere do desconto do pedido'
SELECT count(*) AS divergencias
FROM orders o
JOIN (SELECT order_id, sum(discount_amount) AS soma FROM order_items GROUP BY order_id) i ON i.order_id = o.id
WHERE o.status <> 'PENDING' AND i.soma <> o.discount;

\echo '2) totais: mesma soma em todas as views e na tabela de pedidos'
SELECT 'orders (CONFIRMED)' AS fonte, count(*) AS pedidos, sum(total) AS liquido, sum(discount) AS desconto FROM orders WHERE status = 'CONFIRMED'
UNION ALL SELECT 'vw_sales_items', count(DISTINCT order_id), sum(net_amount), sum(discount_amount) FROM vw_sales_items
UNION ALL SELECT 'vw_sales_by_period', sum(order_count), sum(net_amount), sum(discount_amount) FROM vw_sales_by_period
UNION ALL SELECT 'vw_sales_by_product', NULL, sum(net_amount), sum(discount_amount) FROM vw_sales_by_product
UNION ALL SELECT 'vw_sales_by_customer', sum(order_count), sum(net_amount), sum(discount_amount) FROM vw_sales_by_customer;

\echo '3) unidades: itens confirmados x views'
SELECT (SELECT sum(oi.quantity) FROM order_items oi JOIN orders o ON o.id = oi.order_id WHERE o.status = 'CONFIRMED') AS tabela,
       (SELECT sum(units) FROM vw_sales_items) AS itens,
       (SELECT sum(units) FROM vw_sales_by_period) AS periodo,
       (SELECT sum(units) FROM vw_sales_by_product) AS produto,
       (SELECT sum(units) FROM vw_sales_by_customer) AS cliente;

\echo '4) cancelados e pendentes fora das views'
SELECT count(*) AS itens_nao_confirmados FROM vw_sales_items s JOIN orders o ON o.id = s.order_id WHERE o.status <> 'CONFIRMED';

\echo '5) preço histórico: itens vendidos com preço diferente do cadastro atual'
SELECT count(*) AS itens_com_preco_historico FROM vw_sales_items s JOIN products p ON p.id = s.product_id WHERE s.unit_price <> p.price;

\echo '6) casos-limite de rateio (pedidos 1002 e 1003)'
SELECT o.id, o.subtotal, o.discount, oi.line_total, oi.discount_amount
FROM orders o JOIN order_items oi ON oi.order_id = o.id
WHERE o.id IN (1002, 1003) ORDER BY o.id, oi.id;
