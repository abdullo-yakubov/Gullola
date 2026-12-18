using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using FlowerShop.Application.Interfaces;
using FlowerShop.Infrastructure.Services;
using FlowerShop.Application.DTOs.Common;
using FlowerShop.Application.Validators;
using FlowerShop.API.Middleware;
using FlowerShop.Infrastructure.Persistence;
using FlowerShop.Infrastructure.Persistence.Repositories;
using FlowerShop.Infrastructure.Seed;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();
builder.Host.UseSerilog();

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<LoyaltyService>();
builder.Services.AddScoped<PricingService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<OrderWorkflowService>();
builder.Services.AddScoped<ProductRepository>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IPaymentGateway, SandboxPaymentGateway>();
builder.Services.AddScoped<IOutboxPublisher, OutboxPublisher>();
builder.Services.AddScoped<FlowerShop.Infrastructure.Services.OutboxDispatcher>();
builder.Services.AddHostedService<FlowerShop.Infrastructure.Services.OutboxWorker>();
builder.Services.AddHostedService<FlowerShop.Infrastructure.Services.ReservationExpiryWorker>();
builder.Services.AddScoped<IAiAssistantService, DeterministicAiAssistantService>();

builder.Services.AddSingleton<IFileStorageService>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var dir = cfg["FileStorage:BasePath"] ?? Path.Combine(env.ContentRootPath, "uploads");
    return new LocalFileStorageService(dir);
});

var smsProvider = builder.Configuration["Sms:Provider"] ?? "Mock";
var mockSms = smsProvider.Equals("mock", StringComparison.OrdinalIgnoreCase);
if (mockSms && !builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
    throw new InvalidOperationException("Sms:Provider=Mock is allowed only in Development. Configure a real SMS provider.");
if (builder.Environment.IsDevelopment() || mockSms)
    builder.Services.AddScoped<ISmsService, MockSmsService>();
else
    builder.Services.AddScoped<ISmsService, EskizSmsService>();

var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();
if (jwtSettings.SecretKey.Length < 32)
    throw new InvalidOperationException(
        "Jwt:SecretKey must be at least 32 characters. Set JWT_SECRET_KEY in .env or Jwt:SecretKey in appsettings.Development.json.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey))
        };
    });
builder.Services.AddAuthorization(FlowerShop.API.Security.AuthorizationPolicies.Configure);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(opt =>
    {
        // Same envelope as AppException errors: { success:false, error:{ code, message, details[] } }
        opt.InvalidModelStateResponseFactory = ctx =>
        {
            var details = ctx.ModelState
                .Where(kv => kv.Value?.Errors.Count > 0)
                .SelectMany(kv => kv.Value!.Errors.Select(e => new ApiErrorDetail(
                    kv.Key, string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Некорректное значение" : e.ErrorMessage)))
                .ToList();
            var message = details.FirstOrDefault()?.Message ?? "Проверьте введённые данные";
            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(ApiResponse<object>.Fail("VALIDATION_ERROR", message, details));
        };
    });
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<SendOtpValidator>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Flower Shop API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer {token}'",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddCors(opt =>
    opt.AddDefaultPolicy(p => p
        .WithOrigins(builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"])
        .AllowAnyHeader()
        .AllowAnyMethod()));

// Limits are per client IP: a single shared window would let one client lock everyone out.
static string ClientKey(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
builder.Services.AddRateLimiter(opt =>
{
    opt.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opt.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            ApiResponse<object>.Fail("RATE_LIMIT", "Слишком много запросов. Попробуйте позже."), ct);
    };
    opt.AddPolicy("otp", ctx => RateLimitPartition.GetFixedWindowLimiter(ClientKey(ctx),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromHours(1) }));
    opt.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(ctx),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 100, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddMemoryCache();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(db);
    if (app.Environment.IsDevelopment())
        await DemoDataSeeder.SeedAsync(db);
}

app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

var uploadsDir = app.Configuration["FileStorage:BasePath"]
    ?? Path.Combine(app.Environment.ContentRootPath, "uploads");
Directory.CreateDirectory(uploadsDir);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsDir),
    RequestPath = "/uploads"
});
app.UseStaticFiles();

app.UseCors();
app.UseRateLimiter();

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Flower Shop API v1"));

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (FlowerShop.Infrastructure.Persistence.AppDbContext db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct)
        ? Results.Ok(new { status = "healthy", service = "gulora-api", version = "1.0.0" })
        : Results.Json(new { status = "unhealthy" }, statusCode: 503)).AllowAnonymous();

app.Run();
