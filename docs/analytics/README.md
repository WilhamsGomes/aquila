# Analytics de vendas

Este documento cobre os desafios 07 (views analíticas), 08 (CTE, window function e EXPLAIN) e a parte de backend do dashboard. Todos os objetos de banco são criados pelas migrations `AddSalesAnalytics` e `AddSalesDateIndex`. O SQL completo está em `api/src/Aquila.Infrastructure/Persistence/Sql/004_sales_analytics.sql`.

## 1. Regras de negócio adotadas

| Regra | Como foi aplicada |
|---|---|
| Só vendas efetivas | Todas as views filtram `status = 'CONFIRMED'`. Pedidos pendentes e cancelados ficam de fora. |
| Valor histórico | Os valores vêm de `order_items.unit_price` e `line_total`, gravados no momento do pedido. O preço atual de `products.price` nunca é usado. |
| Receita líquida | `total` do pedido, que é o subtotal menos o desconto. No nível do item: `line_total - discount_amount`. |
| Data da venda | `fn_business_date(order_date)` converte o instante UTC para a data em `America/Sao_Paulo`. Um pedido feito às 22h do dia 17 em Brasília conta no dia 17. |
| Sem duplicação por join | Cada view tem um grão declarado e soma valores só no grão em que eles existem (ver seção 3). |

## 2. Rateio do desconto por item

O desconto é calculado sobre o pedido inteiro (desafio 02), mas o dashboard precisa filtrar por produto e categoria. Somar o desconto do pedido em cada item duplicaria o valor. Distribuir sem regra deixaria centavos sobrando ou faltando.

A função `fn_allocate_order_discount(order_id)` grava em `order_items.discount_amount` a parte do desconto de cada item. Ela usa o método do maior resto:

1. A cota exata de cada item é `desconto × line_total / subtotal`.
2. Cada cota é truncada em 2 casas.
3. Os centavos que faltam para fechar o desconto do pedido vão, um a um, para os itens com maior parte descartada. O empate é resolvido pelo menor `id` do item.

Assim a soma dos itens é sempre igual ao desconto do pedido, sem diferença de arredondamento. A regra é determinística: o mesmo pedido sempre gera o mesmo rateio.

Exemplo real, pedido 53 (subtotal 7.513,67, desconto 751,37):

| Item (line_total) | Cota exata | Truncada | Centavo extra | Rateio |
|---|---|---|---|---|
| 48,78 | 4,8781… | 4,87 | +0,01 | 4,88 |
| 32,16 | 3,2161… | 3,21 | | 3,21 |
| 586,29 | 58,6294… | 58,62 | +0,01 | 58,63 |
| 4,88 | 0,4880… | 0,48 | +0,01 | 0,49 |
| 6.841,56 | 684,1584… | 684,15 | +0,01 | 684,16 |
| **Total** | | **751,33** | **+0,04** | **751,37** |

**Quando o rateio é feito:**

- `sp_confirm_order` chama a função logo depois de gravar os totais.
- A migration preenche os pedidos já existentes.
- A carga de dados fictícios chama a função para os pedidos que ela confirma.

Um pedido cancelado mantém o rateio como histórico, mas fica fora das views.

A restrição `ck_order_items_discount_amount_range` garante `0 ≤ discount_amount ≤ line_total`.

## 3. Views

| View | Grão (uma linha por) | Origem | Uso |
|---|---|---|---|
| `vw_sales_items` | item de pedido confirmado | `orders` + `order_items` + `products` | Base para filtros por produto ou categoria e para a tabela por pedido |
| `vw_sales_by_period` | dia de venda | `orders`, com as unidades somadas por pedido num `LATERAL` | KPIs e série de receita sem filtros |
| `vw_sales_by_product` | dia × produto | `vw_sales_items` | Top 10, receita por categoria, tabela por produto |
| `vw_sales_by_customer` | dia × cliente | `orders`, com as unidades por pedido num `LATERAL` | KPIs, clientes ativos, tabela por cliente |

**Por que não há duplicação:**

- `vw_sales_by_period` e `vw_sales_by_customer` somam valores da tabela `orders`, uma linha por pedido. As unidades vêm de uma subconsulta `LATERAL` agregada por pedido. Por isso o join com os itens não multiplica as linhas do pedido.
- `vw_sales_by_product` soma valores do item, cada um com sua parte do desconto. `order_count` conta itens. Como o par (pedido, produto) é único (`ix_order_items_order_id_product_id`), esse número é igual ao de pedidos distintos daquele produto.
- `vw_sales_items` não agrega. Quem consulta usa `count(DISTINCT order_id)` para contar pedidos.

**Limitação conhecida:** a categoria vem do cadastro atual do produto. Se um produto mudar de categoria, as vendas antigas aparecem na categoria nova. Guardar a categoria no item resolveria isso, mas a mudança de categoria não faz parte do escopo da prova.

## 4. Validação das views

O script [validacao.sql](validacao.sql) compara as views com as tabelas. Resultado numa base criada do zero (migrations e carga fictícia):

| Verificação | Resultado |
|---|---|
| Pedidos confirmados ou cancelados com rateio diferente do desconto | 0 |
| Pedidos, receita líquida e desconto: `orders` × 4 views | 879 / 1.199.029,55 / 118.023,27 em todas |
| Unidades: itens × 4 views | 4.717 em todas |
| Itens de pedidos não confirmados nas views | 0 |
| Itens vendidos com preço diferente do cadastro atual | 2.120. A view mostra o preço histórico. |

**Na API:** os endpoints também foram comparados entre si:

- A soma das categorias, da série diária e mensal e da tabela por pedido é igual à receita do resumo.
- O resumo filtrado por um produto (lido de `vw_sales_items`) é igual à linha desse produto na tabela (lida de `vw_sales_by_product`).
- O mesmo vale para um cliente.

## 5. Escolha da fonte por consulta

Cada consulta do dashboard usa a view mais agregada que ainda responde aos filtros pedidos:

| Componente | Sem filtro de item | Com filtro de cliente | Com filtro de produto ou categoria |
|---|---|---|---|
| KPIs e clientes ativos | `vw_sales_by_customer` | `vw_sales_by_customer` | `vw_sales_items` |
| Evolução da receita | `vw_sales_by_period` | `vw_sales_by_customer` | `vw_sales_items` |
| Top 10, categorias, tabela por produto | `vw_sales_by_product` | `vw_sales_items` | `vw_sales_by_product` |
| Tabela por cliente | `vw_sales_by_customer` | `vw_sales_by_customer` | `vw_sales_items` |
| Tabela por pedido | `vw_sales_items` | `vw_sales_items` | `vw_sales_items` |

Com o filtro de produto, a receita é a soma dos itens daquele produto já com sua parte do desconto, e não o total dos pedidos que contêm o produto.

As consultas ficam em `DashboardQueries` (Dapper com SQL parametrizado). A ordenação aceita apenas os campos de uma lista fixa e usa o id como desempate, para a paginação ser estável.

## 6. Desafio 08: CTE com window function e EXPLAIN

### Consulta analisada

É a consulta do Top 10 produtos ([top10_explain.sql](top10_explain.sql)), que roda em `GET /api/dashboard/top-products`. Ela tem três CTEs:

- `current_sales`: unidades e receita por produto no período.
- `previous_sales`: unidades do período anterior, de mesma duração, com `rank()` para a posição anterior.
- `ranked`: `rank()` pela quantidade e a participação de cada produto no total com `sum(units) OVER ()`.

O filtro usado é o padrão do dashboard: os últimos 30 dias (19/11 a 18/12/2026) contra os 30 dias anteriores.

### Plano antes

O índice existente `(status, order_date)` não serve, porque o filtro é sobre a data de negócio `(order_date AT TIME ZONE 'America/Sao_Paulo')::date`, não sobre `order_date`. O PostgreSQL lê a tabela `orders` inteira duas vezes, uma por período:

```
Seq Scan on orders o_1  (actual time=0.019..17.363 rows=5750 loops=1)
  Filter: status = 'CONFIRMED' AND (order_date AT TIME ZONE 'America/Sao_Paulo')::date >= ... AND ... <= ...
  Rows Removed by Filter: 44600
```

### Proposta

Um índice parcial de expressão, versionado na migration `AddSalesDateIndex`:

```sql
CREATE INDEX ix_orders_confirmed_sale_date
    ON orders (fn_business_date(order_date))
    WHERE status = 'CONFIRMED';
```

- **A expressão** é a mesma das views. `fn_business_date` é `IMMUTABLE`, o que permite usá-la num índice, e o PostgreSQL a expande na consulta. Por isso a consulta da view usa o índice sem mudar nada.
- **O predicado `WHERE status = 'CONFIRMED'`** deixa o índice menor e contém exatamente as linhas que as views leem.

**Alternativa descartada:** reescrever o filtro como intervalo UTC sobre `order_date`, para usar o índice existente. Ela exigiria trocar a coluna `sale_date` das views por limites calculados na aplicação, e cada consulta precisaria repetir essa conversão.

### Resultado

As medições são o 6º de 6 runs seguidos, com cache quente. Os planos completos estão em [explain/](explain/).

**Base original** (1.007 pedidos, 879 confirmados):

| | Leitura de `orders` | Buffers | Tempo de execução |
|---|---|---|---|
| Antes | Seq Scan, 1.007 linhas lidas por período | 1.544 | 3,2 a 5,0 ms |
| Depois | Bitmap Index Scan | 1.524 | 2,5 a 2,9 ms |

Nesse volume o ganho não é mensurável na prática. A tabela cabe em poucas páginas, e um Seq Scan sobre ela custa quase o mesmo que o índice.

**Base ampliada** (cópia com 50× os pedidos: 50.350 pedidos e 123.200 itens). Ela foi gerada repetindo cada pedido 49 vezes com horários deslocados:

| | Leitura de `orders` | Buffers | Tempo de execução |
|---|---|---|---|
| Antes | Seq Scan, cerca de 17 ms por período, 44.600 linhas descartadas | 40.012 | 79 a 96 ms |
| Depois | Bitmap Index Scan, 1,2 a 3,2 ms por período | 40.024 | 50 a 62 ms |

O tempo total caiu cerca de 35%, e a leitura de `orders` ficou mais de 5 vezes mais rápida.

### Limitações e o que ficou de fora

- **Os buffers não caíram.** O custo restante está na busca dos itens de cada pedido: um Index Scan em `order_items` por pedido, cerca de 4 buffers cada.
- **A estimativa continua errada.** Com o índice, o planejador ainda espera 220 pedidos, mas são 5.750. Ele não usa estatísticas de índice parcial para estimar linhas.
- **Estatísticas estendidas foram testadas e descartadas.** O teste usou `CREATE STATISTICS ... ON status, fn_business_date(order_date)`:
  - A estimativa passou a ficar correta (cerca de 4.200 a 6.700 linhas previstas).
  - O plano trocou para Hash Join com leitura inteira de `order_items`.
  - Os buffers caíram de 40 mil para 3,9 mil, mas o tempo subiu para 65 a 76 ms.
  - Com cache quente, ler menos páginas não compensou processar a tabela inteira, então não foram versionadas. O plano está em [explain/50x_estatisticas.txt](explain/50x_estatisticas.txt).
  - Em disco frio ou com volume maior, essa troca pode valer a pena e deve ser medida de novo.
- **Ambiente da medição:** PostgreSQL 18 em Docker numa máquina de desenvolvimento, com cache quente. Os números servem para comparar antes e depois, não como referência de produção.
