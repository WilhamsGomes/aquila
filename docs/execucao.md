# Execução com Docker

## Subir tudo

Na raiz do repositório, numa clonagem limpa:

```bash
docker compose up --build
```

Não é preciso criar `.env` nem preparar o banco.

**O que acontece:**

1. O PostgreSQL 18 sobe, e o compose espera o `pg_isready` responder.
2. Com o banco pronto, a API sobe. Ela aplica as migrations: tabelas, functions, procedures, views e índices.
3. Na primeira subida, a API carrega os dados fictícios: 120 clientes, 50 produtos e 1.007 pedidos.
4. A API passa a responder em `/health`, e o contêiner fica `healthy`.
5. Com a API saudável, sobe o frontend: o build do React servido pelo `vite preview`, que repassa `/api` para a API.

| Serviço | URL local |
|---|---|
| Frontend | http://localhost:3000 |
| API | http://localhost:8080 |
| Swagger | http://localhost:8080/swagger |
| Health check | http://localhost:8080/health |
| PostgreSQL | localhost:5432 (banco `aquila`, usuário `aquila`) |

## Contas de teste

| Perfil | E-mail | Senha |
|---|---|---|
| Admin | admin@aquila.local | Admin@123 |
| Operator | operador@aquila.local | Operador@123 |
| Manager | gestor@aquila.local | Gestor@123 |
| Usuário inativo (login recusado) | inativo@aquila.local | Inativo@123 |

## Configuração

Todos os valores têm padrão no `docker-compose.yml`. Para mudar algum, copie `.env.example` para `.env` e edite.

| Variável | Padrão | Uso |
|---|---|---|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | `aquila`, `aquila`, `aquila_dev` | Banco e credenciais. A API monta a connection string com esses mesmos valores. |
| `POSTGRES_PORT` | `5432` | Porta do PostgreSQL no host |
| `API_PORT` | `8080` | Porta da API no host |
| `API_ENVIRONMENT` | `Production` | Ambiente do ASP.NET Core. Em `Production` os logs saem em JSON e o segredo JWT é obrigatório. |
| `JWT_SECRET` | Chave local de avaliação | Assina os tokens. Use um valor aleatório de pelo menos 32 caracteres fora do ambiente local. |
| `SEED_ON_STARTUP` | `true` | Carrega os dados fictícios se o banco não tiver usuários |
| `OPENAPI_ENABLED` | `true` | Publica o Swagger |
| `WEB_ORIGIN` | `http://localhost:5173` | Origem liberada no CORS. Só o Vite em desenvolvimento precisa dela: no compose, o frontend chama a API pela mesma origem. |
| `WEB_PORT` | `3000` | Porta do frontend no host |
| `WEB_DEMO_ACCOUNTS` | `true` | Mostra no login os botões que preenchem as contas de teste. Lido no build da imagem. |

Os padrões existem para que a solução rode sem configuração manual, como pede a prova. Não são credenciais reais. Num ambiente compartilhado, defina `POSTGRES_PASSWORD` e `JWT_SECRET` no `.env`.

## Comandos úteis

| Comando | Para quê |
|---|---|
| `docker compose up --build -d` | Sobe em segundo plano |
| `docker compose logs -f api` | Acompanha os logs da API (JSON estruturado) |
| `docker compose up --build -d web` | Reconstrói só o frontend depois de mudar o código em `web/` |
| `docker compose down` | Para tudo. Os dados continuam no volume `postgres-data`. |
| `docker compose down -v` | Para tudo e apaga os dados. A próxima subida recria o banco e a carga. |
| `docker compose up -d postgres` | Sobe só o banco, para rodar a API fora do contêiner com `dotnet run` |

## Comportamento verificado

Numa cópia limpa do repositório, sem `.env`:

- **Subida:** os 2 contêineres ficaram `healthy`, com 5 migrations aplicadas e a carga concluída.
- **API:** login, dashboard, exportação CSV e CORS funcionaram.
- **Fuso e formato:** o período do dashboard segue o fuso de Brasília, e o CSV usa vírgula decimal. O fuso e a cultura funcionam dentro do contêiner.
- **Persistência:** um pedido foi cancelado, a stack foi derrubada com `down` e subida de novo. O pedido continuou cancelado, e a carga não rodou outra vez.
- **Banco fora do ar:** com o PostgreSQL parado, `/health` e a API responderam 503. Quando o banco voltou, responderam 200 sem reiniciar a API.

## Imagem da API

O `api/Dockerfile` tem dois estágios:

- **Build:** SDK .NET 10. Os `.csproj` são copiados antes do código, para o restore ficar em cache.
- **Execução:** runtime ASP.NET 10, cerca de 250 MB.

Outros detalhes da imagem:

- O processo roda com o usuário sem privilégios `app`, não como root.
- Ela escuta na porta 8080.
- O `curl` foi instalado só para o `HEALTHCHECK`.

## Imagem do frontend

O `web/Dockerfile` usa Node 24 em Alpine:

- Instala as dependências com `npm ci`. O `package-lock.json` é copiado antes do código, para essa etapa ficar em cache.
- Gera o build com `tsc -b` e `vite build`.
- Serve o build com `vite preview` na porta 3000, com o usuário `node`, não root.

O `vite preview` reaproveita o proxy do `vite.config.ts`: as chamadas a `/api` vão para `API_PROXY_TARGET`, que no compose é `http://api:8080`. O navegador fala só com o frontend, então não há CORS no compose.

O `vite preview` também devolve o `index.html` para rotas da aplicação, então `/pedidos/1000` aberto direto ou recarregado funciona.

Não há nginx de propósito: o desafio não pede servidor web separado, e o `vite preview` cobre o necessário para rodar a solução localmente.

**Verificado:**
- Os 3 contêineres ficaram `healthy`.
- O login e as telas abriram em `localhost:3000`, e rotas internas recarregadas devolveram 200.
- Com a API parada, `/api` respondeu 502 e a tela mostrou "A API não está respondendo". A mensagem leva cerca de 20 segundos para aparecer: cada chamada espera 5 segundos pela resolução do nome `api`, e a tela tenta mais duas vezes antes de desistir. Com a API de volta, as chamadas voltaram a funcionar sem reiniciar o frontend.
