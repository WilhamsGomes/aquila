using Aquila.Api.Authorization;
using Aquila.Api.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Aquila.Api.Documentation;

public static class OpenApiSetup
{
    private const string BearerScheme = "Bearer";

    private const string Description = """
        API do sistema de gestão comercial Aquila: clientes, produtos, pedidos e estoque.

        **Autenticação:** faça login em `POST /api/auth/login`, copie o `accessToken` e informe-o em **Authorize**.
        Todos os endpoints exigem token, exceto o login.

        **Perfis:** Admin cadastra e altera; Operator opera pedidos; Manager consulta e acessa o dashboard.
        O perfil exigido aparece na descrição de cada endpoint.

        **Erros:** sempre no formato ProblemDetails (RFC 9457), com `title`, `detail` e `traceId`.
        Erros das procedures de pedido trazem também `code`:

        | Código | Situação | HTTP |
        |---|---|---|
        | AQ001 | Pedido não encontrado | 404 |
        | AQ002 | Status não permite a operação | 409 |
        | AQ003 | Pedido sem itens | 422 |
        | AQ004 | Cliente inativo | 422 |
        | AQ005 | Produto inativo | 422 |
        | AQ006 | Estoque insuficiente | 409 |
        """;

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Aquila API",
                    Version = "v1",
                    Description = Description
                };

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Token obtido em POST /api/auth/login."
                };

                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, _, _) =>
            {
                foreach (var (code, response) in operation.Responses ?? [])
                {
                    if (!int.TryParse(code, out var status) || status < 400 || response is not OpenApiResponse concrete)
                        continue;

                    concrete.Description = ProblemDetailsSetup.TitleFor(status) ?? concrete.Description;
                    if (concrete.Content?.Values.FirstOrDefault()?.Schema is { } schema)
                        concrete.Content = new Dictionary<string, OpenApiMediaType>
                        {
                            ["application/problem+json"] = new() { Schema = schema }
                        };
                }

                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                if (metadata.OfType<IAllowAnonymous>().Any())
                    return Task.CompletedTask;

                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = []
                });

                operation.Responses ??= new OpenApiResponses();
                operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Token ausente, inválido ou expirado." });

                var roles = AllowedRoles(metadata);
                if (roles is not null)
                {
                    operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Perfil sem permissão para esta operação." });
                    var allowed = $"**Perfis autorizados:** {string.Join(", ", roles)}.";
                    operation.Description = string.IsNullOrEmpty(operation.Description)
                        ? allowed
                        : $"{operation.Description}\n\n{allowed}";
                }

                return Task.CompletedTask;
            });
        });

        return services;
    }

    public static WebApplication UseApiDocumentation(this WebApplication app)
    {
        app.MapOpenApi().AllowAnonymous();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "Aquila API v1");
            options.DocumentTitle = "Aquila API";
            options.EnablePersistAuthorization();
        });
        app.MapGet("/", () => Results.Redirect("/swagger")).AllowAnonymous().ExcludeFromDescription();

        return app;
    }

    private static IReadOnlyList<string>? AllowedRoles(IList<object> metadata)
    {
        var policies = metadata
            .OfType<IAuthorizeData>()
            .Select(a => a.Policy)
            .OfType<string>()
            .Distinct()
            .ToList();

        if (policies.Count == 0)
            return null;

        return policies
            .Select(p => Policies.Roles[p].AsEnumerable())
            .Aggregate((current, next) => current.Intersect(next))
            .Select(r => r.ToString())
            .ToList();
    }
}
