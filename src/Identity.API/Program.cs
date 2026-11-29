using Identity.API.Middleware;
using Identity.Application;
using Identity.Infrastructure;
using Microsoft.OpenApi;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Clean Architecture Layers
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

// CORS for DevRadar Web / Frontend
var corsRaw = builder.Configuration["Cors:AllowedOrigins"];
var corsOrigins = !string.IsNullOrWhiteSpace(corsRaw)
    ? corsRaw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    : builder.Configuration.GetSection("Cors:AllowedOrigins").GetChildren()
        .Select(c => c.Value?.Trim())
        .Where(v => !string.IsNullOrEmpty(v))
        .Select(v => v!)
        .ToArray();
if (corsOrigins.Length == 0)
{
    corsOrigins = new[] { "http://localhost:3000", "http://localhost:5173" };
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Request logging: đặt ĐẦU pipeline để log mọi request kèm thời gian phản hồi
app.UseMiddleware<RequestLoggingMiddleware>();

// Custom Global Exception Handler Middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Configure HTTP Pipeline
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "DevRadar Identity API v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/healthz", () => Results.Ok(new { status = "Healthy", service = "IdentityService", timestamp = DateTime.UtcNow }));

// Auto-migrate database on startup (cần thiết khi chạy trong Docker container)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Identity.Infrastructure.Persistence.IdentityDbContext>();
    db.Database.Migrate();

    var passwordHasher = scope.ServiceProvider.GetRequiredService<Identity.Application.Common.Interfaces.IPasswordHasher>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    // Development: seed đủ user test. Production: Seed__TestUsers=false -> chỉ Role/RBAC + admin (mật khẩu từ env).
    var seedOptions = new Identity.Infrastructure.Persistence.IdentitySeedOptions
    {
        SeedTestUsers = app.Configuration.GetValue("Seed:TestUsers", app.Environment.IsDevelopment()),
        AdminUserName = app.Configuration["Seed:AdminUserName"] ?? "admin",
        AdminEmail = app.Configuration["Seed:AdminEmail"] ?? "admin@devradar.io",
        AdminPassword = app.Configuration["Seed:AdminPassword"]
    };
    Identity.Infrastructure.Persistence.IdentityDataSeeder.SeedAsync(db, passwordHasher, logger, seedOptions).GetAwaiter().GetResult();
}

app.Run();

public partial class Program { }
