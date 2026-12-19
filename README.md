# Aquila

Sistema de vendas, pedidos e estoque. Tem cadastro de clientes e produtos, pedidos com desconto progressivo, baixa e devolução de estoque no banco e um painel de indicadores de vendas.

- **Backend:** API REST em .NET 10, com PostgreSQL 18.
- **Frontend:** React com TypeScript.
- **Execução:** tudo sobe com um único comando do Docker Compose.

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

**Pré-requisito:** Docker com Docker Compose.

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
docs/                       Diagrama do banco, analytics, testes e execução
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

## Documentação

| Documento | Conteúdo |
|---|---|
| [docs/decisoes.md](docs/decisoes.md) | Decisões técnicas, com motivos, alternativas e limitações conhecidas |
| [docs/execucao.md](docs/execucao.md) | Execução com Docker, variáveis de ambiente e imagens |
| [docs/diagrama-database.md](docs/diagrama-database.md) | Modelo do banco (Mermaid). Também em [SVG](docs/diagrama-database.svg). |
| [docs/analytics/README.md](docs/analytics/README.md) | Views analíticas, rateio do desconto, consultas com CTE e janela, `EXPLAIN` |
| [docs/testes/README.md](docs/testes/README.md) | Como os testes funcionam e o que cobrem |
