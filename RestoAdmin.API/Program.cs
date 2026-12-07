using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using RestoAdmin.API.Extensions;
using RestoAdmin.API.Middleware;
using RestoAdmin.Application;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Infrastructure;
using RestoAdmin.Infrastructure.Storage;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp",
        policy =>
        {
            // Orígenes permitidos: el dashboard, la web de marketing en local y
            // GitHub Pages. Al publicar el dominio real, añadirlo aquí.
            policy.WithOrigins(
                      "https://ReyesXTech.github.io",
                      "http://localhost:4200",
                      "http://localhost:8080")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
});

// Serilog
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console());

// Add services
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddApiServices(builder.Configuration);

// Límite de intentos por IP en los endpoints de autenticación. Sin esto, el
// "olvidé mi contraseña" es un cañón de correos contra tus propios usuarios.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.AddMemoryCache();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.Configure<StorageSettings>(
    builder.Configuration.GetSection("StorageSettings"));

builder.Services.AddScoped<IFileStorage, LocalFileStorage>();

// Configurar Swagger para que acepte API Key
builder.Services.Configure<SwaggerGenOptions>(options =>
{
    options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Description = "API Key needed to access the endpoints. X-Api-Key: {your key}",
        In = ParameterLocation.Header,
        Name = "X-Api-Key",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "ApiKeyScheme"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

await app.InitializeDatabaseAsync();

// 3. Configurar el middleware para servir archivos estáticos desde la carpeta externa
var storageSettings = app.Services.GetRequiredService<IOptions<StorageSettings>>().Value;
if (!Directory.Exists(storageSettings.BasePath))
    Directory.CreateDirectory(storageSettings.BasePath);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(storageSettings.BasePath),
    RequestPath = storageSettings.RequestPath
});

// Middleware pipeline
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
  //  app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}


//app.UseHttpsRedirection();

//app.UseRouting();

app.UseCors("AllowAngularApp");

app.UseAuthentication();

// Resuelve el restaurante del request (JWT → X-Tenant-Slug → API key del bot).
// Va después de autenticar y antes de autorizar/main: a partir de aquí el
// DbContext filtra todo por ese tenant.
app.UseMiddleware<TenantResolutionMiddleware>();

app.UseAuthorization();

app.UseRateLimiter();

app.MapControllers();

app.Run();