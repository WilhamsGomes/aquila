using Aquila.Api.Authorization;
using Aquila.Api.Contracts.Dashboard;
using Aquila.Api.Csv;
using Aquila.Application.Common;
using Aquila.Application.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aquila.Api.Controllers;

[ApiController]
[Tags("Dashboard")]
[Route("api/dashboard")]
[Authorize(Policy = Policies.ViewDashboard)]
public class DashboardController(DashboardService dashboard, BusinessCalendar calendar) : ControllerBase
{
    private const string CsvContentType = "text/csv; charset=utf-8";
    private const string FiltersDescription =
        "Considera só pedidos confirmados. Filtros de produto e categoria usam o desconto rateado por item, para o valor líquido não duplicar nem sobrar.";

    [HttpGet("summary")]
    [EndpointSummary("Indicadores do período e comparação com o período anterior")]
    [EndpointDescription("Faturamento líquido, pedidos, ticket médio e clientes ativos do período e do período imediatamente anterior de igual duração. Crescimento nulo quando o valor anterior é zero (exibir N/A). Estoque crítico considera o estoque atual e os filtros de produto e categoria. " + FiltersDescription)]
    [ProducesResponseType<DashboardSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Summary([FromQuery] DashboardQuery query, CancellationToken cancellationToken) =>
        Ok(await dashboard.GetSummaryAsync(query.ToInput(), cancellationToken));

    [HttpGet("revenue-evolution")]
    [EndpointSummary("Evolução do faturamento, com a série do período anterior para comparação")]
    [EndpointDescription("Dias ou meses sem venda aparecem com zero. As duas séries são alinhadas pela posição. " + FiltersDescription)]
    [ProducesResponseType<RevenueEvolutionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RevenueEvolution([FromQuery] DashboardEvolutionQuery query, CancellationToken cancellationToken) =>
        Ok(await dashboard.GetRevenueEvolutionAsync(query.ToInput(), query.Granularity, cancellationToken));

    [HttpGet("top-products")]
    [EndpointSummary("Dez produtos mais vendidos em quantidade")]
    [EndpointDescription("Posição com empates (RANK), participação nas unidades vendidas e posição no período anterior. " + FiltersDescription)]
    [ProducesResponseType<IReadOnlyList<TopProductDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> TopProducts([FromQuery] DashboardQuery query, CancellationToken cancellationToken) =>
        Ok(await dashboard.GetTopProductsAsync(query.ToInput(), cancellationToken));

    [HttpGet("revenue-by-category")]
    [EndpointSummary("Distribuição do faturamento por categoria")]
    [EndpointDescription(FiltersDescription)]
    [ProducesResponseType<IReadOnlyList<CategoryRevenueDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RevenueByCategory([FromQuery] DashboardQuery query, CancellationToken cancellationToken) =>
        Ok(await dashboard.GetRevenueByCategoryAsync(query.ToInput(), cancellationToken));

    [HttpGet("stock-forecast")]
    [EndpointSummary("Previsão de ruptura de estoque")]
    [EndpointDescription("Demanda média diária = unidades vendidas em pedidos confirmados na janela, dividida pelos dias da janela (dias sem venda contam como zero). Cobertura = estoque atual / demanda diária; data de ruptura = hoje + cobertura arredondada para baixo. Só produtos ativos com venda na janela e cobertura até o horizonte, do mais urgente para o menos urgente.")]
    [ProducesResponseType<StockForecastDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> StockForecast([FromQuery] StockForecastQuery query, CancellationToken cancellationToken) =>
        Ok(await dashboard.GetStockForecastAsync(query.ToInput(), cancellationToken));

    [HttpGet("sales-by-product")]
    [EndpointSummary("Tabela analítica por produto, paginada e ordenada")]
    [EndpointDescription("Ordenação: NetAmount, GrossAmount, DiscountAmount, Units, Orders ou Name. " + FiltersDescription)]
    [ProducesResponseType<PagedResult<ProductSalesRow>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SalesByProduct([FromQuery] DashboardPagedQuery query, CancellationToken cancellationToken) =>
        Ok(await dashboard.GetProductSalesAsync(query.ToInput(), query.ToSort(), query.ToPage(), cancellationToken));

    [HttpGet("sales-by-customer")]
    [EndpointSummary("Tabela analítica por cliente, paginada e ordenada")]
    [EndpointDescription("Ordenação: NetAmount, GrossAmount, DiscountAmount, Units, Orders ou Name. " + FiltersDescription)]
    [ProducesResponseType<PagedResult<CustomerSalesRow>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SalesByCustomer([FromQuery] DashboardPagedQuery query, CancellationToken cancellationToken) =>
        Ok(await dashboard.GetCustomerSalesAsync(query.ToInput(), query.ToSort(), query.ToPage(), cancellationToken));

    [HttpGet("sales-by-order")]
    [EndpointSummary("Tabela analítica por pedido, paginada e ordenada")]
    [EndpointDescription("Ordenação: NetAmount, GrossAmount, DiscountAmount, Units, OrderDate ou Name (cliente). Com filtro de produto ou categoria, os valores são só dos itens filtrados. " + FiltersDescription)]
    [ProducesResponseType<PagedResult<OrderSalesRow>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SalesByOrder([FromQuery] DashboardPagedQuery query, CancellationToken cancellationToken) =>
        Ok(await dashboard.GetOrderSalesAsync(query.ToInput(), query.ToSort(), query.ToPage(), cancellationToken));

    [HttpGet("sales-by-product/export")]
    [EndpointSummary("Exporta em CSV a tabela por produto com todos os registros filtrados")]
    [ProducesResponseType<byte[]>(StatusCodes.Status200OK, "text/csv")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportSalesByProduct([FromQuery] DashboardSortedQuery query, CancellationToken cancellationToken)
    {
        var result = await dashboard.GetProductSalesAsync(query.ToInput(), query.ToSort(), null, cancellationToken);
        var csv = CsvWriter.Write(result.Items,
        [
            new("Produto (id)", r => CsvWriter.Integer(r.ProductId)),
            new("SKU", r => CsvWriter.Text(r.Sku)),
            new("Produto", r => CsvWriter.Text(r.ProductName)),
            new("Categoria", r => CsvWriter.Text(r.CategoryName)),
            new("Pedidos", r => CsvWriter.Integer(r.Orders)),
            new("Unidades", r => CsvWriter.Integer(r.Units)),
            new("Valor bruto (R$)", r => CsvWriter.Number(r.GrossAmount)),
            new("Desconto (R$)", r => CsvWriter.Number(r.DiscountAmount)),
            new("Valor líquido (R$)", r => CsvWriter.Number(r.NetAmount))
        ]);

        return File(csv, CsvContentType, FileName("vendas-por-produto", query));
    }

    [HttpGet("sales-by-customer/export")]
    [EndpointSummary("Exporta em CSV a tabela por cliente com todos os registros filtrados")]
    [ProducesResponseType<byte[]>(StatusCodes.Status200OK, "text/csv")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportSalesByCustomer([FromQuery] DashboardSortedQuery query, CancellationToken cancellationToken)
    {
        var result = await dashboard.GetCustomerSalesAsync(query.ToInput(), query.ToSort(), null, cancellationToken);
        var csv = CsvWriter.Write(result.Items,
        [
            new("Cliente (id)", r => CsvWriter.Integer(r.CustomerId)),
            new("Cliente", r => CsvWriter.Text(r.CustomerName)),
            new("Documento", r => CsvWriter.Text(r.CustomerDocument)),
            new("Pedidos", r => CsvWriter.Integer(r.Orders)),
            new("Unidades", r => CsvWriter.Integer(r.Units)),
            new("Valor bruto (R$)", r => CsvWriter.Number(r.GrossAmount)),
            new("Desconto (R$)", r => CsvWriter.Number(r.DiscountAmount)),
            new("Valor líquido (R$)", r => CsvWriter.Number(r.NetAmount))
        ]);

        return File(csv, CsvContentType, FileName("vendas-por-cliente", query));
    }

    [HttpGet("sales-by-order/export")]
    [EndpointSummary("Exporta em CSV a tabela por pedido com todos os registros filtrados")]
    [ProducesResponseType<byte[]>(StatusCodes.Status200OK, "text/csv")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportSalesByOrder([FromQuery] DashboardSortedQuery query, CancellationToken cancellationToken)
    {
        var result = await dashboard.GetOrderSalesAsync(query.ToInput(), query.ToSort(), null, cancellationToken);
        var csv = CsvWriter.Write(result.Items,
        [
            new("Pedido", r => CsvWriter.Integer(r.OrderId)),
            new("Data", r => CsvWriter.DateTime(TimeZoneInfo.ConvertTimeFromUtc(r.OrderDate, calendar.TimeZone))),
            new("Cliente (id)", r => CsvWriter.Integer(r.CustomerId)),
            new("Cliente", r => CsvWriter.Text(r.CustomerName)),
            new("Itens", r => CsvWriter.Integer(r.Items)),
            new("Unidades", r => CsvWriter.Integer(r.Units)),
            new("Valor bruto (R$)", r => CsvWriter.Number(r.GrossAmount)),
            new("Desconto (R$)", r => CsvWriter.Number(r.DiscountAmount)),
            new("Valor líquido (R$)", r => CsvWriter.Number(r.NetAmount))
        ]);

        return File(csv, CsvContentType, FileName("vendas-por-pedido", query));
    }

    private string FileName(string prefix, DashboardQuery query)
    {
        var filter = dashboard.Normalize(query.ToInput());
        return $"{prefix}_{filter.From:yyyy-MM-dd}_{filter.To:yyyy-MM-dd}.csv";
    }
}
