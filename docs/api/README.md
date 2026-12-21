# Especificação da API

A especificação completa, no formato OpenAPI 3, está em [openapi.json](openapi.json). Ela foi exportada de `GET /openapi/v1.json` com a API rodando pelo compose, e é o mesmo documento que o Swagger exibe em http://localhost:8080/swagger.

Para visualizar o arquivo sem subir a API, abra-o em https://editor.swagger.io (**File → Import file**).

## Autenticação

1. `POST /api/auth/login` com `{ "email": "...", "password": "..." }` devolve o `accessToken`.
2. As demais chamadas enviam o cabeçalho `Authorization: Bearer <accessToken>`.
3. O token vale 60 minutos.

Sem token, a API responde 401. Com um perfil sem permissão, responde 403.

## Endpoints

| Método | Rota | O que faz | Perfis |
|---|---|---|---|
| POST | `/api/auth/login` | Login, devolve o token JWT | Público |
| GET | `/api/auth/me` | Usuário do token | Qualquer usuário autenticado |
| GET | `/api/categories` | Lista as categorias | Admin, Operator, Manager |
| GET | `/api/customers` | Lista clientes com busca e paginação | Admin, Operator, Manager |
| GET | `/api/customers/{id}` | Busca um cliente | Admin, Operator, Manager |
| POST | `/api/customers` | Cadastra um cliente | Admin |
| PUT | `/api/customers/{id}` | Atualiza um cliente | Admin |
| POST | `/api/customers/{id}/deactivate` | Inativa um cliente | Admin |
| POST | `/api/customers/{id}/activate` | Reativa um cliente | Admin |
| GET | `/api/products` | Lista produtos com busca, filtros e paginação | Admin, Operator, Manager |
| GET | `/api/products/{id}` | Busca um produto | Admin, Operator, Manager |
| POST | `/api/products` | Cadastra um produto | Admin |
| PUT | `/api/products/{id}` | Atualiza um produto | Admin |
| POST | `/api/products/{id}/deactivate` | Inativa um produto | Admin |
| POST | `/api/products/{id}/activate` | Reativa um produto | Admin |
| GET | `/api/orders` | Lista pedidos com filtros, ordenação e paginação | Admin, Operator, Manager |
| GET | `/api/orders/{id}` | Busca um pedido com os itens | Admin, Operator, Manager |
| POST | `/api/orders` | Cria um pedido pendente | Admin, Operator |
| POST | `/api/orders/{id}/confirm` | Confirma o pedido e baixa o estoque | Admin, Operator |
| POST | `/api/orders/{id}/cancel` | Cancela o pedido e devolve o estoque, se confirmado | Admin, Operator |
| GET | `/api/dashboard/summary` | Indicadores do período e do período anterior | Admin, Manager |
| GET | `/api/dashboard/revenue-evolution` | Evolução do faturamento por dia ou mês | Admin, Manager |
| GET | `/api/dashboard/top-products` | Dez produtos mais vendidos | Admin, Manager |
| GET | `/api/dashboard/revenue-by-category` | Faturamento por categoria | Admin, Manager |
| GET | `/api/dashboard/stock-forecast` | Previsão de ruptura de estoque | Admin, Manager |
| GET | `/api/dashboard/sales-by-product` | Tabela analítica por produto | Admin, Manager |
| GET | `/api/dashboard/sales-by-customer` | Tabela analítica por cliente | Admin, Manager |
| GET | `/api/dashboard/sales-by-order` | Tabela analítica por pedido | Admin, Manager |
| GET | `/api/dashboard/sales-by-product/export` | CSV por produto | Admin, Manager |
| GET | `/api/dashboard/sales-by-customer/export` | CSV por cliente | Admin, Manager |
| GET | `/api/dashboard/sales-by-order/export` | CSV por pedido | Admin, Manager |

Os endpoints do dashboard aceitam `from`, `to` (AAAA-MM-DD, fuso `America/Sao_Paulo`), `customerId`, `productId` e `categoryId`. Sem datas, usam os últimos 30 dias.

## Erros

Todos os erros seguem o formato ProblemDetails (RFC 9457), com `title`, `detail` e `traceId`. Os erros das procedures de pedido trazem também `code`:

| Código | Situação | HTTP |
|---|---|---|
| AQ001 | Pedido não encontrado | 404 |
| AQ002 | Status não permite a operação | 409 |
| AQ003 | Pedido sem itens | 422 |
| AQ004 | Cliente inativo | 422 |
| AQ005 | Produto inativo | 422 |
| AQ006 | Estoque insuficiente | 409 |

Erros de validação dos campos retornam 400, com a lista de problemas em `errors`.
