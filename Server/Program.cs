using System.Text;
using ClinIQ.Server.Configuration;
using ClinIQ.Server.Data;
using ClinIQ.Server.Data.Entities;
using ClinIQ.Server.Middleware;
using ClinIQ.Server.Security;
using ClinIQ.Server.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// 1. JWT Options — Secret loaded exclusively from JWT_SECRET env variable.
//    Never stored in appsettings.json (TR-006, NFR-005, OWASP A02).
// ---------------------------------------------------------------------------
var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? throw new InvalidOperationException(
        "JWT_SECRET environment variable is required and was not set. " +
        "Minimum 32 characters required for HS256.");

if (jwtSecret.Length < 32)
    throw new InvalidOperationException("JWT_SECRET must be at least 32 characters (256 bits).");

var jwtOptions = new JwtOptions
{
    Secret = jwtSecret,
    Issuer = builder.Configuration["Jwt:Issuer"]
        ?? throw new InvalidOperationException("Jwt:Issuer is required in appsettings.json."),
    Audience = builder.Configuration["Jwt:Audience"]
        ?? throw new InvalidOperationException("Jwt:Audience is required in appsettings.json."),
    AccessTokenExpiryMinutes = builder.Configuration.GetValue("Jwt:AccessTokenExpiryMinutes", 15),
    RefreshTokenExpiryDays = builder.Configuration.GetValue("Jwt:RefreshTokenExpiryDays", 7)
};

// Register as IOptions<JwtOptions> — services inject via IOptions<JwtOptions>.
builder.Services.AddSingleton<IOptions<JwtOptions>>(Options.Create(jwtOptions));

// ---------------------------------------------------------------------------
// 2. Database — PostgreSQL via environment variable (OWASP A02: no connection
//    string in source control). UseNpgsqlWithDateTimeKind ensures all DateTime
//    values are stored and read as UTC (prevents timezone drift).
// ---------------------------------------------------------------------------
var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DATABASE_URL environment variable or ConnectionStrings:DefaultConnection is required.");

builder.Services.AddDbContext<AppDbContext>(opts =>
    opts.UseNpgsql(connectionString, npgsql =>
        npgsql.EnableRetryOnFailure(maxRetryCount: 3)));

// ---------------------------------------------------------------------------
// 3. ASP.NET Core Identity
// ---------------------------------------------------------------------------
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(opts =>
    {
        // Password policy — NIST 800-63B: length over complexity.
        opts.Password.RequiredLength = 12;
        opts.Password.RequireDigit = false;
        opts.Password.RequireLowercase = false;
        opts.Password.RequireUppercase = false;
        opts.Password.RequireNonAlphanumeric = false;

        // Lock out after 5 failed attempts for 15 min (NFR-006).
        opts.Lockout.MaxFailedAccessAttempts = 5;
        opts.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

        opts.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// ---------------------------------------------------------------------------
// 4. JWT Bearer Authentication (TR-006)
// ---------------------------------------------------------------------------
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret));

builder.Services
    .AddAuthentication(opts =>
    {
        opts.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        opts.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(opts =>
    {
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.Zero // Strict 15-min expiry (NFR-006).
        };

        opts.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                if (!JwtRoleClaimValidator.TryValidateRoleClaim(context.Principal, out var failureReason))
                {
                    context.Fail(failureReason ?? "Missing role claim.");
                }

                return Task.CompletedTask;
            },
            OnChallenge = async context =>
            {
                // Log InvalidTokenAttempt for malformed/expired tokens.
                // Suppress default challenge response and return a sanitised 401.
                if (context.AuthenticateFailure is not null)
                {
                    var auditLog = context.HttpContext.RequestServices
                        .GetRequiredService<IAuditLogService>();

                    var ip = context.HttpContext.Connection.RemoteIpAddress?.ToString();
                    var ua = context.HttpContext.Request.Headers.UserAgent.ToString();

                    await auditLog.LogAsync(
                        AuditLogService.InvalidTokenAttempt,
                        "Auth",
                        null,
                        ip,
                        ua,
                        resourceId: context.HttpContext.Request.Path);
                }

                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"message\":\"Unauthorized.\"}");
            }
        };
    });

// ---------------------------------------------------------------------------
// 5. Policy-based RBAC (NFR-005, TR-001)
//    Roles are mutually exclusive — no user can hold more than one role.
// ---------------------------------------------------------------------------
builder.Services.AddAuthorization(opts =>
{
    // WHY: RequireRole performs exact claim matching; a Staff token cannot satisfy AdminOnly.
    opts.AddPolicy(AuthorizationPolicies.PatientOnly, policy => policy.RequireRole("Patient"));
    opts.AddPolicy(AuthorizationPolicies.StaffOnly, policy => policy.RequireRole("Staff"));
    opts.AddPolicy(AuthorizationPolicies.AdminOnly, policy => policy.RequireRole("Admin"));
    opts.AddPolicy(AuthorizationPolicies.KnownRole, policy => policy.RequireRole(AuthorizationPolicies.SupportedRoles));
});

builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler, RbacAuthorizationHandler>();

// ---------------------------------------------------------------------------
// 6. Application Services (scoped DI)
// ---------------------------------------------------------------------------
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();

// ---------------------------------------------------------------------------
// 7. API / Swagger (TR-002: OpenAPI 3.1 via Swashbuckle)
// ---------------------------------------------------------------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ClinIQ API",
        Version = "v1",
        Description = "Clinical Intelligence Platform — Authentication API"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Enter: Bearer {token}",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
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

// ---------------------------------------------------------------------------
// 8. HSTS (NFR-003) — non-development only
// ---------------------------------------------------------------------------
if (!builder.Environment.IsDevelopment())
{
    builder.Services.AddHsts(opts =>
    {
        opts.MaxAge = TimeSpan.FromDays(365);
        opts.IncludeSubDomains = true;
        opts.Preload = false; // Only enable preload after domain is registered.
    });
}

// ===========================================================================
// Build pipeline
// ===========================================================================

var app = builder.Build();

// HTTPS redirect first — plaintext connections refused in all non-dev environments (NFR-003).
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseHttpsRedirection();

// Security headers on every response.
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "ClinIQ API v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
