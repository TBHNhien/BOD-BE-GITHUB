using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Converters;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Common.Resources;
using Application.Handlers.Seeders.Commands.SeedAddressData;
using Application.Handlers.Seeders.Commands.SeedDefaultData;
using Application.Interfaces.Services;
using Infrastructure.Common;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using OpenIddict.Abstractions;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Context;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using WebApi.Extensions;
using WebApi.Hubs;
using WebApi.Middlewares;
using WebApi.Services;
using WebApi.SignalR;

namespace WebApi;

public static class ConfigureServices
{
    public static void AddWebApiServices(this IServiceCollection services, IConfiguration configuration,
        IWebHostEnvironment env)
    {
        services.AddHttpContextAccessor();
        services.AddHttpClient();
        services.AddMemoryCache();
        services.AddHealthChecks();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.ContentType = "application/json";
                await context.HttpContext.Response.WriteAsJsonAsync(new { message = MessageConstants.User.LoginRateLimitExceeded },
                    cancellationToken: token);
            };

            options.AddPolicy("AuthRateLimit", context =>
            {
                var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
                var ip = !string.IsNullOrWhiteSpace(forwardedFor)
                    ? forwardedFor.Split(',')[0].Trim()
                    : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter($"login:ip:{ip}", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
            });
        });
        services.AddEndpointServices(typeof(Program));
        services.AddLocalization(options => options.ResourcesPath = "");
        services.Configure<RequestLocalizationOptions>(options =>
        {
            string[] supportedCultures = ["vi", "en", "zh", "zh-Hans", "zh-CN"];
            options.SetDefaultCulture("vi")
                .AddSupportedCultures(supportedCultures)
                .AddSupportedUICultures(supportedCultures);
            options.RequestCultureProviders =
            [
                new AcceptLanguageHeaderRequestCultureProvider(),
                new QueryStringRequestCultureProvider(),
                new CookieRequestCultureProvider()
            ];
        });

        var appConfig = configuration.GetSection(nameof(AppConfig)).Get<AppConfig>()!;
        var azureConfig = configuration.GetSection(nameof(AzureConfig)).Get<AzureConfig>()!;

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
            .AddJwtBearer(options =>
            {
                options.Authority = appConfig.SelfUrl;
                options.RequireHttpsMetadata = false;
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = false,

                    RoleClaimType = OpenIddictConstants.Claims.Role,
                    NameClaimType = OpenIddictConstants.Claims.Name
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) &&
                            path.StartsWithSegments("/notification-hub"))
                            context.Token = accessToken;

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddOpenIddict()
            .AddCore(options =>
            {
                options.UseEntityFrameworkCore()
                    .UseDbContext<MebiCoreDbContext>()
                    .ReplaceDefaultEntities<ulong>();
            })
            .AddServer(options =>
            {
                options.UseReferenceRefreshTokens();

                options
                    .SetAccessTokenLifetime(TimeSpan.FromMinutes(30))
                    .SetRefreshTokenLifetime(TimeSpan.FromDays(7));

                options
                    .SetTokenEndpointUris("connect/token")
                    .SetAuthorizationEndpointUris("connect/authorize")
                    .SetUserInfoEndpointUris("connect/userinfo")
                    .SetRevocationEndpointUris("/connect/revocation")
                    .SetEndSessionEndpointUris("connect/logout")
                    .SetJsonWebKeySetEndpointUris(".well-known/jwks")
                    .SetConfigurationEndpointUris(".well-known/openid-configuration");

                options
                    .AllowPasswordFlow()
                    .AllowRefreshTokenFlow()
                    .AllowAuthorizationCodeFlow()
                    .RequireProofKeyForCodeExchange();

                options.SetIssuer(new Uri(appConfig.SelfUrl!));

                if (env.IsDevelopment())
                    options.AddDevelopmentEncryptionCertificate()
                        .AddDevelopmentSigningCertificate();

                options.DisableAccessTokenEncryption();

                options.RegisterScopes(
                    "openid", "profile", "email",
                    "offline_access", "roles");

                options.UseAspNetCore()
                    .EnableTokenEndpointPassthrough()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableUserInfoEndpointPassthrough()
                    .EnableEndSessionEndpointPassthrough()
                    .DisableTransportSecurityRequirement();
            })
            .AddValidation(options =>
            {
                options.UseLocalServer();
                options.UseAspNetCore();
            });

        services.AddAuthorization();

        services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
        {
            options.SerializerOptions.PropertyNamingPolicy =
                AppConstants.JsonSerializerOptions.PropertyNamingPolicy;
            options.SerializerOptions.ReferenceHandler =
                AppConstants.JsonSerializerOptions.ReferenceHandler;
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            options.SerializerOptions.Converters.Add(new TimeOnlyJsonConverter());
            options.SerializerOptions.Converters.Add(new DateTimeUtcConverter());
            options.SerializerOptions.Converters.Add(new NullableDateTimeUtcConverter());
        });

        // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
        services.AddEndpointsApiExplorer();
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, context, cancellationToken) =>
            {
                document.Info.Title = "MebiCore API";
                document.Info.Version = "v1";

                document.Servers =
                [
                    new OpenApiServer
        {
            Url = appConfig.SelfUrl!.TrimEnd('/')
        }
                ];

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes["BearerAuth"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Nhập JWT access token. Không cần nhập chữ 'Bearer'."
                };

                document.Security ??= [];

                document.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("BearerAuth", document)] = []
                });

                return Task.CompletedTask;
            });
            options.AddSchemaTransformer(NormalizeNumericSchemaTypesAsync);
        });

        services.AddSingleton<IAuthorizationMiddlewareResultHandler, CustomAuthorizationMiddlewareResultHandler>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IClientInfoService, ClientInfoService>();
        services.AddSingleton<IUserIdProvider, CustomUserIdProvider>();
        services.AddScoped<INotificationSender, SignalRNotificationSender>();
        services.AddSingleton<IUserLanguageService, UserLanguageService>();


        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
    }

    private static Task NormalizeNumericSchemaTypesAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        var targetType = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;

        if (targetType == typeof(byte) ||
            targetType == typeof(sbyte) ||
            targetType == typeof(short) ||
            targetType == typeof(ushort) ||
            targetType == typeof(int) ||
            targetType == typeof(uint) ||
            targetType == typeof(long) ||
            targetType == typeof(ulong))
        {
            schema.Type = JsonSchemaType.Integer;
        }
        else if (targetType == typeof(float) ||
                 targetType == typeof(double) ||
                 targetType == typeof(decimal))
        {
            schema.Type = JsonSchemaType.Number;
        }

        return Task.CompletedTask;
    }

    public static async Task ConfigureWebApi(this WebApplication app)
    {
        var appConfig = app.Configuration.GetSection(nameof(AppConfig)).Get<AppConfig>()!;

        if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing") || app.Environment.IsStaging())
        {
            await app.UseAutoMigrateDatabase<MebiCoreDbContext>();
        }
        else
        {
            app.Logger.LogInformation("Skipping automatic database migration in Production.");
        }

        await OpenIddictSeeder.SeedAsync(app.Services);

        using (var scope = app.Services.CreateScope())
        {
            var localizer = scope.ServiceProvider.GetRequiredService<IStringLocalizer<Messages>>();
            L.SetLocalizer(localizer);

            await app.UseAutoRunSeedCommand<SeedDefaultDataCommand>();
            await app.UseAutoRunSeedCommand<SeedAddressDataCommand>();
        }

        app.UseForwardedHeaders();
        app.UseHealthChecks("/health");

        if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing") || app.Environment.IsStaging())
        {
            app.MapOpenApi();
            app.MapScalarApiReference(options =>
            {
                options
                    .WithTitle("MebiCore API Documentation")
                    .WithTheme(ScalarTheme.Mars)
                    .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient)
                    .AddPreferredSecuritySchemes("BearerAuth")
                    .EnablePersistentAuthentication();
            });

            app.UseCors(x => x
                .AllowAnyMethod()
                .AllowAnyHeader()
                .SetIsOriginAllowed(_ => true)
                .AllowCredentials()
            );
        }
        else
        {
            var allowedOrigins = app.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            app.UseCors(x => x
                .WithOrigins(allowedOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials()
            );
        }

        app.UseWebSockets();
        app.UseRouting();
        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate =
                "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms (UA: {UserAgent})";
            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                var clientIp = httpContext.Connection.RemoteIpAddress?.ToString();
                var userAgent = httpContext.Request.Headers.UserAgent.ToString();
                var userId = httpContext.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                             ?? httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);

                diagnosticContext.Set("ClientIp", string.IsNullOrWhiteSpace(clientIp) ? "-" : clientIp);
                diagnosticContext.Set("UserAgent", string.IsNullOrWhiteSpace(userAgent) ? "-" : userAgent);
                if (!string.IsNullOrWhiteSpace(userId))
                    diagnosticContext.Set("UserId", userId);
            };
        });

        app.UseAuthentication();

        app.Use(async (context, next) =>
        {
            var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "-";
            var userId = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                         ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);

            using (LogContext.PushProperty("ClientIp", clientIp))
            using (LogContext.PushProperty("UserId", string.IsNullOrWhiteSpace(userId) ? "anonymous" : userId))
            {
                await next();
            }
        });

        app.UseRateLimiter();

        app.UseMiddleware<AccessTokenBlacklistMiddleware>();
        app.UseMiddleware<GlobalExceptionHandler>();

        app.UseAuthorization();
        app.UseStaticFiles();

        app.MapEndpoints(typeof(Program));
        app.MapHub<NotificationHub>("/notification-hub")
            .RequireAuthorization();
    }
}
