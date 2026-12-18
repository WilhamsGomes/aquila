using System.Text.Json.Serialization;
using Aquila.Api.Authorization;
using Aquila.Application;
using Aquila.Infrastructure;
using Aquila.Infrastructure.Persistence.Seed;
using Aquila.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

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
builder.Services.AddOpenApi();

var app = builder.Build();

if (jwtOptions.UsesEphemeralKey)
    app.Logger.LogWarning("Jwt:Secret não configurado: usando chave temporária. Os tokens deixam de valer ao reiniciar a API.");

await app.Services.InitializeDatabaseAsync(app.Configuration);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
