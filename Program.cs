using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Data;
using RekhtaBalochi.Extensions;
using RekhtaBalochi.Middleware;
using Serilog;

// ── Bootstrap Serilog early so startup errors are captured ───────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ── Serilog ───────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((ctx, services, cfg) =>
        cfg.ReadFrom.Configuration(ctx.Configuration)
           .ReadFrom.Services(services)
           .Enrich.FromLogContext()
           .Enrich.WithMachineName()
           .WriteTo.Console()
           .WriteTo.File(
               path: "Logs/rekhta-balochi-.log",
               rollingInterval: RollingInterval.Day,
               retainedFileCountLimit: 30,
               outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}"));

    // ── Service Registration ──────────────────────────────────────────────────
    builder.Services.AddDatabase(builder.Configuration);
    builder.Services.AddIdentityConfig();
    builder.Services.AddJwtAuthentication(builder.Configuration);
    builder.Services.AddApplicationServices();
    builder.Services.AddCorsPolicy(builder.Configuration);
    builder.Services.AddRateLimitingPolicy();
    builder.Services.AddSwagger();

    // Size limit covers the largest expected upload: 50 MB PDF books
    builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
    {
        o.MultipartBodyLengthLimit = 104_857_600; // 100 MB (large Balochi poetry PDFs)
    });
    builder.WebHost.ConfigureKestrel(k =>
    {
        k.Limits.MaxRequestBodySize    = 104_857_600; // 100 MB
        k.Limits.KeepAliveTimeout      = TimeSpan.FromMinutes(10);
        k.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(5);
    });

    builder.Services.AddControllers()
        .AddJsonOptions(opts =>
        {
            opts.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
            opts.JsonSerializerOptions.DefaultIgnoreCondition =
                System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
            opts.JsonSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter());
        });

    builder.Services.AddEndpointsApiExplorer();

    // Response caching
    builder.Services.AddResponseCaching();

    // Memory cache for frequently read data
    builder.Services.AddMemoryCache();

    // HTTP context accessor (useful in services)
    builder.Services.AddHttpContextAccessor();

    // Named HTTP client for dictionary proxy
    builder.Services.AddHttpClient("DictionaryClient", client =>
    {
        client.BaseAddress = new Uri("https://thebalochi.com");
        client.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (compatible; RekhtaBalochi/1.0)");
        client.Timeout = TimeSpan.FromSeconds(10);
    });

    // Named HTTP client for Balochi AI proxy
    // Use www subdomain directly to avoid the redirect that strips the Authorization header.
    builder.Services.AddHttpClient("BalochiAI", client =>
    {
        client.BaseAddress = new Uri("https://www.balochiai.com");
        client.DefaultRequestHeaders.Add("User-Agent", "RekhtaBalochi/1.0");
        client.Timeout = TimeSpan.FromSeconds(60); // AI responses can take longer
    });

    // ── Build app ─────────────────────────────────────────────────────────────
    var app = builder.Build();

    // ── Auto-migrate and seed on startup ─────────────────────────────────────
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        try
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            await context.Database.MigrateAsync();
            await DbSeeder.SeedAsync(services);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "An error occurred during database migration or seeding.");
        }
    }

    // ── Middleware Pipeline ───────────────────────────────────────────────────

    // Global error handling (must be first)
    app.UseMiddleware<ExceptionMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "Rekhta Balochi API v1");
            c.RoutePrefix = string.Empty; // Swagger at root
            c.DisplayRequestDuration();
            c.EnableFilter();
            c.EnableDeepLinking();
        });
    }
    else
    {
        app.UseHsts();
    }

    // CORS must be before HttpsRedirection so preflight OPTIONS requests
    // receive Access-Control-Allow-Origin before any redirect occurs.
    app.UseCors("DefaultCors");

    if (!app.Environment.IsDevelopment())
        app.UseHttpsRedirection();

    app.UseSerilogRequestLogging(opts =>
    {
        opts.EnrichDiagnosticContext = (diagnosticCtx, httpCtx) =>
        {
            diagnosticCtx.Set("RequestHost", httpCtx.Request.Host.Value ?? "");
            diagnosticCtx.Set("UserAgent", httpCtx.Request.Headers.UserAgent.FirstOrDefault() ?? "");
            diagnosticCtx.Set("UserId", httpCtx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "");
        };
    });

    // Serve wwwroot/audio/* files (for uploaded audio recitations)
    app.UseStaticFiles();

    app.UseResponseCaching();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    // Health check endpoint
    app.MapGet("/health", () => new
    {
        status = "healthy",
        timestamp = DateTime.UtcNow,
        version = "1.0.0"
    }).AllowAnonymous();

    Log.Information("Rekhta Balochi API is starting up...");
    await app.RunAsync();
}
catch (HostAbortedException)
{
    // Intentionally swallowed.
    // The EF Core design-time tools (dotnet ef migrations add / update) start the
    // application host just long enough to discover the DbContext, then deliberately
    // throw HostAbortedException to abort it.  This is normal — not a crash.
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
