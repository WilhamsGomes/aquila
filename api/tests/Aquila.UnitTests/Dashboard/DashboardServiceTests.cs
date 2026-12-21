using Aquila.Application.Abstractions;
using Aquila.Application.Common;
using Aquila.Application.Dashboard;
using Aquila.Application.Orders;
using Aquila.Domain.Exceptions;
using Microsoft.Extensions.Time.Testing;

namespace Aquila.UnitTests.Dashboard;

public class DashboardServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 2, 30, 0, TimeSpan.Zero);

    private readonly FakeDashboardQueries _queries = new();
    private readonly DashboardService _service;

    public DashboardServiceTests()
    {
        _service = new DashboardService(_queries, new BusinessCalendar(new FakeTimeProvider(Now)));
    }

    private static DashboardFilterInput Period(string from, string to) =>
        new(DateOnly.Parse(from), DateOnly.Parse(to), null, null, null);

    [Fact]
    public void Sem_datas_usa_os_ultimos_30_dias_no_fuso_de_negocio()
    {
        var filter = _service.Normalize(new DashboardFilterInput(null, null, null, null, null));

        Assert.Equal(new DateOnly(2026, 12, 18), filter.To);
        Assert.Equal(new DateOnly(2026, 11, 19), filter.From);
        Assert.Equal(30, filter.Days);
    }

    [Fact]
    public void Periodo_anterior_tem_a_mesma_duracao_e_termina_na_vespera()
    {
        var previous = _service.Normalize(Period("2026-12-01", "2026-12-10")).PreviousPeriod();

        Assert.Equal(new DateOnly(2026, 11, 21), previous.From);
        Assert.Equal(new DateOnly(2026, 11, 30), previous.To);
    }

    [Fact]
    public void Data_inicial_maior_que_a_final_e_rejeitada()
    {
        Assert.Throws<DomainException>(() => _service.Normalize(Period("2026-12-10", "2026-12-01")));
    }

    [Fact]
    public void Periodo_maximo_e_de_731_dias()
    {
        Assert.Equal(731, _service.Normalize(Period("2025-01-01", "2027-01-01")).Days);
        Assert.Throws<DomainException>(() => _service.Normalize(Period("2024-12-31", "2027-01-01")));
    }

    [Fact]
    public async Task Resumo_calcula_ticket_medio_e_crescimento()
    {
        _queries.Totals.Enqueue(new SalesTotals { Revenue = 1500m, Orders = 4, ActiveCustomers = 3 });
        _queries.Totals.Enqueue(new SalesTotals { Revenue = 1000m, Orders = 3, ActiveCustomers = 3 });

        var summary = await _service.GetSummaryAsync(Period("2026-12-01", "2026-12-10"));

        Assert.Equal(375m, summary.Current.AverageTicket);
        Assert.Equal(333.33m, summary.Previous.AverageTicket);
        Assert.Equal(50m, summary.RevenueGrowth);
        Assert.Equal(33.33m, summary.OrdersGrowth);
        Assert.Equal(0m, summary.ActiveCustomersGrowth);
    }

    [Fact]
    public async Task Crescimento_e_nulo_quando_o_periodo_anterior_e_zero()
    {
        _queries.Totals.Enqueue(new SalesTotals { Revenue = 800m, Orders = 1, ActiveCustomers = 1 });
        _queries.Totals.Enqueue(new SalesTotals());

        var summary = await _service.GetSummaryAsync(Period("2026-12-01", "2026-12-10"));

        Assert.Null(summary.RevenueGrowth);
        Assert.Null(summary.OrdersGrowth);
        Assert.Null(summary.AverageTicketGrowth);
        Assert.Equal(0m, summary.Previous.AverageTicket);
    }

    [Theory]
    [InlineData("2026-10-18", "2026-12-18", RevenueGranularity.Day)]
    [InlineData("2026-10-17", "2026-12-18", RevenueGranularity.Month)]
    public async Task Granularidade_automatica_por_dia_ate_62_dias(string from, string to, RevenueGranularity expected)
    {
        var evolution = await _service.GetRevenueEvolutionAsync(Period(from, to), null);

        Assert.Equal(expected, evolution.Granularity);
        Assert.All(_queries.RequestedGranularities, g => Assert.Equal(expected, g));
    }

    [Fact]
    public async Task Ordenacao_por_data_nao_existe_na_tabela_de_produtos()
    {
        await Assert.ThrowsAsync<DomainException>(() => _service.GetProductSalesAsync(
            Period("2026-12-01", "2026-12-10"),
            new DashboardSort(DashboardSortField.OrderDate, SortDirection.Desc),
            new DashboardPage(1, 20)));
    }

    [Fact]
    public async Task Previsao_de_ruptura_usa_hoje_no_fuso_de_negocio_e_padroes_de_30_dias()
    {
        var result = await _service.GetStockForecastAsync(new StockForecastInput(null, null, 3));

        Assert.Equal((new DateOnly(2026, 12, 18), 30, 30, (int?)3), _queries.ForecastRequest);
        Assert.Equal(new DateOnly(2026, 12, 18), result.ReferenceDate);
        Assert.Equal(30, result.WindowDays);
        Assert.Equal(30, result.HorizonDays);
    }

    [Theory]
    [InlineData(6, 30)]
    [InlineData(181, 30)]
    [InlineData(30, 0)]
    [InlineData(30, 91)]
    public async Task Previsao_de_ruptura_rejeita_janela_ou_horizonte_fora_dos_limites(int windowDays, int horizonDays)
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            _service.GetStockForecastAsync(new StockForecastInput(windowDays, horizonDays, null)));
        Assert.Null(_queries.ForecastRequest);
    }

    private sealed class FakeDashboardQueries : IDashboardQueries
    {
        public Queue<SalesTotals> Totals { get; } = new();
        public List<RevenueGranularity> RequestedGranularities { get; } = [];

        public Task<SalesTotals> GetTotalsAsync(DashboardFilter filter, CancellationToken cancellationToken = default) =>
            Task.FromResult(Totals.Count > 0 ? Totals.Dequeue() : new SalesTotals());

        public Task<long> CountCriticalStockAsync(long? productId, int? categoryId, CancellationToken cancellationToken = default) =>
            Task.FromResult(0L);

        public Task<IReadOnlyList<RevenuePoint>> GetRevenueSeriesAsync(
            DashboardFilter filter, RevenueGranularity granularity, CancellationToken cancellationToken = default)
        {
            RequestedGranularities.Add(granularity);
            return Task.FromResult<IReadOnlyList<RevenuePoint>>([]);
        }

        public Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(DashboardFilter filter, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TopProductDto>>([]);

        public Task<IReadOnlyList<CategoryRevenueDto>> GetRevenueByCategoryAsync(DashboardFilter filter, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CategoryRevenueDto>>([]);

        public Task<PagedResult<ProductSalesRow>> GetProductSalesAsync(
            DashboardFilter filter, DashboardSort sort, DashboardPage? page, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<ProductSalesRow>([], 1, 20, 0));

        public Task<PagedResult<CustomerSalesRow>> GetCustomerSalesAsync(
            DashboardFilter filter, DashboardSort sort, DashboardPage? page, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<CustomerSalesRow>([], 1, 20, 0));

        public Task<PagedResult<OrderSalesRow>> GetOrderSalesAsync(
            DashboardFilter filter, DashboardSort sort, DashboardPage? page, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<OrderSalesRow>([], 1, 20, 0));

        public (DateOnly ReferenceDate, int WindowDays, int HorizonDays, int? CategoryId)? ForecastRequest { get; private set; }

        public Task<IReadOnlyList<StockForecastRow>> GetStockForecastAsync(
            DateOnly referenceDate, int windowDays, int horizonDays, int? categoryId, CancellationToken cancellationToken = default)
        {
            ForecastRequest = (referenceDate, windowDays, horizonDays, categoryId);
            return Task.FromResult<IReadOnlyList<StockForecastRow>>([]);
        }
    }
}
