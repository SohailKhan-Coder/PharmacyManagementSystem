using System.Threading.RateLimiting;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi;
using PharmacyManagementSystem.Api.HealthChecks;
using PharmacyManagementSystem.Api.Logging;
using PharmacyManagementSystem.Api.Middleware;
using PharmacyManagementSystem.Application;
using PharmacyManagementSystem.Infrastructure;
using PharmacyManagementSystem.Infrastructure.Configuration;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.Infrastructure.Identity;
using Serilog;

SerilogBootstrap.ConfigureBootstrapLogger();

try
{
    Log.Information("Starting Pharmacy Management System API");

    var builder = WebApplication.CreateBuilder(args);

    builder.Configuration.AddJsonFile(
        $"appsettings.{builder.Environment.EnvironmentName}.local.json",
        optional: true,
        reloadOnChange: true);

    SerilogBootstrap.ConfigureHost(builder);

    DeployedEnvironmentConfigurationValidator.ValidateApi(builder.Configuration, builder.Environment);

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    var corsSettings = builder.Configuration.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DefaultCors", policy =>
        {
            if (corsSettings.AllowedOrigins.Length > 0)
            {
                policy.WithOrigins(corsSettings.AllowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            }
        });
    });

    var rateLimitSettings = builder.Configuration.GetSection(RateLimitingSettings.SectionName).Get<RateLimitingSettings>()
        ?? new RateLimitingSettings();

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddFixedWindowLimiter("global", limiterOptions =>
        {
            limiterOptions.PermitLimit = rateLimitSettings.PermitLimit;
            limiterOptions.Window = TimeSpan.FromSeconds(rateLimitSettings.WindowSeconds);
            limiterOptions.QueueLimit = 0;
        });
        options.AddFixedWindowLimiter("login", limiterOptions =>
        {
            limiterOptions.PermitLimit = rateLimitSettings.LoginPermitLimit;
            limiterOptions.Window = TimeSpan.FromSeconds(rateLimitSettings.WindowSeconds);
            limiterOptions.QueueLimit = 0;
        });
    });

    builder.Services.AddControllers();
    builder.Services.AddFluentValidationAutoValidation();
    builder.Services.AddEndpointsApiExplorer();

    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Pharmacy Management System API",
                Version = "v1",
                Description = "Development-only OpenAPI documentation for the Pharmacy Management System Web API."
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });
    }

    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    var app = builder.Build();

    if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
    {
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        });
        app.UseHsts();
    }

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Pharmacy Management System API v1");
            options.RoutePrefix = string.Empty;
        });
    }

    app.UseExceptionHandler();
    app.UseMiddleware<SecurityHeadersMiddleware>();
    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseRequestLogging();

    var httpsSettings = app.Configuration.GetSection(HttpsSettings.SectionName).Get<HttpsSettings>() ?? new HttpsSettings();
    if (httpsSettings.RedirectionEnabled)
    {
        app.UseHttpsRedirection();
    }

    app.UseCors("DefaultCors");
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers().RequireRateLimiting("global");

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = HealthCheckResponseWriter.WritePublicResponse
    });

    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = _ => false,
        ResponseWriter = HealthCheckResponseWriter.WritePublicResponse
    });

    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready"),
        ResponseWriter = HealthCheckResponseWriter.WritePublicResponse
    });

    if (!app.Environment.IsEnvironment("Testing"))
    {
        await app.Services.ApplyPendingMigrationsIfEnabledAsync(
            app.Configuration,
            app.Environment);

        await IdentitySeedData.SeedAsync(app.Services, app.Configuration, app.Environment);
    }

    app.Lifetime.ApplicationStarted.Register(() => Log.Information("Pharmacy Management System API started"));
    app.Lifetime.ApplicationStopping.Register(() => Log.Information("Pharmacy Management System API shutting down"));

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Pharmacy Management System API terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
