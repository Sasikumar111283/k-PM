using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Infrastructure.Cache;
using PropelIQ.Api.Infrastructure.Jobs;
using PropelIQ.Api.Infrastructure.Logging;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.Notifications;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Services;
using Microsoft.EntityFrameworkCore;
using Hangfire;
using Hangfire.PostgreSql;
using Npgsql;
using Pgvector.Npgsql;

// Stage 1: Bootstrap logger captures startup errors (CompactJsonFormatter for consistent JSON from first line)
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(new CompactJsonFormatter())
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Stage 2: Full Serilog from appsettings — CompactJsonFormatter stdout + rolling file; enrichers
    builder.Host.UseSerilog((ctx, services, lc) => lc
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithThreadId()
        .Enrich.WithEnvironmentName()
        .WriteTo.Console(new CompactJsonFormatter())
        .WriteTo.File(
            new CompactJsonFormatter(),
            path: "logs/propeliq-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 7));

    // Windows Service support
    builder.Host.UseWindowsService(options =>
        options.ServiceName = "PropelIQ API");

    // Add services
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo 
        { 
            Title = "PropelIQ API", 
            Version = "v1",
            Description = "Backend API for PropelIQ platform"
        });
    });

    builder.Services.AddControllers();

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll", policy =>
        {
            policy.AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();
        });
    });

    // Register EF Core DbContext with PostgreSQL + pgvector support
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

    // NpgsqlDataSourceBuilder.UseVector() registers pgvector type mapping (Npgsql 8.0.x API)
    var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
    dataSourceBuilder.UseVector(); // enables vector(768) columns for Clinical BERT embeddings
    var dataSource = dataSourceBuilder.Build();

    builder.Services.AddDbContext<PropelIQDbContext>(options =>
        options.UseNpgsql(dataSource));

    Log.Information("PostgreSQL DbContext configured for PropelIQ API.");

    // Register Upstash Redis distributed cache (IDistributedCache) + typed cache service
    var redisConnectionString = builder.Configuration.GetConnectionString("RedisConnection")
        ?? throw new InvalidOperationException("Connection string 'RedisConnection' not found.");

    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnectionString;
        options.InstanceName = "PropelIQ:"; // namespace prefix for all Redis keys
    });

    builder.Services.AddSingleton<ISlotCacheService, RedisSlotCacheService>();

    Log.Information("Upstash Redis cache configured for PropelIQ API.");

    // Register ASP.NET Core Identity backed by PostgreSQL
    builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<PropelIQDbContext>()
    .AddDefaultTokenProviders();

    // Register JWT Bearer authentication (NFR-008: HS256, 15-min expiry, ClockSkew=Zero)
    var jwtSecret = builder.Configuration["Jwt:SecretKey"]
        ?? throw new InvalidOperationException("Jwt:SecretKey must be configured.");

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero  // Strict 15-min; no drift tolerance (NFR-008)
        };
    });

    builder.Services.AddAuthorization();
    builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, LockoutResponseHandler>();
    builder.Services.AddScoped<JwtService>();

    // Register Hangfire with PostgreSQL durable storage (TR-010)
    var hangfireConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

    builder.Services.AddHangfire(config => config
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UsePostgreSqlStorage(options =>
            options.UseNpgsqlConnection(hangfireConnectionString)));

    builder.Services.AddHangfireServer(options =>
        options.WorkerCount = builder.Configuration.GetValue<int>("Hangfire:WorkerCount", defaultValue: 5));

    Log.Information("Hangfire background job processor registered with PostgreSQL storage.");

    // Apply pending EF Core migrations at startup before HTTP traffic is served (AC-1, TR-014)
    builder.Services.AddHostedService<MigrationService>();

    // Register notification adapters — email (MailKit) + SMS (TextBelt/Twilio via config) (TR-011)
    builder.Services.AddNotificationAdapters(builder.Configuration);

    // Build the application
    var app = builder.Build();

    // Exception handling middleware
    // Startup Redis connectivity probe — validates SET/GET round-trip; non-fatal on failure (AC-3)
    using (var scope = app.Services.CreateScope())
    {
        var cache = scope.ServiceProvider.GetRequiredService<ISlotCacheService>();
        var startupLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        const string probeKey = "startup:redis:probe";
        await cache.SetAsync(probeKey, "ok", TimeSpan.FromSeconds(10));
        var probeResult = await cache.GetAsync(probeKey);
        if (probeResult == "ok")
            startupLogger.LogInformation("Redis connectivity probe: SUCCESS. Cache is operational.");
        else
            startupLogger.LogError("Redis connectivity probe: FAILED. Cache returned null. Check RedisConnection string.");
    }

    // Startup role seeding — idempotent; Patient, Staff, Admin (NFR-007)
    using (var scope = app.Services.CreateScope())
    {
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var seederLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        await RoleSeeder.SeedAsync(roleManager, seederLogger);
    }

    // Hangfire dashboard — Admin-role only (OWASP A01)
    var dashboardOptions = new DashboardOptions
    {
        DashboardTitle = builder.Configuration["Hangfire:DashboardTitle"] ?? "PropelIQ Jobs",
        Authorization = [new HangfireAdminAuthorizationFilter()]
    };
    app.UseHangfireDashboard("/hangfire", dashboardOptions);

    // Startup ping job — validates queue connectivity; expects execution within 30 seconds (AC-2)
    using (var scope = app.Services.CreateScope())
    {
        var backgroundJobClient = scope.ServiceProvider.GetRequiredService<IBackgroundJobClient>();
        var pingLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        backgroundJobClient.Enqueue<PingJob>(job => job.Execute());
        pingLogger.LogInformation("Hangfire startup ping job enqueued. Expect execution within 30 seconds.");
    }

    app.UseExceptionHandler(exceptionHandlerApp =>
    {
        exceptionHandlerApp.Run(async context =>
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            var exceptionHandlerFeature = context.Features.Get<IExceptionHandlerFeature>();
            if (exceptionHandlerFeature != null)
            {
                Log.Error(exceptionHandlerFeature.Error, "Unhandled exception in request pipeline");
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "An unexpected error occurred",
                    traceId = context.TraceIdentifier
                });
            }
        });
    });

    // Serilog HTTP request logging — replaces default ASP.NET Core request log with structured JSON event (AC-3)
    app.UseSerilogRequestLogging(options =>
    {
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
            var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userId))
                diagnosticContext.Set("UserId", userId);
        };
    });

    app.UseCors("AllowAll");

    app.UseAuthentication();
    app.UseAuthorization();

    // Push authenticated UserId into Serilog LogContext for all log events within the request scope (AC-3)
    app.UseMiddleware<UserIdEnricherMiddleware>();

    // Configure the HTTP request pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "PropelIQ API v1");
            options.RoutePrefix = "swagger";
        });
    }

    app.UseHttpsRedirection();

    // Map health endpoint
    app.MapGet("/api/v1/health", () => Results.Ok(new
    {
        status = "healthy",
        timestamp = DateTimeOffset.UtcNow,
        version = typeof(Program).Assembly.GetName().Version?.ToString()
    }))
    .WithName("GetHealth")
    .Produces(StatusCodes.Status200OK)
    .WithOpenApi();

    app.MapControllers();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application startup failed");
}
finally
{
    Log.CloseAndFlush();
}
