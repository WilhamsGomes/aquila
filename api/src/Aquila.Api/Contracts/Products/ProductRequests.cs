using System.ComponentModel.DataAnnotations;

namespace Aquila.Api.Contracts.Products;

public record CreateProductRequest(
    [Range(1, int.MaxValue, ErrorMessage = "A categoria é obrigatória.")]
    int CategoryId,
    [Required(ErrorMessage = "O SKU é obrigatório.")]
    [StringLength(50, ErrorMessage = "O SKU deve ter no máximo 50 caracteres.")]
    string Sku,
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(150, ErrorMessage = "O nome deve ter no máximo 150 caracteres.")]
    string Name,
    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "O preço deve ser maior que zero.")]
    decimal Price,
    [Range(0, int.MaxValue, ErrorMessage = "O estoque inicial não pode ser negativo.")]
    int StockQuantity,
    [Range(0, int.MaxValue, ErrorMessage = "O estoque mínimo não pode ser negativo.")]
    int MinStock);

public record UpdateProductRequest(
    [Range(1, int.MaxValue, ErrorMessage = "A categoria é obrigatória.")]
    int CategoryId,
    [Required(ErrorMessage = "O SKU é obrigatório.")]
    [StringLength(50, ErrorMessage = "O SKU deve ter no máximo 50 caracteres.")]
    string Sku,
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(150, ErrorMessage = "O nome deve ter no máximo 150 caracteres.")]
    string Name,
    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "O preço deve ser maior que zero.")]
    decimal Price,
    [Range(0, int.MaxValue, ErrorMessage = "O estoque mínimo não pode ser negativo.")]
    int MinStock);
