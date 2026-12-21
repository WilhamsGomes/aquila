# Resultado da execução dos testes

Gerado a partir dos relatórios TRX de `dotnet test --logger trx`, executado em 21/12/2026 na pasta `api/`.

## Aquila.UnitTests

Total: 62 · Aprovados: 62 · Falhas: 0

### Dashboard.DashboardServiceTests

| Teste | Resultado | Duração |
|---|---|---|
| Crescimento_e_nulo_quando_o_periodo_anterior_e_zero | Aprovado | 4 ms |
| Data_inicial_maior_que_a_final_e_rejeitada | Aprovado | 0 ms |
| Granularidade_automatica_por_dia_ate_62_dias(from: "2026-10-17", to: "2026-12-18", expected: Month) | Aprovado | 14 ms |
| Granularidade_automatica_por_dia_ate_62_dias(from: "2026-10-18", to: "2026-12-18", expected: Day) | Aprovado | 0 ms |
| Ordenacao_por_data_nao_existe_na_tabela_de_produtos | Aprovado | 2 ms |
| Periodo_anterior_tem_a_mesma_duracao_e_termina_na_vespera | Aprovado | 0 ms |
| Periodo_maximo_e_de_731_dias | Aprovado | 0 ms |
| Previsao_de_ruptura_rejeita_janela_ou_horizonte_fora_dos_limites(windowDays: 181, horizonDays: 30) | Aprovado | 0 ms |
| Previsao_de_ruptura_rejeita_janela_ou_horizonte_fora_dos_limites(windowDays: 30, horizonDays: 0) | Aprovado | 0 ms |
| Previsao_de_ruptura_rejeita_janela_ou_horizonte_fora_dos_limites(windowDays: 30, horizonDays: 91) | Aprovado | 0 ms |
| Previsao_de_ruptura_rejeita_janela_ou_horizonte_fora_dos_limites(windowDays: 6, horizonDays: 30) | Aprovado | 2 ms |
| Previsao_de_ruptura_usa_hoje_no_fuso_de_negocio_e_padroes_de_30_dias | Aprovado | 189 ms |
| Resumo_calcula_ticket_medio_e_crescimento | Aprovado | 3 ms |
| Sem_datas_usa_os_ultimos_30_dias_no_fuso_de_negocio | Aprovado | 0 ms |

### Domain.DiscountPolicyTests

| Teste | Resultado | Duração |
|---|---|---|
| Arredonda_o_desconto_meio_centavo_para_cima(subtotal: "1000.05", expectedDiscount: "100.01", expectedTotal: "900.04") | Aprovado | 0 ms |
| Arredonda_o_desconto_meio_centavo_para_cima(subtotal: "1234.55", expectedDiscount: "123.46", expectedTotal: "1111.09") | Aprovado | 0 ms |
| Arredonda_o_desconto_meio_centavo_para_cima(subtotal: "500.10", expectedDiscount: "25.01", expectedTotal: "475.09") | Aprovado | 0 ms |
| Arredonda_o_desconto_meio_centavo_para_cima(subtotal: "500.30", expectedDiscount: "25.02", expectedTotal: "475.28") | Aprovado | 0 ms |
| Desconto_mais_total_fecha_com_o_subtotal(subtotal: "1234.55") | Aprovado | 0 ms |
| Desconto_mais_total_fecha_com_o_subtotal(subtotal: "499.99") | Aprovado | 0 ms |
| Desconto_mais_total_fecha_com_o_subtotal(subtotal: "500.10") | Aprovado | 0 ms |
| GetRate_aplica_a_faixa_pelo_subtotal(subtotal: "0.00", expectedRate: "0") | Aprovado | 0 ms |
| GetRate_aplica_a_faixa_pelo_subtotal(subtotal: "1000.00", expectedRate: "0.10") | Aprovado | 0 ms |
| GetRate_aplica_a_faixa_pelo_subtotal(subtotal: "1000.01", expectedRate: "0.10") | Aprovado | 0 ms |
| GetRate_aplica_a_faixa_pelo_subtotal(subtotal: "499.99", expectedRate: "0") | Aprovado | 0 ms |
| GetRate_aplica_a_faixa_pelo_subtotal(subtotal: "500.00", expectedRate: "0.05") | Aprovado | 0 ms |
| GetRate_aplica_a_faixa_pelo_subtotal(subtotal: "500.01", expectedRate: "0.05") | Aprovado | 0 ms |
| GetRate_aplica_a_faixa_pelo_subtotal(subtotal: "999.99", expectedRate: "0.05") | Aprovado | 0 ms |
| Limites_de_500_e_1000(subtotal: "0.00", expectedDiscount: "0.00", expectedTotal: "0.00") | Aprovado | 0 ms |
| Limites_de_500_e_1000(subtotal: "1000.00", expectedDiscount: "100.00", expectedTotal: "900.00") | Aprovado | 0 ms |
| Limites_de_500_e_1000(subtotal: "1000.01", expectedDiscount: "100.00", expectedTotal: "900.01") | Aprovado | 0 ms |
| Limites_de_500_e_1000(subtotal: "499.99", expectedDiscount: "0.00", expectedTotal: "499.99") | Aprovado | 0 ms |
| Limites_de_500_e_1000(subtotal: "500.00", expectedDiscount: "25.00", expectedTotal: "475.00") | Aprovado | 0 ms |
| Limites_de_500_e_1000(subtotal: "500.01", expectedDiscount: "25.00", expectedTotal: "475.01") | Aprovado | 0 ms |
| Limites_de_500_e_1000(subtotal: "999.99", expectedDiscount: "50.00", expectedTotal: "949.99") | Aprovado | 174 ms |

### Domain.MoneyTests

| Teste | Resultado | Duração |
|---|---|---|
| Arredonda_em_duas_casas_com_meio_para_longe_do_zero(value: "-2.345", expected: "-2.35") | Aprovado | 0 ms |
| Arredonda_em_duas_casas_com_meio_para_longe_do_zero(value: "10.005", expected: "10.01") | Aprovado | 174 ms |
| Arredonda_em_duas_casas_com_meio_para_longe_do_zero(value: "2.344", expected: "2.34") | Aprovado | 0 ms |
| Arredonda_em_duas_casas_com_meio_para_longe_do_zero(value: "2.345", expected: "2.35") | Aprovado | 0 ms |
| Arredonda_em_duas_casas_com_meio_para_longe_do_zero(value: "2.355", expected: "2.36") | Aprovado | 0 ms |
| Arredonda_em_duas_casas_com_meio_para_longe_do_zero(value: "7.1", expected: "7.10") | Aprovado | 0 ms |

### Domain.OrderTests

| Teste | Resultado | Duração |
|---|---|---|
| Alterar_quantidade_recalcula_o_desconto | Aprovado | 1 ms |
| Item_guarda_o_preco_do_momento_da_venda | Aprovado | 0 ms |
| Mesmo_produto_adicionado_duas_vezes_vira_um_item | Aprovado | 2 ms |
| Nao_aceita_cliente_inativo | Aprovado | 0 ms |
| Nao_aceita_produto_inativo | Aprovado | 174 ms |
| Novo_pedido_nasce_pendente_e_sem_itens | Aprovado | 5 ms |
| Pedido_sem_itens_nao_pode_ser_confirmado | Aprovado | 1 ms |
| Quantidade_deve_ser_positiva(quantity: -1) | Aprovado | 0 ms |
| Quantidade_deve_ser_positiva(quantity: 0) | Aprovado | 0 ms |
| Totais_aplicam_a_faixa_de_desconto(quantity: 10, subtotal: "1000.00", discount: "100.00", total: "900.00") | Aprovado | 0 ms |
| Totais_aplicam_a_faixa_de_desconto(quantity: 4, subtotal: "400.00", discount: "0.00", total: "400.00") | Aprovado | 0 ms |
| Totais_aplicam_a_faixa_de_desconto(quantity: 5, subtotal: "500.00", discount: "25.00", total: "475.00") | Aprovado | 4 ms |
| Total_da_linha_e_arredondado_em_centavos | Aprovado | 0 ms |

### Domain.ProductTests

| Teste | Resultado | Duração |
|---|---|---|
| Estoque_critico_quando_saldo_menor_ou_igual_ao_minimo(stock: 1, minStock: 2, expected: True) | Aprovado | 174 ms |
| Estoque_critico_quando_saldo_menor_ou_igual_ao_minimo(stock: 2, minStock: 2, expected: True) | Aprovado | 0 ms |
| Estoque_critico_quando_saldo_menor_ou_igual_ao_minimo(stock: 3, minStock: 2, expected: False) | Aprovado | 0 ms |
| Normaliza_sku_nome_e_preco | Aprovado | 1 ms |
| Rejeita_preco_estoque_ou_minimo_invalidos(price: -1, stock: 1, minStock: 0) | Aprovado | 1 ms |
| Rejeita_preco_estoque_ou_minimo_invalidos(price: 0, stock: 1, minStock: 0) | Aprovado | 0 ms |
| Rejeita_preco_estoque_ou_minimo_invalidos(price: 10, stock: -1, minStock: 0) | Aprovado | 0 ms |
| Rejeita_preco_estoque_ou_minimo_invalidos(price: 10, stock: 1, minStock: -1) | Aprovado | 0 ms |

## Aquila.IntegrationTests

Total: 54 · Aprovados: 54 · Falhas: 0

### Scenarios.AuthorizationTests

| Teste | Resultado | Duração |
|---|---|---|
| Health_check_e_publico_e_confere_o_banco | Aprovado | 23 ms |
| Login_recusado_retorna_401(email: "admin@aquila.local", password: "senha-errada") | Aprovado | 175 ms |
| Login_recusado_retorna_401(email: "inativo@aquila.local", password: "Inativo@123") | Aprovado | 153 ms |
| Login_recusado_retorna_401(email: "ninguem@aquila.local", password: "Qualquer@123") | Aprovado | 154 ms |
| Pedido_negado_por_perfil_nao_altera_o_banco | Aprovado | 158 ms |
| Perfil_com_permissao_recebe_200(user: Admin, url: "/api/dashboard/summary") | Aprovado | 162 ms |
| Perfil_com_permissao_recebe_200(user: Manager, url: "/api/customers") | Aprovado | 189 ms |
| Perfil_com_permissao_recebe_200(user: Manager, url: "/api/dashboard/summary") | Aprovado | 203 ms |
| Perfil_com_permissao_recebe_200(user: Manager, url: "/api/orders") | Aprovado | 205 ms |
| Perfil_com_permissao_recebe_200(user: Operator, url: "/api/orders") | Aprovado | 161 ms |
| Perfil_com_permissao_recebe_200(user: Operator, url: "/api/products") | Aprovado | 169 ms |
| Perfil_sem_permissao_recebe_403(user: Manager, method: "POST", url: "/api/customers") | Aprovado | 158 ms |
| Perfil_sem_permissao_recebe_403(user: Manager, method: "POST", url: "/api/orders") | Aprovado | 153 ms |
| Perfil_sem_permissao_recebe_403(user: Manager, method: "POST", url: "/api/orders/1005/cancel") | Aprovado | 181 ms |
| Perfil_sem_permissao_recebe_403(user: Manager, method: "POST", url: "/api/orders/1005/confirm") | Aprovado | 171 ms |
| Perfil_sem_permissao_recebe_403(user: Manager, method: "POST", url: "/api/products/1/deactivate") | Aprovado | 191 ms |
| Perfil_sem_permissao_recebe_403(user: Manager, method: "PUT", url: "/api/products/1") | Aprovado | 172 ms |
| Perfil_sem_permissao_recebe_403(user: Operator, method: "GET", url: "/api/dashboard/sales-by-order/export") | Aprovado | 154 ms |
| Perfil_sem_permissao_recebe_403(user: Operator, method: "GET", url: "/api/dashboard/summary") | Aprovado | 164 ms |
| Perfil_sem_permissao_recebe_403(user: Operator, method: "POST", url: "/api/customers") | Aprovado | 156 ms |
| Perfil_sem_permissao_recebe_403(user: Operator, method: "POST", url: "/api/products") | Aprovado | 162 ms |
| Sem_token_retorna_401(url: "/api/customers") | Aprovado | 1 ms |
| Sem_token_retorna_401(url: "/api/dashboard/summary") | Aprovado | 1 ms |
| Sem_token_retorna_401(url: "/api/orders") | Aprovado | 2 ms |
| Token_invalido_retorna_401 | Aprovado | 6 ms |

### Scenarios.ConcurrencyTests

| Teste | Resultado | Duração |
|---|---|---|
| Disputa_pela_ultima_unidade_confirma_apenas_um_pedido(competitors: 2) | Aprovado | 1298 ms |
| Disputa_pela_ultima_unidade_confirma_apenas_um_pedido(competitors: 5) | Aprovado | 2268 ms |
| Pedidos_1006_e_1007_da_carga_disputam_o_ultimo_monitor | Aprovado | 672 ms |

### Scenarios.DatabaseRulesTests

| Teste | Resultado | Duração |
|---|---|---|
| Funcoes_sql_de_desconto_e_total_batem_com_o_dominio(subtotal: "1000.00") | Aprovado | 4 ms |
| Funcoes_sql_de_desconto_e_total_batem_com_o_dominio(subtotal: "1000.05") | Aprovado | 5 ms |
| Funcoes_sql_de_desconto_e_total_batem_com_o_dominio(subtotal: "1234.55") | Aprovado | 9 ms |
| Funcoes_sql_de_desconto_e_total_batem_com_o_dominio(subtotal: "499.99") | Aprovado | 5 ms |
| Funcoes_sql_de_desconto_e_total_batem_com_o_dominio(subtotal: "500.00") | Aprovado | 4 ms |
| Funcoes_sql_de_desconto_e_total_batem_com_o_dominio(subtotal: "500.01") | Aprovado | 4 ms |
| Funcoes_sql_de_desconto_e_total_batem_com_o_dominio(subtotal: "500.10") | Aprovado | 4 ms |
| Funcoes_sql_de_desconto_e_total_batem_com_o_dominio(subtotal: "999.99") | Aprovado | 7 ms |
| Rateio_do_desconto_fecha_com_o_desconto_de_cada_pedido | Aprovado | 6 ms |
| Views_somam_o_mesmo_que_os_pedidos_confirmados(view: "vw_sales_by_customer") | Aprovado | 18 ms |
| Views_somam_o_mesmo_que_os_pedidos_confirmados(view: "vw_sales_by_period") | Aprovado | 15 ms |
| Views_somam_o_mesmo_que_os_pedidos_confirmados(view: "vw_sales_by_product") | Aprovado | 34 ms |
| Views_somam_o_mesmo_que_os_pedidos_confirmados(view: "vw_sales_items") | Aprovado | 15 ms |

### Scenarios.OrderCancellationTests

| Teste | Resultado | Duração |
|---|---|---|
| Cancelar_pedido_confirmado_devolve_o_estoque_uma_unica_vez | Aprovado | 1617 ms |
| Cancelar_pedido_pendente_nao_movimenta_estoque | Aprovado | 1090 ms |
| Pedido_cancelado_nao_pode_ser_confirmado | Aprovado | 822 ms |

### Scenarios.OrderConfirmationTests

| Teste | Resultado | Duração |
|---|---|---|
| Confirmacao_registra_o_preco_vigente_no_momento | Aprovado | 819 ms |
| Confirmar_duas_vezes_retorna_409_AQ002 | Aprovado | 816 ms |
| Confirmar_pedido_baixa_estoque_aplica_desconto_e_rateia_por_item | Aprovado | 1186 ms |
| Estoque_insuficiente_retorna_409_e_nao_altera_nada | Aprovado | 1330 ms |
| Pedido_inexistente_retorna_404_AQ001 | Aprovado | 159 ms |
| Produto_inativado_depois_do_pedido_impede_a_confirmacao | Aprovado | 874 ms |

### Scenarios.StockForecastTests

| Teste | Resultado | Duração |
|---|---|---|
| Horizonte_fora_do_limite_retorna_400 | Aprovado | 882 ms |
| Operador_nao_acessa_a_previsao | Aprovado | 150 ms |
| Produto_sem_venda_nao_entra_na_previsao | Aprovado | 705 ms |
| Produto_vendido_na_janela_aparece_com_cobertura_e_data_de_ruptura | Aprovado | 1349 ms |
