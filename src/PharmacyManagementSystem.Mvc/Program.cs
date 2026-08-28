using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Mvc.Configuration;
using PharmacyManagementSystem.Mvc.Filters;
using PharmacyManagementSystem.Mvc.Logging;
using PharmacyManagementSystem.Mvc.Middleware;
using PharmacyManagementSystem.Mvc.Services;
using Serilog;

SerilogBootstrap.ConfigureBootstrapLogger();

try
{
    Log.Information("Starting Pharmacy Management System MVC");

    var builder = WebApplication.CreateBuilder(args);

    builder.Configuration.AddJsonFile(
        $"appsettings.{builder.Environment.EnvironmentName}.local.json",
        optional: true,
        reloadOnChange: true);

    SerilogBootstrap.ConfigureHost(builder);

    MvcConfigurationValidator.Validate(builder.Configuration, builder.Environment);

    builder.Services.Configure<ApiSettings>(builder.Configuration.GetSection(ApiSettings.SectionName));
    builder.Services.Configure<ApplicationLoggingSettings>(
        builder.Configuration.GetSection(ApplicationLoggingSettings.SectionName));

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddDistributedMemoryCache();
    builder.Services.AddAntiforgery(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing")
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });
    builder.Services.AddSession(options =>
    {
        options.Cookie.Name = "Pharmacy.Mvc.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing")
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.IdleTimeout = TimeSpan.FromHours(8);
    });

    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.Cookie.Name = "Pharmacy.Mvc.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing")
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.SlidingExpiration = true;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
        });

    builder.Services.AddAuthorization(options =>
    {
        options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

        options.AddPolicy("MasterData", policy =>
            policy.RequireRole(Roles.SuperAdmin, Roles.Admin, Roles.Pharmacist));

        options.AddPolicy("Sales", policy =>
            policy.RequireRole(Roles.SuperAdmin, Roles.Admin, Roles.Pharmacist, Roles.Cashier));

        options.AddPolicy("Administration", policy =>
            policy.RequireRole(Roles.SuperAdmin, Roles.Admin));

        options.AddPolicy("Finance", policy =>
            policy.RequireRole(Roles.SuperAdmin, Roles.Admin, Roles.Pharmacist));
    });

    builder.Services.AddScoped<ITokenStorageService, SessionTokenStorageService>();
    builder.Services.AddScoped<IAuthSessionService, AuthSessionService>();
    builder.Services.AddTransient<JwtAuthorizationHandler>();
    builder.Services.AddTransient<CorrelationIdDelegatingHandler>();

    var apiBaseUrl = builder.Configuration.GetSection(ApiSettings.SectionName).Get<ApiSettings>()?.BaseUrl
        ?? "http://localhost:5272";

    builder.Services.AddHttpClient(PharmacyApiClient.AnonymousClientName, client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(30);
    }).AddHttpMessageHandler<CorrelationIdDelegatingHandler>();

    builder.Services.AddHttpClient(PharmacyApiClient.AuthenticatedClientName, client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(30);
    })
        .AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
        .AddHttpMessageHandler<JwtAuthorizationHandler>();

    builder.Services.AddScoped<IPharmacyApiClient, PharmacyApiClient>();
    builder.Services.AddScoped<PharmacyApiHttpClient>();
    builder.Services.AddScoped<IMedicineApiService, MedicineApiService>();
    builder.Services.AddScoped<ICategoryApiService, CategoryApiService>();
    builder.Services.AddScoped<ICompanyApiService, CompanyApiService>();
    builder.Services.AddScoped<ISupplierApiService, SupplierApiService>();
    builder.Services.AddScoped<ICustomerApiService, CustomerApiService>();
    builder.Services.AddScoped<ISaleApiService, SaleApiService>();
    builder.Services.AddScoped<ISalesReturnApiService, SalesReturnApiService>();
    builder.Services.AddScoped<IPurchaseApiService, PurchaseApiService>();
    builder.Services.AddScoped<IPurchaseReturnApiService, PurchaseReturnApiService>();
    builder.Services.AddScoped<IInventoryApiService, InventoryApiService>();
    builder.Services.AddScoped<IReportApiService, ReportApiService>();
    builder.Services.AddScoped<IReconciliationApiService, ReconciliationApiService>();
    builder.Services.AddScoped<IUserApiService, UserApiService>();
    builder.Services.AddScoped<IAuditLogApiService, AuditLogApiService>();
    builder.Services.AddScoped<ICustomerLedgerApiService, CustomerLedgerApiService>();
    builder.Services.AddScoped<ISupplierLedgerApiService, SupplierLedgerApiService>();
    builder.Services.AddScoped<IDatabaseBackupApiService, DatabaseBackupApiService>();
    builder.Services.AddScoped<ISystemHealthApiService, SystemHealthApiService>();

    builder.Services.AddControllersWithViews(options =>
    {
        options.Filters.Add<ApiExceptionFilter>();
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    });

    var app = builder.Build();

    if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
    {
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        });
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }
    else if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
    }
    else
    {
        app.UseDeveloperExceptionPage();
    }

    var httpsRedirectionEnabled = app.Configuration.GetValue("Https:RedirectionEnabled", true);
    if (httpsRedirectionEnabled)
    {
        app.UseHttpsRedirection();
    }

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<RequestLoggingMiddleware>();
    app.UseStaticFiles();
    app.UseRouting();
    app.UseSession();
    app.UseAuthentication();
    app.UseMiddleware<JwtSessionValidationMiddleware>();
    app.UseAuthorization();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");

    app.Lifetime.ApplicationStarted.Register(() => Log.Information("Pharmacy Management System MVC started"));
    app.Lifetime.ApplicationStopping.Register(() => Log.Information("Pharmacy Management System MVC shutting down"));

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Pharmacy Management System MVC terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
