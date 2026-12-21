using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Aquila.Application.Dashboard;

namespace Aquila.Api.Contracts.Dashboard;

public class StockForecastQuery
{
    [Description("Dias de vendas usados para calcular a demanda média diária. Padrão: 30.")]
    [Range(DashboardService.MinForecastWindowDays, DashboardService.MaxForecastWindowDays)]
    public int? WindowDays { get; init; }

    [Description("Só retorna produtos que esgotam dentro deste número de dias. Padrão: 30.")]
    [Range(1, DashboardService.MaxForecastHorizonDays)]
    public int? HorizonDays { get; init; }

    [Description("Id da categoria.")]
    public int? CategoryId { get; init; }

    public StockForecastInput ToInput() => new(WindowDays, HorizonDays, CategoryId);
}
