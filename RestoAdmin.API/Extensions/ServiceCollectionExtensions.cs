using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using RestoAdmin.API.Auth;
using RestoAdmin.Application.Common.Models;
using System.Text;

namespace RestoAdmin.API.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Esquema "paraguas" que decide si la petición se autentica con JWT o con API key.
    ///
    /// Por qué hace falta: <c>UseAuthentication</c> solo ejecuta el esquema por
    /// defecto. Si el de por defecto fuera JWT, la API key no se resolvería hasta
    /// la fase de autorización, y entonces el middleware de tenant (que corre antes)
    /// no vería el claim <c>tenant_id</c>. Con este selector, ambas vías se resuelven
    /// en el mismo punto.
    /// </summary>
    public const string MultiScheme = "MultiScheme";

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        // JWT (todo igual)
        var jwtSection = configuration.GetSection("Jwt");
        var jwtSettings = jwtSection.Get<JwtSettings>();
        if (jwtSettings is null)
            throw new InvalidOperationException("JWT settings are not configured.");

        var key = Encoding.ASCII.GetBytes(jwtSettings.SecretKey);

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = MultiScheme;
            options.DefaultChallengeScheme = MultiScheme;
        })
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                // El dashboard manda el token en una cookie httpOnly (no accesible
                // desde JavaScript). El header Bearer se mantiene para Swagger,
                // scripts y el bot (aunque el bot usa X-Api-Key).
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (string.IsNullOrEmpty(context.Token) &&
                            context.Request.Cookies.TryGetValue(AuthCookies.Access, out var cookieToken) &&
                            !string.IsNullOrEmpty(cookieToken))
                        {
                            context.Token = cookieToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            })
              .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(
                ApiKeyAuthenticationHandler.SchemeName, null)
              .AddPolicyScheme(MultiScheme, "JWT o API key según la cabecera", options =>
              {
                  // Si viene X-Api-Key, es el bot; si no, es el dashboard (JWT).
                  options.ForwardDefaultSelector = context =>
                      context.Request.Headers.ContainsKey(ApiKeyAuthenticationHandler.HeaderName)
                          ? ApiKeyAuthenticationHandler.SchemeName
                          : JwtBearerDefaults.AuthenticationScheme;
              });

        services.AddAuthorization(options =>
        {
            var defaultAuthorizationPolicyBuilder = new AuthorizationPolicyBuilder(
                JwtBearerDefaults.AuthenticationScheme,
                ApiKeyAuthenticationHandler.SchemeName);
            defaultAuthorizationPolicyBuilder = defaultAuthorizationPolicyBuilder.RequireAuthenticatedUser();
            options.DefaultPolicy = defaultAuthorizationPolicyBuilder.Build();
        });

        // Swagger JWT Bearer
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new() { Title = "RestoAdmin API", Version = "v1" });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "Bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\""
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }
}