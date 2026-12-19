using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Aquila.Api.Authorization;
using Aquila.Api.Documentation;
using Aquila.Api.Errors;
using Aquila.Api.Logging;
using Aquila.Application;
using Aquila.Infrastructure;
using Aquila.Infrastructure.Persistence.Seed;
using Aquila.Infrastructure.Security;
using Microsoft.Extensions.Logging.Console;

const string healthPath = "/health";

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JsonConsoleFormatterOptions>(options =>
    options.JsonWriterOptions = new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

var jwtOptions = JwtOptions.FromConfiguration(builder.Configuration, requireConfiguredSecret: builder.Environment.IsProduction());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, jwtOptions);
builder.Services.AddJwtAuthentication(jwtOptions);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddApiProblemDetails();
builder.Services.AddApiDocumentation();

var app = builder.Build();

if (jwtOptions.UsesEphemeralKey)
    app.Logger.LogWarning("Jwt:Secret não configurado: usando chave temporária. Os tokens deixam de valer ao reiniciar a API.");

await app.Services.InitializeDatabaseAsync(app.Configuration);

app.UseWhen(
    context => !context.Request.Path.StartsWithSegments(healthPath),
    branch => branch.UseMiddleware<RequestLoggingMiddleware>());
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Configuration.GetValue("OpenApi:Enabled", app.Environment.IsDevelopment()))
    app.UseApiDocumentation();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks(healthPath).AllowAnonymous();

app.Run();
