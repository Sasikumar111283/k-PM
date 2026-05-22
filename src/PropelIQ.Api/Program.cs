using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Infrastructure.Cache;
using PropelIQ.Api.Infrastructure.Jobs;
using PropelIQ.Api.Infrastructure.Logging;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Infrastructure.Networking;
using PropelIQ.Api.Middleware;
using PropelIQ.Api.Modules.Audit.Services;
using PropelIQ.Api.Modules.Notifications;
using PropelIQ.Api.Modules.CalendarSync;
using PropelIQ.Api.Modules.ClinicalIntelligence;
using PropelIQ.Api.Modules.Insurance.Services;
using PropelIQ.Api.Modules.Risk;
using PropelIQ.Api.Modules.Documents;
using PropelIQ.Api.Modules.Risk.Configuration;
using PropelIQ.Api.Modules.Scheduling;
using PropelIQ.Api.Modules.Swap;
using PropelIQ.Api.Modules.UserManagement.Middleware;
using PropelIQ.Api.Modules.UserManagement.Extensions;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.UserManagement.Services;
using PropelIQ.Api.Modules.Intake;
using PropelIQ.Api.Modules.Waitlist;
using PropelIQ.Api.Modules.Waitlist.Jobs;
using PropelIQ.Api.Modules.AiResilience;
using PropelIQ.Api.Modules.AiGovernance;
using PropelIQ.Api.Modules.Queue;
using PropelIQ.Api.Modules.WalkIn;
using PropelIQ.Api.Health;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Caching.Distributed;
using System.Security.Authentication;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Hangfire;
using Hangfire.PostgreSql;
using Npgsql;
using Pgvector.EntityFrameworkCore;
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
    var tlsPolicySection = builder.Configuration.GetSection(TlsPolicyOptions.SectionName);
    var tlsPolicy = tlsPolicySection.Get<TlsPolicyOptions>() ?? new TlsPolicyOptions();
    var tlsPolicyValidation = new TlsPolicyValidator().Validate(name: null, tlsPolicy);
    if (tlsPolicyValidation.Failed)
    {
        throw new InvalidOperationException(
            $"Configuration section '{TlsPolicyOptions.SectionName}' is invalid: {string.Join("; ", tlsPolicyValidation.Failures)}");
    }

    builder.WebHost.ConfigureKestrel(serverOptions =>
    {
        serverOptions.ConfigureHttpsDefaults(httpsOptions =>
        {
            httpsOptions.SslProtocols = tlsPolicy.GetEnabledProtocols();
            httpsOptions.HandshakeTimeout = TimeSpan.FromSeconds(10);
        });
    });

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

    builder.Services.AddSingleton<IValidateOptions<TlsPolicyOptions>, TlsPolicyValidator>();
    builder.Services.AddOptions<TlsPolicyOptions>()
        .Bind(tlsPolicySection)
        .ValidateOnStart();

    builder.Services.AddHttpsRedirection(options =>
    {
        options.RedirectStatusCode = StatusCodes.Status308PermanentRedirect;
        if (tlsPolicy.HttpsPort is > 0)
        {
            options.HttpsPort = tlsPolicy.HttpsPort.Value;
        }
    });

    builder.Services.AddHsts(options =>
    {
        options.MaxAge = TimeSpan.FromDays(tlsPolicy.HstsMaxAgeDays);
        options.IncludeSubDomains = false;
        options.Preload = false;
    });

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = tlsPolicy.ForwardLimit;

        foreach (var proxyAddress in tlsPolicy.ParseKnownProxyAddresses())
        {
            options.KnownProxies.Add(proxyAddress);
        }

        foreach (var proxyNetwork in tlsPolicy.ParseKnownProxyNetworks())
        {
            options.KnownNetworks.Add(proxyNetwork);
        }
    });

    // Add services
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo 
        { 
            Title = "PropelIQ API", 
            Version = "v1",
            Description = "Backend API for PropelIQ platform"
        });

        c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description = "Enter your JWT access token (without the 'Bearer' prefix).",
        });
        c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id = "Bearer",
                    },
                },
                Array.Empty<string>()
            }
        });
    });

    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            // Explicitly encode all unicode ranges to avoid unsafe relaxed encoder usage.
            options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
        });
    builder.Services.Configure<SecurityHeadersOptions>(
        builder.Configuration.GetSection(SecurityHeadersOptions.SectionName));
    builder.Services.Configure<AntiforgeryPolicyOptions>(
        builder.Configuration.GetSection(AntiforgeryPolicyOptions.SectionName));
    builder.Services.AddAntiforgery(options =>
    {
        options.HeaderName = "X-CSRF-TOKEN";
        options.Cookie.Name = builder.Environment.IsDevelopment()
            ? "propeliq-csrf"
            : "__Host-propeliq-csrf";
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.HttpOnly = false;
    });
    builder.Services.AddSchedulingModule();
    builder.Services.AddIntakeModule(builder.Configuration);
    builder.Services.AddRiskModule();
    builder.Services.AddSwapModule();
    builder.Services.AddCalendarSyncModule();
    builder.Services.AddWaitlistModule();
    builder.Services.AddQueueModule();
    builder.Services.AddClinicalIntelligenceModule(builder.Configuration);
    builder.Services.AddDocumentsModule(builder.Configuration);
    builder.Services.AddAiResilienceModule(builder.Configuration);
    builder.Services.AddAiGovernanceModule(builder.Configuration);
    builder.Services.AddWalkInModule();
    builder.Services.Configure<InsurancePreCheckOptions>(builder.Configuration.GetSection("InsurancePreCheck"));
    builder.Services.Configure<NoShowRiskRuleConfig>(builder.Configuration.GetSection("NoShowRisk"));
    builder.Services.Configure<PropelIQ.Api.Modules.CalendarSync.Models.CalendarSyncOptions>(
        builder.Configuration.GetSection("CalendarSync"));
    builder.Services.PostConfigure<InsurancePreCheckOptions>(options =>
    {
        options.LookupTimeoutSeconds = Math.Clamp(options.LookupTimeoutSeconds, 1, 10);
    });
    builder.Services.PostConfigure<NoShowRiskRuleConfig>(options =>
    {
        options.DefaultLowRiskScore = Math.Clamp(options.DefaultLowRiskScore, 0.0m, 1.0m);
        options.NewPatientDefaultScore = Math.Clamp(options.NewPatientDefaultScore, 0.0m, 1.0m);
    });

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll", policy =>
        {
            policy.AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();
        });
    });

    builder.Services.AddEncryptionService(builder.Configuration);

    // Register KeyRing health check and validation
    builder.Services.AddSingleton<IValidateOptions<DataProtectionOptions>, KeyRingConfigurationValidator>();
    builder.Services.AddSingleton<KeyRingHealthCheck>();
    builder.Services.AddScoped<IPhiCiphertextAuditService, PhiCiphertextAuditService>();

    // Register EF Core DbContext with PostgreSQL + pgvector support
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

    // NpgsqlDataSourceBuilder.UseVector() registers pgvector type mapping (Npgsql 8.0.x API)
    var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
    dataSourceBuilder.UseVector(); // enables vector(768) columns for Clinical BERT embeddings
    var dataSource = dataSourceBuilder.Build();

    builder.Services.AddScoped<IntakeCompletionRiskRescoreInterceptor>();

    builder.Services.AddDbContext<PropelIQDbContext>((serviceProvider, options) =>
        options
            .UseNpgsql(dataSource, npgsqlOptions => npgsqlOptions.UseVector())
            .AddInterceptors(serviceProvider.GetRequiredService<IntakeCompletionRiskRescoreInterceptor>()));

    builder.Services.AddDbContextFactory<PropelIQDbContext>((serviceProvider, options) =>
        options
            .UseNpgsql(dataSource, npgsqlOptions => npgsqlOptions.UseVector())
            .AddInterceptors(serviceProvider.GetRequiredService<IntakeCompletionRiskRescoreInterceptor>()),
        ServiceLifetime.Scoped);

    builder.Services.AddAuditService();

    // Register ForwardedHeaderResolver for trusted X-Forwarded-For extraction
    builder.Services.AddSingleton<IForwardedHeaderResolver, ForwardedHeaderResolver>();

    Log.Information("PostgreSQL DbContext configured for PropelIQ API.");

    // Register Upstash Redis distributed cache (IDistributedCache) + typed cache service
    // Uses the REST API over HTTPS (port 443) when configured; falls back to binary protocol.
    var upstashRestUrl = builder.Configuration["UpstashRedis:RestUrl"];
    var upstashRestToken = builder.Configuration["UpstashRedis:RestToken"];

    if (!string.IsNullOrWhiteSpace(upstashRestUrl) && !string.IsNullOrWhiteSpace(upstashRestToken))
    {
        var restHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        builder.Services.AddSingleton<IDistributedCache>(_ =>
            new UpstashRestDistributedCache(restHttp, upstashRestUrl, upstashRestToken, prefix: "PropelIQ:"));
    }
    else
    {
        var redisConnectionString = builder.Configuration.GetConnectionString("RedisConnection")
            ?? throw new InvalidOperationException("Connection string 'RedisConnection' not found.");
        builder.Services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
            options.InstanceName = "PropelIQ:";
        });
    }

    builder.Services.AddSingleton<ISlotCacheService, RedisSlotCacheService>();

    Log.Information("Upstash Redis cache configured for PropelIQ API.");

    // Register ASP.NET Core Identity backed by PostgreSQL
    builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<PropelIQDbContext>()
    .AddDefaultTokenProviders();

    // Reuse registration-configured verification window for Identity email tokens.
    builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
    {
        var expiryHours = builder.Configuration.GetValue<int>("Registration:VerificationTokenExpiryHours", 24);
        options.TokenLifespan = TimeSpan.FromHours(expiryHours);
    });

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

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var jti = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                var userId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                    ?? context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var stamp = context.Principal?.FindFirst(JwtService.SecurityStampClaimType)?.Value;
                if (string.IsNullOrWhiteSpace(jti))
                {
                    context.Fail("TOKEN_MISSING_JTI");
                    return;
                }

                if (string.IsNullOrWhiteSpace(userId))
                {
                    context.Fail("TOKEN_MISSING_SUB");
                    return;
                }

                try
                {
                    var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
                    var tokenRevocationService = context.HttpContext.RequestServices.GetRequiredService<ITokenRevocationService>();

                    var user = await userManager.FindByIdAsync(userId);
                    if (user is null || !user.IsActive)
                    {
                        context.HttpContext.Items["AuthTokenRevoked"] = true;
                        context.Fail("ACCOUNT_INACTIVE");
                        return;
                    }

                    if (!string.Equals(user.SecurityStamp, stamp, StringComparison.Ordinal))
                    {
                        context.HttpContext.Items["AuthTokenRevoked"] = true;
                        context.Fail("SESSION_STAMP_CHANGED");
                        return;
                    }

                    var isRevoked = await tokenRevocationService.IsTokenRevokedAsync(jti, context.HttpContext.RequestAborted);
                    if (isRevoked)
                    {
                        context.HttpContext.Items["AuthTokenExpired"] = true;
                        context.HttpContext.Items["AuthTokenRevoked"] = true;
                        context.Fail("TOKEN_REVOKED");
                    }
                }
                catch (Exception ex)
                {
                    var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("JwtBearer");
                    logger.LogError(ex, "Session validation failed while checking token revocation.");
                    context.Fail("SESSION_VALIDATION_FAILED");
                }
            },
            OnAuthenticationFailed = context =>
            {
                if (context.Exception is SecurityTokenExpiredException)
                {
                    context.HttpContext.Items["AuthTokenExpired"] = true;
                }

                return Task.CompletedTask;
            },
        };
    });

    builder.Services.AddPropelIQAuthorization(builder.Configuration, builder.Environment);
    builder.Services.AddScoped<JwtService>();
    builder.Services.AddScoped<LoginSessionService>();
    builder.Services.AddScoped<ITokenRevocationService, TokenRevocationService>();
    builder.Services.AddScoped<PasswordPolicyValidator>();
    builder.Services.AddScoped<IPatientRegistrationService, PatientRegistrationService>();
    builder.Services.AddScoped<IEmailVerificationService, EmailVerificationService>();
    builder.Services.AddScoped<IProfileService, ProfileService>();
    builder.Services.AddScoped<IAdminUserLifecycleService, AdminUserLifecycleService>();
    builder.Services.AddScoped<ICompositeHealthCheckService, CompositeHealthCheckService>();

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

    // Ensure schema is current before startup seed queries that touch AspNetUsers.
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<PropelIQDbContext>();
        var startupLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        await dbContext.Database.MigrateAsync();
        startupLogger.LogInformation("Startup migration gate completed before seed operations.");
    }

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

    // Development admin seed — idempotent dev-only bootstrap user
    if (app.Environment.IsDevelopment())
    {
        using var devScope = app.Services.CreateScope();
        var userManager = devScope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var devLogger = devScope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        const string devAdminEmail = "admin@propeliq.dev";
        var existing = await userManager.FindByEmailAsync(devAdminEmail);
        if (existing is null)
        {
            var devAdmin = new AppUser
            {
                UserName = devAdminEmail,
                Email = devAdminEmail,
                NormalizedEmail = devAdminEmail.ToUpperInvariant(),
                NormalizedUserName = devAdminEmail.ToUpperInvariant(),
                EmailConfirmed = true,
                IsActive = true,
                FirstName = "Dev",
                LastName = "Admin",
                Role = UserRole.Admin,
            };
            var createResult = await userManager.CreateAsync(devAdmin, "Admin@12345!");
            if (createResult.Succeeded)
            {
                await userManager.AddToRoleAsync(devAdmin, "Admin");
                devLogger.LogInformation("Dev admin user seeded: {Email}", devAdminEmail);
            }
            else
            {
                devLogger.LogWarning("Dev admin seed failed: {Errors}", string.Join(", ", createResult.Errors.Select(e => e.Description)));
            }
        }
        else
        {
            devLogger.LogInformation("Dev admin user already exists: {Email}", devAdminEmail);
        }

        const string devPatientEmail = "patient@propeliq.dev";
        var existingPatient = await userManager.FindByEmailAsync(devPatientEmail);
        if (existingPatient is null)
        {
            var devPatient = new AppUser
            {
                UserName = devPatientEmail,
                Email = devPatientEmail,
                NormalizedEmail = devPatientEmail.ToUpperInvariant(),
                NormalizedUserName = devPatientEmail.ToUpperInvariant(),
                EmailConfirmed = true,
                IsActive = true,
                FirstName = "Dev",
                LastName = "Patient",
                Role = UserRole.Patient,
            };

            var createPatientResult = await userManager.CreateAsync(devPatient, "Patient@12345!");
            if (createPatientResult.Succeeded)
            {
                await userManager.AddToRoleAsync(devPatient, "Patient");
                devLogger.LogInformation("Dev patient user seeded: {Email}", devPatientEmail);
            }
            else
            {
                devLogger.LogWarning("Dev patient seed failed: {Errors}", string.Join(", ", createPatientResult.Errors.Select(e => e.Description)));
            }
        }
        else
        {
            devLogger.LogInformation("Dev patient user already exists: {Email}", devPatientEmail);
        }

        const string devStaffEmail = "staff@propeliq.dev";
        var existingStaff = await userManager.FindByEmailAsync(devStaffEmail);
        if (existingStaff is null)
        {
            var devStaff = new AppUser
            {
                UserName = devStaffEmail,
                Email = devStaffEmail,
                NormalizedEmail = devStaffEmail.ToUpperInvariant(),
                NormalizedUserName = devStaffEmail.ToUpperInvariant(),
                EmailConfirmed = true,
                IsActive = true,
                FirstName = "Dev",
                LastName = "Staff",
                Role = UserRole.Staff,
            };

            var createStaffResult = await userManager.CreateAsync(devStaff, "Staff@12345!");
            if (createStaffResult.Succeeded)
            {
                await userManager.AddToRoleAsync(devStaff, "Staff");
                devLogger.LogInformation("Dev staff user seeded: {Email}", devStaffEmail);
            }
            else
            {
                devLogger.LogWarning("Dev staff seed failed: {Errors}", string.Join(", ", createStaffResult.Errors.Select(e => e.Description)));
            }
        }
        else
        {
            devLogger.LogInformation("Dev staff user already exists: {Email}", devStaffEmail);
        }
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

    RecurringJob.AddOrUpdate<IWaitlistAvailabilityJob>(
        "waitlist-availability-scan",
        job => job.ExecuteAsync(CancellationToken.None),
        Cron.Minutely);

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

    app.UseForwardedHeaders();
    app.UseSecurityHeaders();

    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }

    // Serilog HTTP request logging — replaces default ASP.NET Core request log with structured JSON event (AC-3)
    app.UseSerilogRequestLogging(options =>
    {
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
            diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
            var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userId))
                diagnosticContext.Set("UserId", userId);
        };
    });

    app.UseCors("AllowAll");

    // Swagger must be before auth middleware so FallbackPolicy doesn't block it in Development
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "PropelIQ API v1");
            options.RoutePrefix = "swagger";
        });
    }

    app.UseMiddleware<AuthenticationExceptionMiddleware>();

    app.UseAuthentication();
    app.UseAntiforgeryPolicy();
    app.UseAuthorization();

    // Push authenticated UserId into Serilog LogContext for all log events within the request scope (AC-3)
    app.UseMiddleware<UserIdEnricherMiddleware>();

    // Fail-closed audit logging for PHI access (FR-005, FR-043, FR-044)
    app.UseAuditLoggingMiddleware();

    // (Swagger already registered above, before auth middleware)

    if (tlsPolicy.RejectInsecureHttpRequests)
    {
        app.Use(async (context, next) =>
        {
            if (!context.Request.IsHttps)
            {
                app.Logger.LogWarning(
                    "Rejected insecure HTTP request for {RequestPath} from {RemoteIpAddress}.",
                    context.Request.Path,
                    context.Connection.RemoteIpAddress);
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            await next();
        });
    }
    else if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }

    app.Logger.LogInformation(
        "Transport security policy enabled with minimum TLS version {MinimumTlsVersion}, TLS 1.3 allowed: {AllowTls13}, reject HTTP: {RejectInsecureHttpRequests}.",
        tlsPolicy.MinimumTlsVersion,
        tlsPolicy.AllowTls13,
        tlsPolicy.RejectInsecureHttpRequests);

    // Map composite health endpoint with core-failure semantics.
    app.MapGet("/api/v1/health", async (
        ICompositeHealthCheckService healthCheckService,
        CancellationToken cancellationToken) =>
    {
        var snapshot = await healthCheckService.GetHealthAsync(cancellationToken);
        return snapshot.Status == "unhealthy"
            ? Results.Json(snapshot, statusCode: StatusCodes.Status503ServiceUnavailable)
            : Results.Ok(snapshot);
    })
    .WithName("GetHealth")
    .Produces(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status503ServiceUnavailable)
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
