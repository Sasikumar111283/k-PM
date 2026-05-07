using Serilog;
using Microsoft.AspNetCore.Diagnostics;
using PropelIQ.Api.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

// Stage 1: Bootstrap logger captures startup errors
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Stage 2: Full Serilog from appsettings
    builder.Host.UseSerilog((ctx, lc) => lc
        .ReadFrom.Configuration(ctx.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File("logs/propeliq-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30));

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

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll", policy =>
        {
            policy.AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();
        });
    });

    // Register EF Core DbContext with PostgreSQL support
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

    builder.Services.AddDbContext<PropelIQDbContext>(options =>
        options.UseNpgsql(connectionString));

    Log.Information("PostgreSQL DbContext configured for PropelIQ API.");

    // Build the application
    var app = builder.Build();

    // Exception handling middleware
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

    app.UseCors("AllowAll");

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

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application startup failed");
    Environment.Exit(1);
}
finally
{
    Log.CloseAndFlush();
}
