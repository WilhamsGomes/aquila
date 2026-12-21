# Aquila

Sistema de vendas, pedidos e estoque. Tem cadastro de clientes e produtos, pedidos com desconto progressivo, baixa e devolução de estoque no banco e um painel de indicadores de vendas.

- **Backend:** API REST em .NET 10, com PostgreSQL 18.
- **Frontend:** React com TypeScript.
- **Execução:** tudo sobe com um único comando do Docker Compose.

![Painel de vendas](docs/capturas/01-painel-visao-geral.jpg)

## Principais regras

- **Pedido:** nasce pendente. A confirmação e o cancelamento são feitos por procedures no PostgreSQL (`sp_confirm_order` e `sp_cancel_order`). A baixa e a devolução de estoque acontecem só dentro delas.
- **Estoque:** nunca fica negativo. O banco garante isso com `CHECK`. Uma restrição `UNIQUE` em `stock_movements` impede devolver o estoque duas vezes.
- **Desconto:** 5% a partir de R$ 500 e 10% a partir de R$ 1.000, calculado por functions SQL. O preço do item fica registrado na confirmação.
- **Exclusão:** clientes e produtos não são excluídos, só inativados, para preservar o histórico.
- **Perfis:**

  | Perfil | Pode fazer |
  |---|---|
  | Admin | Tudo |
  | Operator | Opera pedidos |
  | Manager | Vê o painel |

  Todos consultam os dados.

## Como executar

### Pré-requisitos e versões

| Item | Versão |
|---|---|
| Docker com Docker Compose v2 | Testado no Docker Engine 24.0.5. É o único requisito para rodar com o compose. |
| .NET SDK | 10 (só para desenvolver ou rodar os testes fora do Docker) |
| Node.js | 24 (só para desenvolver o frontend fora do Docker) |
| PostgreSQL | 18, imagem `postgres:18-alpine` |
| Imagens base | `mcr.microsoft.com/dotnet/sdk:10.0`, `mcr.microsoft.com/dotnet/aspnet:10.0` e `node:24-alpine` |

As versões das bibliotecas estão em [Tecnologias e bibliotecas](#tecnologias-e-bibliotecas).

Na raiz do repositório:

```bash
docker compose up --build
```

Não é preciso criar `.env` nem preparar o banco. Na primeira subida:

1. A API aplica as migrations: tabelas, functions, procedures, views e índices.
2. A API carrega dados fictícios: 120 clientes, 50 produtos e 1.007 pedidos.
3. O frontend sobe depois que a API fica saudável.

| Serviço | Endereço |
|---|---|
| Frontend | http://localhost:3000 |
| API | http://localhost:8080 |
| Swagger | http://localhost:8080/swagger |
| Health check | http://localhost:8080/health |
| PostgreSQL | localhost:5432 (banco `aquila`, usuário `aquila`, senha `aquila_dev`) |

### Contas de teste

A tela de login tem botões que preenchem essas contas.

| Perfil | E-mail | Senha |
|---|---|---|
| Admin | admin@aquila.local | Admin@123 |
| Operator | operador@aquila.local | Operador@123 |
| Manager | gestor@aquila.local | Gestor@123 |
| Usuário inativo (login recusado) | inativo@aquila.local | Inativo@123 |

### Comandos úteis

| Comando | Para quê |
|---|---|
| `docker compose up --build -d` | Sobe em segundo plano |
| `docker compose logs -f api` | Acompanha os logs da API |
| `docker compose down` | Para tudo e mantém os dados |
| `docker compose down -v` | Para tudo e apaga os dados; a próxima subida recria o banco e a carga |

Portas, credenciais e outras variáveis podem ser trocadas num `.env` (modelo em `.env.example`). Os detalhes estão em [docs/execucao.md](docs/execucao.md).

### Desenvolvimento sem Docker na API e no frontend

Para rodar a API e o frontend fora de contêiner, com recarga automática, são necessários o .NET SDK 10 e o Node 24.

```bash
docker compose up -d postgres

cd api/src/Aquila.Api
dotnet run --launch-profile http

cd web
npm install
npm run dev
```

| Serviço | Endereço |
|---|---|
| API | http://localhost:5063 |
| Frontend | http://localhost:5173 |

O Vite repassa `/api` para a API.

### Testes

Na pasta `api/`, com Docker em execução:

```bash
dotnet test
```

Os testes de integração sobem um PostgreSQL próprio em contêiner e não usam o banco local. Detalhes e resultados estão em [docs/testes/README.md](docs/testes/README.md).

## Passos de validação

Roteiro para conferir o sistema numa base recém-criada. Para começar do zero, rode `docker compose down -v` e depois `docker compose up --build`.

1. **Subida:** http://localhost:8080/health responde `Healthy`, e `docker compose ps` mostra os três serviços `healthy`.
2. **Perfis:** entre em http://localhost:3000 com cada conta de teste.
   - Admin vê tudo.
   - Operator abre direto em Pedidos e não vê o Painel.
   - Manager vê o Painel e consulta os cadastros, mas não cadastra nem opera pedidos.
3. **Pedido com desconto:** como Operator, crie um pedido acima de R$ 1.000 e confirme. O pedido mostra 10% de desconto, e o estoque dos produtos baixa na tela de Produtos.
4. **Cancelamento:** cancele o pedido confirmado. O pedido fica cancelado, e o estoque volta ao valor anterior.
5. **Estoque insuficiente:** os pedidos 1006 e 1007 da carga disputam a última unidade do Monitor 24 polegadas (INF-002). Confirme o 1006 e depois o 1007: o segundo é recusado com a mensagem "Estoque insuficiente para o produto…" (`AQ006`), e o estoque não fica negativo.
6. **Acesso negado pela API:** no Swagger, faça login como Operator e chame `GET /api/dashboard/summary`. A resposta é 403.
7. **Painel:** como Manager, mude o período e a categoria. Os indicadores, o gráfico e as listas acompanham o filtro. Confira as abas Estoque crítico, Ruptura e Pendentes e baixe um CSV em **Exportar CSV**.
8. **Consistência do banco:**

   ```bash
   docker exec -i aquila-postgres psql -U aquila -d aquila < docs/analytics/validacao.sql
   ```

   O rateio não tem divergências, e todas as views somam o mesmo que os pedidos confirmados. O resultado esperado está em [docs/analytics/README.md](docs/analytics/README.md#4-validação-das-views).
9. **Desempenho:** os planos de execução antes e depois do índice estão em [docs/analytics/explain](docs/analytics/explain).
10. **Testes automatizados:** na pasta `api/`, `dotnet test` roda 116 testes. O último resultado está em [docs/testes/resultado.md](docs/testes/resultado.md).

As capturas do painel estão em [docs/capturas](docs/capturas).

## Estrutura do repositório

```
api/
  src/
    Aquila.Domain/          Entidades e regras de negócio, sem banco nem HTTP
    Aquila.Application/     Casos de uso, DTOs e interfaces
    Aquila.Infrastructure/  EF Core, SQL (functions, procedures, views), Dapper, JWT, BCrypt, carga
    Aquila.Api/             Controllers, autenticação, tratamento de erros, Swagger
  tests/
    Aquila.UnitTests/
    Aquila.IntegrationTests/
web/
  src/
    auth/                   Sessão, permissões por perfil e proteção de rotas
    components/             Componentes de interface e layout
    lib/                    Cliente HTTP, formatação e máscaras
    pages/                  Painel, pedidos, clientes e produtos
docs/                       Arquitetura, DER, especificação da API, decisões, analytics, testes e capturas
docker-compose.yml
```

O backend é dividido em projetos para que o compilador garanta as dependências entre camadas: o Domain não referencia EF Core nem ASP.NET.

## Tecnologias e bibliotecas

### Backend (`api/`)

| Tecnologia ou biblioteca | Onde é usada |
|---|---|
| .NET 10 e ASP.NET Core | API REST em todos os projetos. Inclui os recursos nativos de ProblemDetails, health checks e logs em JSON. |
| Entity Framework Core 10 + Npgsql | `Aquila.Infrastructure`: mapeamento das tabelas, repositórios, cadastros e migrations. As migrations também criam as functions, procedures e views a partir dos scripts em `Persistence/Sql`. |
| EFCore.NamingConventions | `Aquila.Infrastructure`: nomes de tabelas e colunas em `snake_case` |
| Dapper | `Aquila.Infrastructure/Analytics`: consultas do painel em SQL escrito à mão (CTE, window functions), sobre a mesma conexão do EF |
| Microsoft.AspNetCore.Authentication.JwtBearer + Microsoft.IdentityModel.JsonWebTokens | Emissão (Infrastructure) e validação (Api) do token JWT |
| BCrypt.Net-Next | `Aquila.Infrastructure/Security`: hash das senhas |
| Microsoft.AspNetCore.OpenApi + Swashbuckle.AspNetCore.SwaggerUI | `Aquila.Api`: documento OpenAPI e tela do Swagger |
| Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore | `Aquila.Infrastructure`: verificação do banco usada pelo `/health` |
| Microsoft.Bcl.Cryptography | Fixado em versão corrigida; a versão trazida indiretamente tinha vulnerabilidade conhecida |
| dotnet-ef | Ferramenta local (`api/dotnet-tools.json`) para gerar migrations, com scripts em `api/scripts` |

### Banco de dados

| Tecnologia | Onde é usada |
|---|---|
| PostgreSQL 18 | Dados, functions de desconto e rateio, procedures de pedido e views analíticas |

Os scripts SQL ficam em `api/src/Aquila.Infrastructure/Persistence/Sql`. As procedures sinalizam erros de negócio com códigos próprios (`AQ001` a `AQ006`), que a API converte em respostas HTTP.

### Frontend (`web/`)

| Tecnologia ou biblioteca | Onde é usada |
|---|---|
| React 19 + TypeScript 7 | Toda a interface |
| Vite 8 | Servidor de desenvolvimento, build e proxy de `/api`. No compose, o `vite preview` serve o build. |
| Tailwind CSS 4 | Estilos. As cores e medidas ficam em `src/index.css`. |
| class-variance-authority, clsx e tailwind-merge | Variantes e composição de classes dos componentes em `src/components/ui`, escritos no padrão do shadcn/ui |
| React Router 7 | Rotas, proteção por perfil e filtros guardados na URL |
| TanStack Query 5 | Chamadas à API, cache e atualização das listas depois de cada ação |
| Recharts 3 | Gráfico de faturamento do painel |
| lucide-react | Ícones |
| oxlint e Prettier | Lint e formatação |

### Testes

| Biblioteca | Onde é usada |
|---|---|
| xUnit | Testes unitários e de integração |
| Microsoft.Extensions.TimeProvider.Testing | Testes unitários do painel: data atual fixa para testar os períodos |
| Testcontainers.PostgreSql | Testes de integração: PostgreSQL 18 real em contêiner |
| Microsoft.AspNetCore.Mvc.Testing | Testes de integração: API em memória com `WebApplicationFactory` |
| coverlet.collector | Cobertura de código |

### Infraestrutura

| Tecnologia | Onde é usada |
|---|---|
| Docker e Docker Compose | `docker-compose.yml`, com os serviços `postgres`, `api` e `web` |
| Dockerfile da API | `api/Dockerfile`, em dois estágios: build com o SDK e execução com o runtime ASP.NET, sem root |
| Dockerfile do frontend | `web/Dockerfile`: Node 24 Alpine, build e `vite preview`, sem root |

## Decisões técnicas

As principais escolhas, com o motivo de cada uma. O registro completo, com alternativas e custos, está em [docs/decisoes.md](docs/decisoes.md).

| Decisão | Motivo |
|---|---|
| Confirmação e cancelamento em procedures do PostgreSQL | A baixa e a devolução de estoque ficam numa transação só, com trava `FOR UPDATE` em ordem de id. Duas confirmações simultâneas não vendem a mesma unidade. |
| Regras repetidas no banco com `CHECK` e `UNIQUE` | O estoque nunca fica negativo e o cancelamento não devolve duas vezes, mesmo se outro sistema escrever no banco |
| Backend em quatro projetos (Domain, Application, Infrastructure, Api) | O compilador garante as dependências; as regras de negócio são testadas sem banco |
| EF Core para cadastros e Dapper para o painel | O painel usa CTE, funções de janela e `generate_series`, que se escrevem melhor em SQL e se analisam com `EXPLAIN` |
| Desconto rateado por item com o método do maior resto | Os filtros por produto e categoria somam exatamente o desconto do pedido, sem sobra nem duplicidade |
| Datas de venda no fuso `America/Sao_Paulo` | Uma venda às 22h não cai no dia seguinte por causa do UTC |
| Índice parcial de expressão em pedidos confirmados | Atende o filtro por data de venda do painel; o ganho está documentado com `EXPLAIN` |
| Previsão de ruptura por média simples de 30 dias | Explicável em uma frase e auditável em SQL, sem dependência nova |
| Testes de integração com PostgreSQL real via Testcontainers | As procedures, os `CHECK` e a concorrência só são testados de verdade no banco real |
| Frontend servido pelo `vite preview` com proxy de `/api` | Sem CORS e sem um servidor web a mais no compose |

## Limitações conhecidas

| Limitação | Caminho de melhoria |
|---|---|
| Busca com `ILIKE '%texto%'` não usa índice B-tree | Extensão `pg_trgm` com índice GIN |
| Paginação por `OFFSET` fica cara em páginas altas | Paginação por cursor (keyset) |
| Sem ajuste manual de estoque | Endpoint que grave uma movimentação `ADJUSTMENT` |
| Categoria da venda é a atual do produto | Gravar a categoria no item na confirmação |
| Sem revogação de token nem refresh token | Refresh token com rotação; checar o usuário no banco nas operações sensíveis |
| Sem limite de tentativas de login | Rate limiting nativo do ASP.NET no endpoint de login |
| Views calculadas a cada consulta | Com volume maior, views materializadas ou tabelas de agregação |
| Regra de desconto em três lugares (domínio, SQL e prévia no frontend) | Endpoint de cotação ou faixas de desconto em tabela |
| Previsão de ruptura não capta sazonalidade nem tendência | Média ponderada ou com sazonalidade |
| Sem métricas nem tracing | OpenTelemetry |

## Documentação

| Documento | Conteúdo |
|---|---|
| [docs/arquitetura.md](docs/arquitetura.md) | Diagrama da arquitetura, camadas do backend e fluxo de confirmação do pedido |
| [docs/api/README.md](docs/api/README.md) | Especificação da API: endpoints, perfis e erros. O OpenAPI completo está em [docs/api/openapi.json](docs/api/openapi.json). |
| [docs/decisoes.md](docs/decisoes.md) | Decisões técnicas, com motivos, alternativas e limitações conhecidas |
| [docs/execucao.md](docs/execucao.md) | Execução com Docker, variáveis de ambiente e imagens |
| [docs/diagrama-database.md](docs/diagrama-database.md) | Modelo do banco (Mermaid). Também em [SVG](docs/diagrama-database.svg). |
| [docs/analytics/README.md](docs/analytics/README.md) | Views analíticas, rateio do desconto, consultas com CTE e janela, `EXPLAIN` |
| [docs/testes/README.md](docs/testes/README.md) | Como os testes funcionam e o que cobrem. O resultado da última execução está em [docs/testes/resultado.md](docs/testes/resultado.md). |
| [docs/capturas](docs/capturas) | Capturas do painel: visão geral, previsão de ruptura, exportação CSV e rankings |
