# Arquitetura

## Visão geral

Três contêineres sobem com `docker compose up --build`. O navegador fala só com o frontend, que repassa `/api` para a API. Só a API acessa o banco.

```mermaid
flowchart LR
    user(["Navegador"])

    subgraph compose["Docker Compose"]
        web["<b>web</b> · porta 3000<br/>React + TypeScript<br/>vite preview com proxy de /api"]
        api["<b>api</b> · porta 8080<br/>ASP.NET Core · .NET 10<br/>JWT · Swagger · /health"]
        db[("<b>postgres</b> · porta 5432<br/>PostgreSQL 18<br/>procedures · functions · views")]
    end

    user -- "HTTP" --> web
    web -- "/api/* (proxy)" --> api
    api -- "EF Core: cadastros e pedidos<br/>Dapper: dashboard" --> db
```

**Ordem de subida:** o `postgres` precisa passar no health check para a `api` subir. Ao iniciar, a API aplica as migrations e carrega a massa fictícia. O `web` sobe depois que a API responde em `/health`.

## Camadas do backend

Cada camada é um projeto .NET separado, e as setas mostram quem referencia quem. O compilador impede dependências fora desse desenho: o Domain não conhece EF Core nem ASP.NET.

```mermaid
flowchart TB
    api["<b>Aquila.Api</b><br/>Controllers, autorização por perfil,<br/>ProblemDetails, OpenAPI, CSV"]
    app["<b>Aquila.Application</b><br/>Casos de uso, DTOs,<br/>interfaces de repositório e consultas"]
    infra["<b>Aquila.Infrastructure</b><br/>EF Core, Dapper, migrations e SQL,<br/>JWT, BCrypt, carga fictícia"]
    domain["<b>Aquila.Domain</b><br/>Entidades e regras:<br/>pedido, produto, desconto, dinheiro"]

    api --> app
    api --> infra
    infra --> app
    app --> domain
    infra --> domain
```

| Camada | Responsabilidade |
|---|---|
| Domain | Entidades com métodos que validam cada mudança; política de desconto; arredondamento de dinheiro |
| Application | Orquestra os casos de uso e define as interfaces que a Infrastructure implementa |
| Infrastructure | Persistência, SQL versionado em arquivos `.sql` embutidos, autenticação e carga |
| Api | HTTP: rotas, validação de entrada, perfis autorizados, erros e documentação |

## Onde ficam as regras de pedido e estoque

A confirmação e o cancelamento rodam dentro do PostgreSQL, numa transação só. A API apenas chama a procedure e traduz o código de erro para HTTP.

```mermaid
sequenceDiagram
    actor op as Operador
    participant web as Frontend
    participant api as API
    participant db as PostgreSQL

    op->>web: Confirmar pedido
    web->>api: POST /api/orders/{id}/confirm
    api->>db: CALL sp_confirm_order(id)
    Note over db: Trava pedido e produtos (FOR UPDATE, em ordem de id)<br/>Confere status, cliente, produtos e estoque<br/>Grava preço vigente e desconto<br/>Baixa estoque e registra SALE_OUT
    alt Tudo certo
        db-->>api: COMMIT
        api-->>web: 200 com o pedido confirmado
    else Regra violada
        db-->>api: SQLSTATE AQ001 a AQ006
        api-->>web: 404, 409 ou 422 com o código
    end
```

## Dashboard

As leituras analíticas usam Dapper com SQL escrito à mão sobre views do banco:

| Objeto | Função |
|---|---|
| `vw_sales_items` | Itens de pedidos confirmados com o desconto rateado por item |
| `vw_sales_by_period`, `vw_sales_by_product`, `vw_sales_by_customer` | Agregações por dia, produto e cliente |
| `fn_stock_forecast` | Demanda média diária, cobertura e data de ruptura por produto |
| `ix_orders_confirmed_sale_date` | Índice parcial de expressão para o filtro por data de venda |

Os detalhes estão em [analytics/README.md](analytics/README.md), e o modelo de dados em [diagrama-database.md](diagrama-database.md).
