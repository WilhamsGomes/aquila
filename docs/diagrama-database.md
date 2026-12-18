# Diagrama entidade-relacionamento (DER)

Fonte versionada do diagrama. A versão exportada do Lucidchart está em [diagrama-database.svg](diagrama-database.svg).

```mermaid
erDiagram
    direction LR
    categories ||--o{ products : "classifies"
    customers ||--o{ orders : "places"
    users ||--o{ orders : "registers"
    orders ||--|{ order_items : "contains"
    products ||--o{ order_items : "sold in"
    products ||--o{ stock_movements : "moves"
    orders ||--o{ stock_movements : "originates"

    users {
        bigint id PK
        varchar name
        varchar email UK
        varchar password_hash
        varchar role "ADMIN, OPERATOR, MANAGER"
        boolean active
        timestamptz created_at
    }
    categories {
        int id PK
        varchar name UK
        boolean active
    }
    customers {
        bigint id PK
        varchar name
        varchar document UK "CPF or CNPJ"
        varchar email UK
        varchar phone
        boolean active
        timestamptz created_at
        timestamptz updated_at
    }
    products {
        bigint id PK
        int category_id FK
        varchar sku UK
        varchar name
        numeric price "12,2 CHECK > 0"
        int stock_quantity "CHECK >= 0"
        int min_stock "CHECK >= 0"
        boolean active
        timestamptz created_at
        timestamptz updated_at
    }
    orders {
        bigint id PK
        bigint customer_id FK
        bigint user_id FK
        timestamptz order_date
        varchar status "PENDING, CONFIRMED, CANCELLED"
        numeric subtotal "12,2"
        numeric discount "12,2"
        numeric total "subtotal - discount"
        timestamptz confirmed_at
        timestamptz cancelled_at
    }
    order_items {
        bigint id PK
        bigint order_id FK
        bigint product_id FK
        int quantity "CHECK > 0"
        numeric unit_price "historical price"
        numeric line_total "generated"
    }
    stock_movements {
        bigint id PK
        bigint product_id FK
        bigint order_id FK
        varchar type "SALE_OUT, CANCEL_IN, ADJUSTMENT"
        int quantity
        timestamptz created_at
    }
```

## Cardinalidades

| Relação | Cardinalidade | Observação |
|---|---|---|
| `categories` → `products` | 1 : N | Todo produto pertence a exatamente uma categoria |
| `customers` → `orders` | 1 : N | Um cliente pode não ter pedidos |
| `users` → `orders` | 1 : N | Usuário que registrou o pedido (auditoria) |
| `orders` → `order_items` | 1 : 1..N | Pedido vazio é bloqueado na aplicação e na procedure (não é possível via CHECK) |
| `products` → `order_items` | 1 : N | `UNIQUE (order_id, product_id)` |
| `products` / `orders` → `stock_movements` | 1 : N | `UNIQUE (order_id, product_id, type)` impede baixa ou devolução repetida |
