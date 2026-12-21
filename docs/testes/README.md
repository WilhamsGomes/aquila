# Testes automatizados

## Como executar

Na pasta `api/`:

```bash
dotnet test
```

Para rodar só um dos projetos:

```bash
dotnet test tests/Aquila.UnitTests
dotnet test tests/Aquila.IntegrationTests
```

**Pré-requisitos:**

- .NET SDK 10.
- Docker em execução, para os testes de integração.

**O que acontece numa execução:**

- Os testes de integração sobem um PostgreSQL 18 (`postgres:18-alpine`) em contêiner com Testcontainers.
- A API é iniciada em memória com `WebApplicationFactory`, apontando para esse banco.
- Ao subir, a API aplica as migrations e a carga fictícia, como no ambiente de desenvolvimento.
- No fim, o contêiner é removido.
- Nenhum banco local é usado ou alterado, e não é preciso configurar nada antes.

O resultado da última execução está em [resultado.md](resultado.md): 116 testes, todos aprovados (62 unitários e 54 de integração).

## Testes unitários (`Aquila.UnitTests`)

Eles rodam sem banco e sem rede, em menos de 1 segundo.

| Classe | O que cobre |
|---|---|
| `DiscountPolicyTests` | Faixas de desconto nos limites exatos: 499,99, 500,00, 500,01, 999,99, 1.000,00 e 1.000,01. Arredondamento de meio centavo, por exemplo 500,10 × 5% = 25,005, que vira 25,01. Desconto mais total igual ao subtotal. |
| `MoneyTests` | Arredondamento em 2 casas, com o meio centavo indo para longe do zero, inclusive em valores negativos |
| `OrderTests` | Totais e faixa de desconto do pedido; total da linha em centavos; mesmo produto vira um item; preço histórico no item; quantidade inválida; produto ou cliente inativo; pedido sem itens não confirma |
| `ProductTests` | Estoque crítico (saldo ≤ mínimo), normalização de SKU, nome e preço, validações |
| `DashboardServiceTests` | Período padrão de 30 dias no fuso `America/Sao_Paulo`; período anterior de mesma duração; limite de 731 dias; ticket médio; crescimento nulo quando o período anterior é zero; granularidade automática; ordenação inválida; previsão de ruptura com padrões de 30 dias, data de referência no fuso de negócio e limites de janela e horizonte |

O `DashboardServiceTests` usa um relógio fixo (`FakeTimeProvider`) e uma implementação falsa de `IDashboardQueries`. Assim a regra de negócio é testada sem SQL.

## Testes de integração (`Aquila.IntegrationTests`)

Cada teste chama a API por HTTP, com o login real de cada perfil, e confere o resultado na resposta e direto no banco.

**Isolamento:** cada cenário cria seus próprios clientes, produtos e pedidos, com SKU e documento únicos. Assim os testes não dependem da ordem em que rodam. A exceção é o teste dos pedidos 1006 e 1007, que usa de propósito os dados da carga.

### Cenários pedidos no desafio 13

| Cenário | Teste | O que é verificado |
|---|---|---|
| Pedido confirmado | `Confirmar_pedido_baixa_estoque_aplica_desconto_e_rateia_por_item` | HTTP 200, status `Confirmed`, subtotal 1.100,00, desconto 110,00 (10%) e total 990,00; estoque baixado nos dois produtos; um `SALE_OUT` por item; soma do rateio por item igual ao desconto |
| | `Confirmacao_registra_o_preco_vigente_no_momento` | O preço muda entre a criação e a confirmação; a confirmação grava o preço vigente e recalcula o desconto |
| Estoque insuficiente | `Estoque_insuficiente_retorna_409_e_nao_altera_nada` | HTTP 409 com `code: AQ006`; o pedido continua `Pending`; o estoque não muda, nem o do item que tinha saldo; nenhuma movimentação |
| Cancelamento | `Cancelar_pedido_confirmado_devolve_o_estoque_uma_unica_vez` | Estoque devolvido; um `CANCEL_IN` por item; o segundo cancelamento retorna 409 `AQ002` e não devolve de novo |
| | `Cancelar_pedido_pendente_nao_movimenta_estoque` | Status `Cancelled` sem nenhuma movimentação |
| | `Pedido_cancelado_nao_pode_ser_confirmado` | 409 `AQ002` e estoque intacto |
| Concorrência | `Disputa_pela_ultima_unidade_confirma_apenas_um_pedido` (2 e 5 pedidos) | Confirmações simultâneas de pedidos que disputam a única unidade: exatamente um 200, os outros 409 `AQ006`; estoque final 0, nunca negativo; um único `SALE_OUT` |
| | `Pedidos_1006_e_1007_da_carga_disputam_o_ultimo_monitor` | O caso da carga fictícia (Monitor com 1 unidade) reproduzido pela API |
| Acesso não autorizado | `Sem_token_retorna_401`, `Token_invalido_retorna_401` | Sem token ou com token inválido: 401 |
| | `Login_recusado_retorna_401` | Senha errada, usuário inativo ou e-mail inexistente |
| | `Perfil_sem_permissao_recebe_403` | Operador e Gestor tentando cadastrar; Gestor tentando criar, confirmar ou cancelar pedido; Operador no dashboard e na exportação. Todos respondem 403 em `application/problem+json`. |
| | `Perfil_com_permissao_recebe_200` | O outro lado da matriz: cada perfil acessa o que pode |
| | `Pedido_negado_por_perfil_nao_altera_o_banco` | Um cancelamento negado com 403 não muda o pedido |

### Outros cenários cobertos

| Teste | O que é verificado |
|---|---|
| `Confirmar_duas_vezes_retorna_409_AQ002` | A segunda confirmação é recusada e o estoque baixa uma vez só |
| `Produto_inativado_depois_do_pedido_impede_a_confirmacao` | 422 `AQ005` |
| `Pedido_inexistente_retorna_404_AQ001` | 404 `AQ001` |
| `Funcoes_sql_de_desconto_e_total_batem_com_o_dominio` | `fn_calculate_discount` e `fn_calculate_total` (desafio 06) dão o mesmo resultado que `DiscountPolicy` em C#, nos limites e nos casos de arredondamento |
| `Rateio_do_desconto_fecha_com_o_desconto_de_cada_pedido` | Na carga inteira, a soma de `order_items.discount_amount` é igual a `orders.discount` |
| `Views_somam_o_mesmo_que_os_pedidos_confirmados` | Cada uma das 4 views soma a mesma receita líquida e as mesmas unidades dos pedidos confirmados |
| `Produto_vendido_na_janela_aparece_com_cobertura_e_data_de_ruptura` | Produto com 7 unidades e 6 vendidas: demanda 0,20/dia, cobertura 5,0 dias e ruptura em hoje + 5 |
| `Produto_sem_venda_nao_entra_na_previsao` | Produto sem venda na janela fica fora da previsão de ruptura |
| `Horizonte_fora_do_limite_retorna_400` | Horizonte acima de 90 dias é recusado com 400 |
| `Operador_nao_acessa_a_previsao` | Operador recebe 403 na previsão de ruptura |

## Os testes detectam erro de verdade?

Para conferir, troquei de propósito `>=` por `>` na faixa de 5% de `DiscountPolicy` e rodei os testes unitários de novo. Quatro testes falharam, todos no caso de subtotal exatamente 500,00. Depois restaurei a regra.

## Observação sobre a versão do Testcontainers

O projeto usa o Testcontainers 4.7.0. A versão mais recente testada (4.17.0) exige a API 1.44 do Docker (Docker Engine 25 ou mais novo) e falhou no Docker Engine 24.0.5 da máquina de desenvolvimento. A 4.7.0 funciona nesse ambiente e também nos mais novos.

Essa versão traz o `SSH.NET` 2024.2.0 como dependência, que tem vulnerabilidade conhecida. Por isso o pacote está fixado em `SSH.NET` 2026.0.1 no projeto de testes, e `dotnet list package --vulnerable --include-transitive` não aponta nada.
