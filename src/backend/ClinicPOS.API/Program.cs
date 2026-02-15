using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ClinicPOS.API.Data;
using ClinicPOS.API.Middleware;
using ClinicPOS.API.Services;

var builder = WebApplication.CreateBuilder(args);

// ===== 1. DATABASE (PostgreSQL) =====
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? $"Host={Env("POSTGRES_HOST", "localhost")};Port={Env("POSTGRES_PORT", "5432")};Database={Env("POSTGRES_DB", "clinicpos")};Username={Env("POSTGRES_USER", "clinicpos")};Password={Env("POSTGRES_PASSWORD", "clinicpos_secret")}";

builder.Services.AddDbContext<ClinicDbContext>(options =>
    options.UseNpgsql(connectionString));

// ===== 2. REDIS CACHE =====
var redisConnection = builder.Configuration["Redis:Connection"]
    ?? $"{Env("REDIS_HOST", "localhost")}:{Env("REDIS_PORT", "6379")}";

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnection;
    options.InstanceName = "ClinicPOS:";
});

// ===== 3. RABBITMQ =====
builder.Services.AddSingleton<RabbitMqService>();

// ===== 4. JWT AUTHENTICATION =====
var jwtSecret = builder.Configuration["Jwt:Secret"] ?? Env("JWT_SECRET", "YourSuperSecretKeyAtLeast32CharactersLong!!");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? Env("JWT_ISSUER", "ClinicPOS");
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? Env("JWT_AUDIENCE", "ClinicPOS");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

// ===== 5. AUTHORIZATION POLICIES =====
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CanCreatePatient", policy =>
        policy.RequireRole("Admin", "User"));

    options.AddPolicy("CanViewPatient", policy =>
        policy.RequireAuthenticatedUser());

    options.AddPolicy("CanCreateAppointment", policy =>
        policy.RequireRole("Admin", "User"));

    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));
});

// ===== 6. CORS =====
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ===== 7. SERVICES =====
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<PatientService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<CacheService>();
builder.Services.AddScoped<DataSeeder>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ===== 8. MIDDLEWARE PIPELINE =====
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantMiddleware>();
app.MapControllers();

// ===== 9. RUN MIGRATIONS =====
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    logger.LogInformation("Applying database migrations...");
    try
    {
        db.Database.Migrate();
        logger.LogInformation("Migrations applied successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error applying migrations. Retrying in 5 seconds...");
        await Task.Delay(5000);
        db.Database.Migrate();
        logger.LogInformation("Migrations applied on retry.");
    }
}

// ===== 10. RUN SEEDER =====
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();
    await seeder.SeedAsync();
}

// ===== 11. INITIALIZE RABBITMQ =====
var rabbitMq = app.Services.GetRequiredService<RabbitMqService>();
await rabbitMq.InitializeAsync();

app.Run();

// Helper to read environment variables with defaults
static string Env(string name, string defaultValue)
    => Environment.GetEnvironmentVariable(name) ?? defaultValue;

// Make Program class accessible for integration tests
public partial class Program { }
