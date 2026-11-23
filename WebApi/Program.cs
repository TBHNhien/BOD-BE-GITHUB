#region Original generated code region

// var builder = WebApplication.CreateBuilder(args);
//
// // Add services to the container.
//
// builder.Services.AddControllers();
// // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
// builder.Services.AddEndpointsApiExplorer();
// builder.Services.AddSwaggerGen();
//
// var app = builder.Build();
//
// // Configure the HTTP request pipeline.
// if (app.Environment.IsDevelopment())
// {
//     app.UseSwagger();
//     app.UseSwaggerUI();
// }
//
// app.UseHttpsRedirection();
//
// app.UseAuthorization();
//
// app.MapControllers();
//
// app.Run();

#endregion

/* ==================================================================================================== */

using System.Text.Json.Serialization;
using Application;
using Application.Common.Configs;
using Application.Common.Constants;
using Infrastructure;
using Mapster;
using Microsoft.AspNetCore.Diagnostics;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Debugging;
using Serilog.Events;
using WebApi;

try
{
    Log.Information("Starting web application!");

    var builder = WebApplication.CreateBuilder(args);

    MappingConfigurations(builder);
    ConfigureLogging(builder.Configuration);
    TypeAdapterConfig.GlobalSettings.Default.IgnoreNullValues(true);

    // Add serilog to application
    if (
        !AppDomain.CurrentDomain.GetAssemblies()
            .Any(a => a.GetName().FullName.StartsWith("Microsoft.EntityFrameworkCore.Design"))
    )
    {
        builder.Logging.ClearProviders();
        builder.Host.UseSerilog(Log.Logger, true);
    }

    // Add services to the container.
    builder.Services.AddApplicationServices(builder.Configuration);
    builder.Services.AddInfrastructureServices(builder.Configuration);
    builder.Services.AddWebApiServices(builder.Configuration, builder.Environment);

    builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

    var allowLocalhost = builder.Environment.IsDevelopment();
    var originsAllowed = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    builder.Services.AddCors(c =>
    {
        c.AddPolicy("AnyOrigin", o =>
        {
            o.WithOrigins(originsAllowed)
             .AllowAnyHeader()
             .AllowCredentials()
             .AllowAnyMethod()
             .SetIsOriginAllowedToAllowWildcardSubdomains();

            if (allowLocalhost)
            {
                var wildcardCheck = o.Build().IsOriginAllowed;
                o.SetIsOriginAllowed(origin =>
                {
                    if (Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.Host == "localhost")
                        return true;
                    return wildcardCheck(origin);
                });
            }
        });
    });
    builder.Services.AddDistributedMemoryCache();
    var app = builder.Build();

    app.UseRequestLocalization();
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            var exception = context.Features
                .Get<IExceptionHandlerPathFeature>()?.Error;

            if (exception is DbUpdateException dbEx &&
                dbEx.InnerException is PostgresException pgEx &&
                pgEx.SqlState == "23505")
            {
                context.Response.StatusCode = 409;

                await context.Response.WriteAsJsonAsync(new
                {
                    message = MessageConstants.Http.DuplicateData
                });

                return;
            }

            throw exception!;
        });
    });
    await app.ConfigureWebApi();

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly!");
}
finally
{
    await Log.CloseAndFlushAsync();
}

return;

void ConfigureLogging(IConfiguration configurationRoot)
{
    var outputTemplate =
        "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] [{SourceContext}] [Request:{RequestId}] [Trace:{TraceId}] [User:{UserId}] [IP:{ClientIp}] {Message:lj}{NewLine}{Exception}";

    SelfLog.Enable(msg =>
    {
        try
        {
            Console.Error.WriteLine(msg);

            Directory.CreateDirectory("logs");
            File.AppendAllText(
                $"logs/serilog-selflog-{DateTimeOffset.Now:yyyyMMdd}.txt",
                $"{DateTimeOffset.Now:O} {msg}{Environment.NewLine}"
            );
        }
        catch
        {
        }
    });

    var loggerConfig = new LoggerConfiguration()
        .Destructure.ToMaximumDepth(5)
        .MinimumLevel.ControlledBy(SerilogConfig.LoggingLevelSwitch)

        // Giảm noise framework
        .MinimumLevel.Override("System", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.AspNetCore.SignalR", LogEventLevel.Error)
        .MinimumLevel.Override("Microsoft.AspNetCore.Http.Connections", LogEventLevel.Error)
        .MinimumLevel.Override("MassTransit", LogEventLevel.Warning)
        .MinimumLevel.Override("Quartz", LogEventLevel.Warning)
        .MinimumLevel.Override("Azure", LogEventLevel.Warning)

        // Enrich
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithProcessId()
        .WriteTo.Console(outputTemplate: outputTemplate)
        
        .WriteTo.Logger(lc => lc
            .Filter.ByIncludingOnly(FromAppSourceContext)
            .WriteTo.Async(c => c.File(
                    "logs/application/application-.log",
                    rollingInterval: RollingInterval.Day,
                    fileSizeLimitBytes: 52_428_800,
                    rollOnFileSizeLimit: true,
                    outputTemplate: outputTemplate
                )
            )
        )

        // File: log còn lại (framework, SignalR, v.v.)
        .WriteTo.Logger(lc => lc
            .Filter.ByIncludingOnly(e => !FromAppSourceContext(e))
            .WriteTo.Async(c => c.File(
                    "logs/framework/framework-.log",
                    rollingInterval: RollingInterval.Day,
                    fileSizeLimitBytes: 52_428_800,
                    rollOnFileSizeLimit: true,
                    outputTemplate: outputTemplate
                )
            )
        );

    // var azureConfig = configurationRoot.GetSection(nameof(AzureConfig)).Get<AzureConfig>()!;
    //
    // if (!string.IsNullOrWhiteSpace(azureConfig.ApplicationInsights.ConnectionString))
    //     loggerConfig.WriteTo.ApplicationInsights(
    //         azureConfig.ApplicationInsights.ConnectionString,
    //         TelemetryConverter.Traces,
    //         LogEventLevel.Information
    //     );

    Log.Logger = loggerConfig.CreateLogger();
}

bool FromAppSourceContext(LogEvent logEvent)
{
    if (!logEvent.Properties.TryGetValue("SourceContext", out var logEventProperty)) return false;

    var sourceContext = logEventProperty.ToString().Trim('"');
    return sourceContext.StartsWith("Application") ||
           sourceContext.StartsWith("Domain") ||
           sourceContext.StartsWith("Infrastructure") ||
           sourceContext.StartsWith("WebApi");
}

void MappingConfigurations(WebApplicationBuilder builder)
{
    builder.Services.Configure<AppConfig>(builder.Configuration.GetSection(nameof(AppConfig)));
    builder.Services.Configure<MailConfig>(builder.Configuration.GetSection(nameof(MailConfig)));
    builder.Services.Configure<JwtBearerConfig>(builder.Configuration.GetSection(nameof(JwtBearerConfig)));
}

/* ==================================================================================================== */
