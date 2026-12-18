using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.WebUtilities;

namespace Aquila.Api.Errors;

public static class ProblemDetailsSetup
{
    private const string DefaultValidationTitle = "One or more validation errors occurred.";
    private const string DefaultServerErrorTitle = "An error occurred while processing your request.";
    private const string InvalidJsonMessage = "Valor inválido ou JSON malformado.";

    private static readonly Dictionary<int, string> Titles = new()
    {
        [StatusCodes.Status400BadRequest] = "Dados inválidos",
        [StatusCodes.Status401Unauthorized] = "Não autenticado",
        [StatusCodes.Status403Forbidden] = "Acesso negado",
        [StatusCodes.Status404NotFound] = "Recurso não encontrado",
        [StatusCodes.Status405MethodNotAllowed] = "Método não permitido",
        [StatusCodes.Status409Conflict] = "Conflito",
        [StatusCodes.Status415UnsupportedMediaType] = "Tipo de conteúdo não suportado",
        [StatusCodes.Status422UnprocessableEntity] = "Regra de negócio violada",
        [StatusCodes.Status500InternalServerError] = "Erro interno",
        [StatusCodes.Status503ServiceUnavailable] = "Serviço indisponível"
    };

    public static string? TitleFor(int status) => Titles.GetValueOrDefault(status);

    public static IServiceCollection AddApiProblemDetails(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var problem = context.ProblemDetails;
            var status = problem.Status ?? context.HttpContext.Response.StatusCode;

            if (IsFrameworkDefaultTitle(problem.Title, status) && Titles.TryGetValue(status, out var title))
                problem.Title = title;
        });

        services.AddExceptionHandler<ApiExceptionHandler>();

        services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = context =>
            {
                var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
                var problem = factory.CreateValidationProblemDetails(context.HttpContext, Sanitize(context.ModelState));

                return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
            });

        services.Configure<MvcOptions>(options =>
        {
            options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

            var messages = options.ModelBindingMessageProvider;
            messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"O valor '{value}' não é válido para {field}.");
            messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"O valor '{value}' não é válido.");
            messages.SetUnknownValueIsInvalidAccessor(field => $"O valor informado não é válido para {field}.");
            messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "O valor informado não é válido.");
            messages.SetValueIsInvalidAccessor(value => $"O valor '{value}' é inválido.");
            messages.SetValueMustBeANumberAccessor(field => $"O campo {field} deve ser um número.");
            messages.SetNonPropertyValueMustBeANumberAccessor(() => "O campo deve ser um número.");
            messages.SetValueMustNotBeNullAccessor(value => $"O valor '{value}' é inválido.");
            messages.SetMissingBindRequiredValueAccessor(field => $"O campo {field} é obrigatório.");
            messages.SetMissingKeyOrValueAccessor(() => "Um valor é obrigatório.");
            messages.SetMissingRequestBodyRequiredValueAccessor(() => "O corpo da requisição é obrigatório.");
        });

        return services;
    }

    private static bool IsFrameworkDefaultTitle(string? title, int status) =>
        title is null or DefaultValidationTitle or DefaultServerErrorTitle
        || title == ReasonPhrases.GetReasonPhrase(status);

    private static ModelStateDictionary Sanitize(ModelStateDictionary modelState)
    {
        if (modelState.TryGetValue(string.Empty, out var bodyEntry) && bodyEntry.Errors.Count > 0)
        {
            var body = new ModelStateDictionary();
            foreach (var error in bodyEntry.Errors)
                body.AddModelError("body", error.ErrorMessage);
            return body;
        }

        var jsonErrors = modelState
            .Where(entry => entry.Key.StartsWith('$') && entry.Value is { Errors.Count: > 0 })
            .Select(entry => entry.Key)
            .ToList();

        if (jsonErrors.Count == 0)
            return modelState;

        var sanitized = new ModelStateDictionary();
        foreach (var key in jsonErrors)
            sanitized.AddModelError(key.Length > 2 ? key[2..] : "body", InvalidJsonMessage);

        return sanitized;
    }
}
