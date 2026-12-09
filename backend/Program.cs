using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using SaborDaVila.Api.Audit;
using SaborDaVila.Api.Auth;
using SaborDaVila.Api.Common;
using SaborDaVila.Api.Database;
using SaborDaVila.Api.Expenses;
using SaborDaVila.Api.Finance;
using SaborDaVila.Api.Inventory;
using SaborDaVila.Api.Menu;
using SaborDaVila.Api.Orders;
using SaborDaVila.Api.Sales;
using SaborDaVila.Api.Storage;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Connection string 'Postgres' não configurada.");

var dataSource = NpgsqlDataSource.Create(connectionString);
builder.Services.AddSingleton(dataSource);
builder.Services.AddSingleton<DbSessionFactory>();
builder.Services.AddSingleton<MigrationRunner>();
builder.Services.AddScoped<MenuRepository>();
builder.Services.AddScoped<MenuService>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UsersService>();
builder.Services.AddScoped<InventoryRepository>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<ExpenseRepository>();
builder.Services.AddScoped<ExpenseService>();
builder.Services.AddScoped<OrderRepository>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<FinanceRepository>();
builder.Services.AddScoped<FinanceService>();
builder.Services.AddScoped<SaleRepository>();
builder.Services.AddScoped<SaleService>();
builder.Services.AddScoped<AuditRepository>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddSingleton<PhotoStorage>();
builder.Services.AddSignalR();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
    ?? throw new InvalidOperationException("Seção 'Jwt' não configurada.");
if (string.IsNullOrWhiteSpace(jwtOptions.Secret))
    throw new InvalidOperationException("Jwt:Secret não configurado.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"].ToString();
                if (accessToken.Length > 0 && context.Request.Path.StartsWithSegments("/hubs"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var principal = context.Principal!;
                var users = context.HttpContext.RequestServices.GetRequiredService<UserRepository>();
                var user = Guid.TryParse(principal.FindFirstValue("sub"), out var userId)
                    ? await users.GetByIdAsync(userId)
                    : null;

                if (user is null || user.Role != principal.FindFirstValue("role"))
                    context.Fail("user no longer exists or has a different role");
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", policy => policy.RequireRole("admin"));

var loginPermitLimit = builder.Configuration.GetValue("RateLimiting:LoginPermitLimit", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = (context, cancellationToken) =>
        new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
            new { error = new ApiError("too_many_requests", "too many login attempts, try again in a minute") },
            cancellationToken));
    options.AddPolicy("login", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = loginPermitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173", "http://127.0.0.1:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

var app = builder.Build();

if (args is ["migrate", ..])
{
    var runner = app.Services.GetRequiredService<MigrationRunner>();
    var applied = await runner.RunAsync();
    Console.WriteLine($"migrations applied: {applied}");
    return;
}

if (args is ["create-user", var email, var password, var name, ..])
{
    using var scope = app.Services.CreateScope();
    var authService = scope.ServiceProvider.GetRequiredService<AuthService>();
    var role = args.Length > 4 ? args[4] : "admin";
    var newUser = await authService.CreateUserAsync(email, password, name, role);
    Console.WriteLine($"Usuário criado: {newUser.Id} <{newUser.Email}> role={newUser.Role}");
    return;
}

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseCors("Frontend");

var photoStorage = app.Services.GetRequiredService<PhotoStorage>();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(photoStorage.Root),
    RequestPath = PhotoStorage.RequestPath
});

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapMenuEndpoints();
app.MapAuthEndpoints();
app.MapUsersEndpoints();
app.MapInventoryEndpoints();
app.MapExpenseEndpoints();
app.MapAuditEndpoints();
app.MapOrderEndpoints();
app.MapFinanceEndpoints();
app.MapSaleEndpoints();
app.MapHub<OrdersHub>("/hubs/orders").RequireAuthorization();

app.MapGet("/api/health", async (NpgsqlDataSource db) =>
{
    await using var command = db.CreateCommand("SELECT 1");
    await command.ExecuteScalarAsync();
    return new { ok = true };
});

app.Run();
