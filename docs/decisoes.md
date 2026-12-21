# Decisões técnicas

Registro das principais decisões do projeto. Cada uma traz o motivo, as alternativas consideradas e o custo aceito.

**Índice**

- **Arquitetura:**
  - [1. Camadas em projetos separados](#1-camadas-em-projetos-separados)
  - [2. Modelo de domínio rico](#2-modelo-de-domínio-rico)
  - [3. Repositórios específicos](#3-repositórios-específicos)
  - [4. Erros como exceções tipadas e ProblemDetails](#4-erros-como-exceções-tipadas-e-problemdetails)
- **Banco e regras de negócio:**
  - [5. Divisão de regras entre aplicação e banco](#5-divisão-de-regras-entre-aplicação-e-banco)
  - [6. Ciclo de vida do pedido](#6-ciclo-de-vida-do-pedido)
  - [7. Modelagem do banco](#7-modelagem-do-banco)
  - [8. Preço registrado na confirmação](#8-preço-registrado-na-confirmação)
  - [9. Regra de desconto no SQL e no C#](#9-regra-de-desconto-no-sql-e-no-c)
  - [10. Estoque só muda por movimentação](#10-estoque-só-muda-por-movimentação)
  - [11. Fuso de negócio fixo](#11-fuso-de-negócio-fixo)
  - [12. SQL versionado em migrations e carga separada](#12-sql-versionado-em-migrations-e-carga-separada)
- **Analytics:**
  - [13. Rateio do desconto gravado por item](#13-rateio-do-desconto-gravado-por-item)
  - [14. Views com grão declarado](#14-views-com-grão-declarado)
  - [15. Dapper para as consultas do dashboard](#15-dapper-para-as-consultas-do-dashboard)
  - [16. Índice parcial de expressão](#16-índice-parcial-de-expressão)
  - [17. Formato do CSV](#17-formato-do-csv)
- **API:**
  - [18. Autenticação e autorização](#18-autenticação-e-autorização)
  - [19. Logs com o provedor nativo](#19-logs-com-o-provedor-nativo)
  - [20. Erro inesperado e banco indisponível](#20-erro-inesperado-e-banco-indisponível)
  - [21. Documentação da API](#21-documentação-da-api)
- **Testes e infraestrutura:**
  - [22. Testes de integração com PostgreSQL real](#22-testes-de-integração-com-postgresql-real)
  - [23. Compose que sobe sem configuração](#23-compose-que-sobe-sem-configuração)
  - [24. Ordem de subida por health check](#24-ordem-de-subida-por-health-check)
  - [25. Frontend servido pelo vite preview](#25-frontend-servido-pelo-vite-preview)
- **Frontend:**
  - [26. Chamadas relativas com proxy](#26-chamadas-relativas-com-proxy)
  - [27. Estado do servidor com TanStack Query e filtros na URL](#27-estado-do-servidor-com-tanstack-query-e-filtros-na-url)
  - [28. Permissões espelhadas no front](#28-permissões-espelhadas-no-front)
  - [29. Sessão no localStorage](#29-sessão-no-localstorage)
  - [30. Prévia do desconto e "criar e confirmar"](#30-prévia-do-desconto-e-criar-e-confirmar)
- **Extras:**
  - [31. Previsão de ruptura por média simples](#31-previsão-de-ruptura-por-média-simples)
  - [32. Exportação CSV pelo painel](#32-exportação-csv-pelo-painel)
- [Limitações conhecidas](#limitações-conhecidas)

---

## Arquitetura

### 1. Camadas em projetos separados

**Decisão:** uma solution .NET 10 com quatro projetos de código e dois de testes.

| Projeto | Responsabilidade | Depende de |
|---|---|---|
| `Aquila.Domain` | Entidades e regras de negócio puras, sem banco nem HTTP | nenhum |
| `Aquila.Application` | Casos de uso, DTOs, interfaces e exceções de aplicação | Domain |
| `Aquila.Infrastructure` | EF Core, SQL, Dapper, JWT, hash de senha, carga, tradução de erros do PostgreSQL | Application, Domain |
| `Aquila.Api` | Controllers, autorização, tratamento de erros, logs, Swagger | Application, Infrastructure |

**Motivo:** o compilador garante as dependências. O Domain não referencia EF Core nem ASP.NET, e a Api não referencia o driver do PostgreSQL. As regras de negócio são testáveis sem banco.

**Alternativas consideradas:**

| Alternativa | Por que não |
|---|---|
| Projeto único com pastas | A separação dependeria só de convenção |
| Clean Architecture completa, com CQRS e MediatR | Complexidade desproporcional ao tamanho do sistema |

**Custo aceito:** mais arquivos e mais registro de dependências.

### 2. Modelo de domínio rico

**Decisão:** as entidades têm setters privados e métodos que validam cada mudança, como `AddItem`, `Update` e `Deactivate`. O construtor vazio privado existe só para o EF Core.

**Motivo:** nenhum fluxo consegue criar um produto com preço zero ou alterar os itens de um pedido confirmado. Cada regra fica num lugar só e é testada sem banco.

**Limite:** a entidade não acessa banco nem serviços. A orquestração fica na Application, e o hash de senha e o JWT ficam na Infrastructure. Por isso `User` recebe o hash pronto, nunca a senha.

**Alternativa considerada:** modelo anêmico, com regras em services. As regras ficariam espalhadas e as entidades aceitariam estado inválido.

### 3. Repositórios específicos

**Decisão:** a Application define interfaces com métodos específicos, como `IUserRepository.GetByEmailAsync`, e a Infrastructure as implementa com EF Core. Os DTOs expõem uma `Projection` (expressão LINQ), que a Infrastructure usa no `Select`.

**Motivo:** a Application não depende do EF Core e pode ser testada com implementações falsas. A projeção faz o SQL buscar só as colunas necessárias.

**Alternativas consideradas:**

| Alternativa | Por que não |
|---|---|
| Expor o `DbContext` para a Application | Obrigaria a Application a referenciar EF Core |
| Repositório genérico (`IRepository<T>`) | Esconde pouco e incentiva consultas montadas fora da camada de dados |

### 4. Erros como exceções tipadas e ProblemDetails

**Decisão:** a Application lança `NotFoundException`, `ConflictException` e `BusinessRuleException`, e o domínio lança `DomainException`. Um `IExceptionHandler` na Api converte cada uma em status HTTP, sempre com corpo ProblemDetails (RFC 9457).

| Origem | HTTP |
|---|---|
| Validação de entrada, `DomainException`, JSON malformado | 400 |
| `NotFoundException` | 404 |
| `ConflictException`: duplicado, status que não permite a operação, estoque insuficiente | 409 |
| `BusinessRuleException`: referência a cliente, produto ou categoria inativos ou inexistentes | 422 |

- **409 ou 422:**
  - 409 quando a requisição é válida mas conflita com o estado atual de um recurso, como status, saldo ou duplicidade.
  - 422 quando os dados estão bem formados mas violam uma regra de negócio.
  - Por isso `AQ006` (estoque) é 409 e `AQ005` (produto inativo) é 422.
- **Tradução na Infrastructure:**
  - `OrderProcedureErrors` converte os códigos `AQ001` a `AQ006` das procedures nas exceções da Application.
  - O `UnitOfWork` converte violação de índice único (`23505`) em 409, com a mensagem escolhida pelo nome da constraint.
- **Código no corpo:** o ProblemDetails dos erros de procedure inclui `code` (por exemplo, `AQ006`), para o cliente tratar o caso sem interpretar texto.

**Alternativa considerada:** devolver um `Result<T>`. Evita exceções em fluxos esperados, mas espalha verificações de falha por services e controllers. Para este volume, um único ponto de conversão é mais simples.

---

## Banco e regras de negócio

### 5. Divisão de regras entre aplicação e banco

| Regra | Onde fica | Motivo |
|---|---|---|
| Validação de entrada | Api e Domain | Resposta rápida e mensagens claras |
| Invariantes das entidades | Domain | Objeto sempre válido em memória |
| Confirmação e cancelamento do pedido | Procedures `sp_confirm_order` e `sp_cancel_order` | Atomicidade e lock junto de quem altera o dado |
| Baixa e devolução de estoque | Somente nas procedures | O backend nunca atualiza o saldo |
| Estoque nunca negativo | Procedure e `CHECK (stock_quantity >= 0)` | O CHECK é a última barreira |
| Devolução única | Procedure e `UNIQUE (order_id, product_id, type)` em `stock_movements` | O banco recusa uma segunda devolução |
| Desconto e total | Functions SQL (oficial) e `DiscountPolicy` em C# (prévia) | Ver [decisão 9](#9-regra-de-desconto-no-sql-e-no-c) |

**O banco é a autoridade final.** As verificações em C# servem para dar mensagens amigáveis, mas não protegem contra concorrência, porque duas requisições podem passar por elas ao mesmo tempo. A consistência vem de três mecanismos:

- **Lock no pedido:** a procedure trava a linha com `SELECT ... FOR UPDATE`. Duas chamadas para o mesmo pedido rodam em sequência.
- **Lock nos produtos:** a procedure trava os produtos com `FOR UPDATE`, **sempre em ordem de id**. Quem disputa o mesmo produto espera e depois lê o saldo atualizado. A ordem fixa evita deadlock.
- **Restrições do banco:** `CHECK` e `UNIQUE` barram estoque negativo e devolução duplicada, mesmo se o código errar.

**Controle transacional:** as procedures não fazem COMMIT nem ROLLBACK. Um `CALL` isolado já é atômico: se qualquer passo falha, nada fica gravado. Se quem chama abrir uma transação, a procedure participa dela. O isolamento é o padrão do PostgreSQL (READ COMMITTED). Os locks explícitos dispensam SERIALIZABLE, que abortaria a segunda transação e exigiria repetir a operação.

**Alternativas consideradas:**

| Alternativa | Por que não |
|---|---|
| Lógica de estoque no C# | Duplicaria a atualização fora do banco e afastaria o lock do dado |
| Lock otimista (coluna de versão) | Exigiria repetir a operação na API; a disputa pela última unidade é previsível |
| `UPDATE ... WHERE stock >= q` por produto | Funciona para um item. Com vários itens e mensagem por item, a procedure com lock fica mais clara |

### 6. Ciclo de vida do pedido

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Confirmed : confirmar (baixa estoque)
    Pending --> Cancelled : cancelar (sem movimentar estoque)
    Confirmed --> Cancelled : cancelar (devolve estoque uma única vez)
```

- Apenas pedidos `Pending` aceitam alteração de itens.
- Não há transição a partir de `Cancelled`.
- Somente pedidos `Confirmed` entram nos indicadores de vendas.

### 7. Modelagem do banco

| Decisão | Motivo |
|---|---|
| Tabelas e colunas em inglês, `snake_case` | Padrão do PostgreSQL |
| `numeric(12,2)` para dinheiro | Precisão decimal exata; `float` acumula erro de arredondamento |
| `bigint GENERATED ALWAYS AS IDENTITY` (`int` em `categories`) | Padrão SQL atual; o `ALWAYS` impede inserir id manual por engano. UUID não traria ganho aqui. |
| `timestamptz` em UTC | Instante sem ambiguidade; o fuso de negócio só entra ao agrupar por dia |
| Enums gravados como texto, com CHECK gerado a partir do enum C# | Legível no banco, e o CHECK não fica dessincronizado |
| Inativação (`active`) em vez de exclusão; FKs com `RESTRICT` | Preserva o histórico de pedidos |
| `order_items.line_total` como coluna gerada | O banco calcula, e nenhum valor inconsistente é gravado |
| CHECKs de coerência em `orders` | `total = subtotal - discount`, `0 <= discount <= subtotal`, data obrigatória para confirmado e cancelado |
| Documento só com dígitos (11 ou 14) e e-mails em minúsculas | Unicidade confiável, sem variação de pontuação ou de maiúsculas |
| Índices nas FKs | O PostgreSQL não cria índice em FK automaticamente |

O diagrama está em [diagrama-database.md](diagrama-database.md).

### 8. Preço registrado na confirmação

**Decisão:** o item copia o preço do produto ao entrar no pedido pendente, como prévia. Na confirmação, a procedure atualiza `unit_price` com o preço vigente antes de calcular os totais.

**Motivo:** o preço deve ser o do momento da venda, e a venda acontece na confirmação. Alterações de preço posteriores não afetam pedidos confirmados, e as views analíticas usam esse valor histórico.

### 9. Regra de desconto no SQL e no C#

**Decisão:** 5% a partir de R$ 500,00 e 10% a partir de R$ 1.000,00. A regra existe em três lugares:

| Onde | Papel |
|---|---|
| Functions SQL `fn_calculate_discount`, `fn_calculate_total`, `fn_order_totals` | **Fonte oficial.** A procedure recalcula os totais com elas na confirmação. |
| `DiscountPolicy` (C#) | Totais de prévia do pedido pendente |
| Frontend | Prévia na tela, em centavos inteiros, sem chamar a API a cada alteração |

**Detalhes das functions:**

- `IMMUTABLE STRICT`: o resultado depende só do subtotal, e entrada nula devolve nulo.
- `fn_order_totals` é `STABLE`, porque lê os itens do pedido.
- O arredondamento é em 2 casas, com meio para longe do zero. É o comportamento do `round(numeric, 2)` do PostgreSQL e do `MidpointRounding.AwayFromZero` em C#.

**Risco:** divergência se uma cópia mudar e as outras não.

**Mitigação:** um teste de integração compara a function SQL com o `DiscountPolicy` nos limites (499,99, 500,00, 999,99 e 1.000,00) e nos casos de arredondamento. Se só a cópia do front divergir, apenas a prévia fica errada: o valor gravado vem do banco.

**Alternativa considerada:** um endpoint de cotação para a prévia. Eliminaria as cópias, mas seria uma API nova só para isso.

### 10. Estoque só muda por movimentação

**Decisão:** o estoque inicial é informado só na criação do produto e gera uma movimentação `ADJUSTMENT`. O `PUT` de produto não altera estoque. Depois da criação, só as procedures alteram o saldo, sempre registrando `SALE_OUT` ou `CANCEL_IN`.

**Motivo:** mantém a regra "estoque atual = soma das movimentações" e não abre uma segunda forma de mexer no saldo.

**Limite:** não há endpoint de ajuste manual, para inventário ou perda.

### 11. Fuso de negócio fixo

**Decisão:** as datas são gravadas em UTC. Os filtros `from` e `to` recebem datas sem hora, inclusivas, interpretadas em `America/Sao_Paulo`. O fuso é fixo no código (`BusinessCalendar`) e no SQL (`fn_business_date`).

**Motivo:** quem filtra "pedidos do dia 17" espera o dia 17 de Brasília. Em UTC, um pedido feito às 22h do dia 17 cairia no dia 18.

**Por que fixo:** `fn_business_date` precisa ser `IMMUTABLE` para entrar num índice ([decisão 16](#16-índice-parcial-de-expressão)), então o fuso não pode vir de configuração. Um valor configurável na API e outro fixo no banco poderiam discordar.

**Alternativa considerada:** receber instantes com fuso. Seria mais flexível, mas o front teria de montar os limites, e as chamadas manuais à API ficariam menos previsíveis.

### 12. SQL versionado em migrations e carga separada

**Decisão:** tabelas, functions, procedures, views e índices nascem por migrations do EF Core. O SQL das functions, procedures e views fica em arquivos `.sql` embutidos na DLL e lidos pela migration. A API aplica as migrations pendentes ao subir.

**Regras:**

- Um `.sql` aplicado nunca é editado. Mudança vira arquivo e migration novos, para que recriar o banco do zero dê o mesmo resultado do histórico.
- Toda migration tem `Down`.

**Carga fictícia:** fica fora das migrations, porque migrations valem para qualquer ambiente e dado fictício não pode chegar a produção.

- Roda só quando ligada por configuração e com o banco sem usuários, numa única transação.
- É reprodutível: os valores "aleatórios" vêm do MD5 de chaves fixas, e não de `random()`.
- As datas são relativas ao dia atual, para o painel sempre ter os últimos 12 meses preenchidos.

---

## Analytics

Detalhes, validações e planos de execução em [analytics/README.md](analytics/README.md).

### 13. Rateio do desconto gravado por item

**Decisão:** `order_items.discount_amount` guarda a parte do desconto de cada item. A function `fn_allocate_order_discount` calcula essa parte na confirmação, pelo método do maior resto:

1. Calcula a cota exata de cada item, proporcional ao valor do item.
2. Trunca a cota em centavos.
3. Distribui os centavos que faltam aos itens com maior resto, com empate decidido pelo menor id.

**Motivo:** o desconto é do pedido, mas o dashboard filtra por produto e categoria. Sem o rateio, só há dois caminhos, e os dois erram:

- somar o desconto do pedido em cada item duplica o desconto;
- usar o valor bruto do item não dá a receita líquida.

Arredondar cada item normalmente pode deixar a soma um centavo acima ou abaixo do desconto. O maior resto sempre fecha e é determinístico.

**Alternativas consideradas:**

| Alternativa | Por que não |
|---|---|
| Calcular o rateio na view, a cada consulta | Função de janela em toda leitura; mais caro e sem índice |
| Calcular na aplicação | As views deixariam de ser autossuficientes |
| Arredondamento simples por item | A soma pode divergir do desconto em centavos |

### 14. Views com grão declarado

**Decisão:** quatro views com grãos diferentes: item, dia, dia × produto e dia × cliente.

- Valores do pedido só são somados em views com uma linha por pedido. As unidades entram por uma subconsulta `LATERAL` agregada por pedido, para o join com os itens não multiplicar o total.
- Valores do item só são somados com o rateio.
- Cada consulta do dashboard usa a view mais agregada que ainda responde aos filtros. Com filtro de produto ou categoria, usa a de itens.

**Motivo:** nenhum join multiplica dinheiro. A consulta sem filtro fica mais barata, e a filtrada fica correta.

**Por que views normais:** no volume atual elas respondem em milissegundos e estão sempre atualizadas. Views materializadas exigiriam refresh e aceitariam atraso.

**Limitação aceita:** a categoria é a atual do produto, não a da época da venda.

### 15. Dapper para as consultas do dashboard

**Decisão:** as leituras analíticas usam Dapper com SQL escrito à mão, sobre a mesma conexão do EF Core. Cadastros e escrita continuam no EF.

**Motivo:** as consultas usam CTE, funções de janela, `generate_series` e `FILTER`, que o LINQ não gera bem. SQL explícito também é o que se analisa com `EXPLAIN`.

**Segurança:** os parâmetros vão sempre pelo Dapper. A ordenação aceita só campos de uma lista fixa, com o id como desempate, para a paginação ser estável.

**Alternativa considerada:** `FromSql` do EF. Exige um tipo mapeado por resultado e lida mal com consultas de formatos diferentes.

### 16. Índice parcial de expressão

**Decisão:**

```sql
CREATE INDEX ix_orders_confirmed_sale_date
    ON orders (fn_business_date(order_date))
    WHERE status = 'CONFIRMED';
```

**Motivo:** os filtros do dashboard são sobre a data de negócio. O índice `(status, order_date)` não atende a essa expressão, e o plano fazia Seq Scan em `orders`.

**Resultado:**

| Base | Tempo da consulta |
|---|---|
| 50 vezes maior | Caiu cerca de 35% |
| Original | Ganho desprezível, porque a tabela é pequena |

Os dois resultados estão documentados.

**Testado e descartado:** estatísticas estendidas na expressão. A estimativa de linhas ficou correta, mas o plano resultante foi mais lento com cache quente.

**Alternativa considerada:** reescrever o filtro como intervalo UTC sobre `order_date`. Cada consulta teria de repetir a conversão de fuso, e as views perderiam a coluna de data de negócio.

### 17. Formato do CSV

**Decisão:**

- separador `;` e decimal com vírgula;
- data `dd/MM/yyyy HH:mm` no fuso de negócio;
- BOM UTF-8;
- `'` na frente de textos que começam com `=`, `+`, `-`, `@` ou tab.

**Motivo:** é o formato que o Excel em português abre direto, com os acentos certos. O prefixo evita injeção de fórmula, porque o nome do cliente é texto livre.

---

## API

### 18. Autenticação e autorização

**Decisão:** JWT assinado com HMAC-SHA256, com validade de 60 minutos. As senhas são guardadas com BCrypt (custo 11), e a autorização usa políticas por perfil.

| Política | Perfis | Uso |
|---|---|---|
| `ManageRegistrations` | Admin | Criar, alterar e inativar clientes e produtos |
| `ViewData` | Admin, Operator, Manager | Consultas |
| `OperateOrders` | Admin, Operator | Criar, confirmar e cancelar pedidos |
| `ViewDashboard` | Admin, Manager | Dashboard e exportação |

- **Seguro por padrão:** uma política de fallback exige autenticação em todo endpoint. Só o login e o `/health` são anônimos.
- **Validação do token:** emissor, audiência, assinatura, algoritmo (só HS256), expiração obrigatória e tolerância de relógio de 30 segundos. O padrão do ASP.NET é 5 minutos.
- **Segredo fora do Git:** `Jwt:Secret` vem de variável de ambiente, com no mínimo 32 bytes. Em produção, a API não sobe sem ele.
- **Sem enumeração de e-mails:** e-mail inexistente, senha errada e usuário inativo recebem o mesmo 401. Quando o e-mail não existe, o BCrypt roda contra um hash fixo para que o tempo de resposta seja igual. O motivo real vai só para o log, com o e-mail mascarado.

**Alternativas consideradas:**

| Alternativa | Por que não |
|---|---|
| Cookie de sessão | Exige proteção contra CSRF e estado no servidor |
| ASP.NET Core Identity | Traz tabelas e recursos (confirmação de e-mail, lockout) além do escopo |
| Refresh token | Mais seguro e confortável, mas fora do escopo; ao expirar, o usuário faz login de novo |

### 19. Logs com o provedor nativo

**Decisão:** `Microsoft.Extensions.Logging`, com saída de console em JSON (uma linha por evento, com escopos) fora do ambiente de desenvolvimento. Um middleware registra cada requisição, e os services registram os eventos de negócio.

**Motivo:** em contêiner, o padrão é escrever no stdout e deixar a coleta com a infraestrutura. O formatador nativo já entrega campos estruturados e o TraceId.

**O que entra e o que não entra:**

- Nunca entram senha, token ou corpo de requisição.
- O caminho é registrado sem query string, porque a busca pode conter nome ou documento.
- O e-mail aparece mascarado.
- Erros 4xx são esperados e vão como Information.
- Erros 5xx vão como Error, com a pilha.
- Login recusado vai como Warning, porque é sinal de segurança.

**Alternativa considerada:** Serilog. Os sinks e enriquecedores prontos não são necessários enquanto o destino é o stdout.

### 20. Erro inesperado e banco indisponível

**Decisão:**

| Situação | Resposta |
|---|---|
| Exceção não prevista | 500 com mensagem genérica e o `traceId` |
| Falha transitória do banco (conexão recusada, timeout) | 503 com `Retry-After` |

O `/health` também responde 503 quando o banco cai.

**Motivo:** o 500 não pode expor pilha, SQL ou nomes internos. O `traceId` da resposta é o mesmo do log, então dá para localizar o erro relatado. O 503 separa "o sistema tem um defeito" de "o banco está fora do ar". Quando o banco volta, a API responde de novo sem reiniciar.

**Alternativa considerada:** `EnableRetryOnFailure` do EF Core. Não funciona com transações abertas pelo código sem uma estratégia de execução, e a carga inicial usa uma transação.

### 21. Documentação da API

**Decisão:** o documento OpenAPI é gerado pelo `Microsoft.AspNetCore.OpenApi` nativo do .NET 10 e exibido pelo Swagger UI. Os textos vêm de atributos. Um transformer lê as políticas reais de cada endpoint e escreve os perfis autorizados e as respostas 401 e 403.

**Motivo:**

- Desde o .NET 9, o gerador nativo é o caminho suportado.
- O Swagger UI é a interface mais conhecida.
- Gerar os perfis a partir das políticas evita documentação desatualizada.

**Exposição:** o documento é controlado por `OpenApi:Enabled`. Fica desligado por padrão fora do ambiente de desenvolvimento, porque descreve toda a superfície da API. No compose, fica ligado para a avaliação.

---

## Testes e infraestrutura

### 22. Testes de integração com PostgreSQL real

**Decisão:** os testes de integração sobem um PostgreSQL 18 em contêiner (Testcontainers) e a API inteira em memória (`WebApplicationFactory`). As chamadas passam pelos endpoints HTTP, com login real.

**Motivo:** as regras críticas estão nas procedures: baixa de estoque, os códigos AQ001 a AQ006, o lock na concorrência e o rateio. Só um PostgreSQL de verdade executa isso. Chamar por HTTP cobre também a autenticação, as políticas e o mapeamento de erros.

**Organização:** um único contêiner para todos os testes. Cada teste cria os próprios dados, então a ordem de execução não importa.

**Alternativas consideradas:**

| Alternativa | Por que não |
|---|---|
| EF InMemory ou SQLite | Não executam procedures, `FOR UPDATE` nem SQLSTATE customizado |
| Banco do docker-compose | Depende de estado local e suja os dados de desenvolvimento |
| Um contêiner por teste | Mais isolado, mas cerca de 5 segundos a mais por teste |

### 23. Compose que sobe sem configuração

**Decisão:** toda variável do compose tem valor padrão (`${VAR:-padrão}`), inclusive a senha do banco e o segredo JWT. O `.env` é opcional, e o `.env.example` documenta todas as variáveis.

**Motivo:** a solução precisa rodar numa clonagem limpa, sem configuração manual. Os padrões são de avaliação local, não credenciais reais, e a documentação manda trocá-los fora daqui.

**Alternativa considerada:** exigir `.env` (`${JWT_SECRET:?}`). Seria mais seguro, mas quebraria o `docker compose up --build` de primeira.

### 24. Ordem de subida por health check

**Decisão:** a ordem de subida segue os health checks:

1. A API só sobe depois que o PostgreSQL responde ao `pg_isready`.
2. O frontend só sobe depois que a API responde em `/health`, que verifica o banco.

**Motivo:** a API aplica migrations ao subir e falharia se o banco ainda não estivesse pronto.

**Alternativa considerada:** script de espera ou retry no código. O health check do compose resolve sem código extra.

### 25. Frontend servido pelo vite preview

**Decisão:** o contêiner do frontend faz o build e o serve com `vite preview`. O preview reaproveita o proxy de `/api` já configurado no `vite.config.ts`, que no compose aponta para a API.

**Motivo:** nenhum arquivo de configuração extra, e a mesma origem dispensa CORS.

**Custo aceito:** a imagem fica maior e não há cache longo nem compressão dos arquivos. Isso basta para rodar a avaliação localmente.

**Alternativa considerada:** nginx servindo o build e fazendo o proxy. Foi montado e testado, mas acrescentava configuração sem necessidade para o escopo.

---

## Frontend

### 26. Chamadas relativas com proxy

**Decisão:** o front chama `/api/...` sem host. Em desenvolvimento e no compose, o proxy do Vite repassa as chamadas para a API.

**Motivo:** a URL da API não fica embutida no build, e o navegador não faz preflight de CORS. A API mantém CORS configurado para quem a chamar de outra origem.

### 27. Estado do servidor com TanStack Query e filtros na URL

**Decisão:**

- Os dados da API são carregados pelo TanStack Query, que guarda cache e mantém os dados anteriores ao trocar de filtro.
- Erros 4xx não geram novas tentativas.
- As listas são invalidadas depois de cada ação.
- Os filtros de cada tela ficam na query string.

**Motivo:**

- Trocar o filtro não faz a tela piscar.
- Um link reabre a mesma visão.
- O único estado global é a sessão, num Context, sem Redux.

### 28. Permissões espelhadas no front

**Decisão:** `auth/permissions.ts` replica as quatro políticas da API para esconder menus e bloquear rotas.

**Motivo:** o usuário não vê telas que dariam 403. A segurança continua na API.

**Risco:** se uma política mudar só na API, aparece uma tela com erro 403. Não abre brecha de segurança.

### 29. Sessão no localStorage

**Decisão:** o token e a data de expiração ficam no localStorage. O logout é automático na expiração e em qualquer 401 com sessão ativa.

**Motivo:** o login sobrevive a uma recarga da página, já que não há refresh token.

**Custo aceito:** o localStorage é legível por script em caso de XSS. A mitigação é que o React escapa o conteúdo e o front não injeta HTML. A alternativa mais segura seria cookie HttpOnly com proteção CSRF, o que exige mudança na API.

### 30. Prévia do desconto e "criar e confirmar"

**Decisão:**

- A tela de novo pedido calcula a prévia em centavos inteiros, com a mesma regra da [decisão 9](#9-regra-de-desconto-no-sql-e-no-c).
- O botão "Criar e confirmar" faz duas chamadas: `POST /api/orders` e, em seguida, `POST /api/orders/{id}/confirm`.

**Motivo:** a API separa criação e confirmação de propósito, porque a confirmação é a procedure. Juntar as duas chamadas no front encurta o caso comum sem mudar o contrato. Se a confirmação falhar, o pedido fica pendente, visível, e o detalhe abre com o erro.

**Alternativa considerada:** um endpoint que cria e confirma numa transação. Seria mais atômico, mas duplicaria o fluxo da procedure para um ganho pequeno.

---

## Extras

### 31. Previsão de ruptura por média simples

**Decisão:** a demanda diária é a média das unidades vendidas em pedidos confirmados nos últimos 30 dias; dias sem venda contam como zero. A cobertura é o estoque atual dividido por essa demanda, e a data de ruptura é hoje mais a cobertura, arredondada para baixo. O cálculo fica na função `fn_stock_forecast`, exposta em `GET /api/dashboard/stock-forecast` e na aba Ruptura do painel.

**Motivo:** a conta cabe numa frase, pode ser conferida em SQL e não traz dependência nova. Um modelo de machine learning sobre dados fictícios não justificaria a complexidade.

**Alternativa considerada:** média ponderada, que dá mais peso aos dias recentes. Fica como evolução, junto com a sazonalidade.

**Limite:** um produto que passou parte da janela sem estoque tem a demanda subestimada, porque não vendeu por falta de produto.

### 32. Exportação CSV pelo painel

**Decisão:** o botão "Exportar CSV" no cabeçalho do painel baixa as vendas por produto, cliente ou pedido com o período e a categoria filtrados na tela. O download é feito com `fetch` autenticado, e o nome do arquivo vem do `Content-Disposition` da API.

**Motivo:** o token fica no cabeçalho `Authorization`, então um link direto para o endpoint não funcionaria. O arquivo é o mesmo que a API gera, sem formatação no navegador.

---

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
| Regra de desconto em três lugares | Endpoint de cotação ou faixas de desconto em tabela |
| Previsão de ruptura não capta sazonalidade nem tendência | Média ponderada ou com sazonalidade |
| Sem métricas nem tracing | OpenTelemetry |
