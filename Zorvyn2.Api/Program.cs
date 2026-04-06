using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Zorvyn2.Api.Middleware;
using Zorvyn2.Api.Validators;
using Zorvyn2.BAL.Interfaces;
using Zorvyn2.BAL.Services;
using Zorvyn2.DAL.Data;
using Zorvyn2.DAL.Entities;
using Zorvyn2.DAL.Repositories;
using Zorvyn2.DAL.Repositories.Interfaces;
using Zorvyn2.DataContract.Common;

var builder = WebApplication.CreateBuilder(args);
var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

// ============ Serilog Configuration ============
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// ============ Database Configuration ============
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var serverVersion = new MySqlServerVersion(new Version(8, 0, 0));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, serverVersion)
        .LogTo(Console.WriteLine, LogLevel.Information)
        .EnableSensitiveDataLogging(builder.Environment.IsDevelopment())
        .EnableDetailedErrors(builder.Environment.IsDevelopment()));

// ============ Repository Registration ============
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IFinancialRecordRepository, FinancialRecordRepository>();

// ============ Service Registration ============
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IFinancialRecordService, FinancialRecordService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

// ============ JWT Authentication ============
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(secretKey),
        ClockSkew = TimeSpan.Zero // No tolerance for expired tokens
    };

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var userIdClaim = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                context.Fail("Invalid token.");
                return;
            }

            var userRepository = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
            var user = await userRepository.GetByIdAsync(userId);
            if (user == null || !user.IsActive)
            {
                context.Fail("Token is no longer valid for this user.");
                return;
            }

            var roleClaim = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
            if (!string.Equals(roleClaim, user.Role.Name, StringComparison.OrdinalIgnoreCase))
            {
                context.Fail("Token role is outdated.");
            }
        },
        OnChallenge = async context =>
        {
            if (context.Response.HasStarted)
            {
                return;
            }

            context.HandleResponse();
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";

            var response = ApiResponse<object>.FailResponse("You are not authorized to access this resource.");
            var json = JsonSerializer.Serialize(response, jsonOptions);
            await context.Response.WriteAsync(json);
        },
        OnForbidden = async context =>
        {
            if (context.Response.HasStarted)
            {
                return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";

            var response = ApiResponse<object>.FailResponse("You do not have permission to perform this action.");
            var json = JsonSerializer.Serialize(response, jsonOptions);
            await context.Response.WriteAsync(json);
        }
    };
});

builder.Services.AddAuthorization();

// ============ FluentValidation ============
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

// ============ Controllers ============
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid request." : e.ErrorMessage)
                .Distinct()
                .ToList();

            var response = ApiResponse<object>.FailResponse("One or more validation errors occurred.", errors);
            return new BadRequestObjectResult(response);
        };
    });

// ============ CORS ============
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ============ Rate Limiting ============
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 10
            }));

    options.RejectionStatusCode = 429;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";

        var response = ApiResponse<object>.FailResponse("Too many requests. Please try again later.");
        var json = JsonSerializer.Serialize(response, jsonOptions);
        await context.HttpContext.Response.WriteAsync(json, cancellationToken);
    };
});

// ============ Swagger / OpenAPI ============
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token as: Bearer {token}"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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

var app = builder.Build();

// ============ Middleware Pipeline ============
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Swagger always enabled for this demo project
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Zorvyn2 Finance API v1");
    options.RoutePrefix = string.Empty; // Serve Swagger at root
});

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ============ Auto-migrate and seed on startup ============
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await dbContext.Database.MigrateAsync();
        await EnsureBootstrapAdminAsync(dbContext, builder.Configuration);
        Log.Information("Database migration completed successfully.");
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "Database migration failed. Make sure MySQL is running and the connection string is correct.");
    }
}

Log.Information("Zorvyn2 Finance API started successfully!");
app.Run();

static async Task EnsureBootstrapAdminAsync(AppDbContext dbContext, IConfiguration configuration)
{
    var adminEmail = configuration["SeedSettings:AdminEmail"]?.Trim().ToLowerInvariant();
    var adminPassword = configuration["SeedSettings:AdminPassword"];
    var adminFullName = configuration["SeedSettings:AdminFullName"]?.Trim();

    if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
    {
        Log.Information("Bootstrap admin seeding skipped. Configure SeedSettings:AdminEmail and SeedSettings:AdminPassword to create an admin account.");
        return;
    }

    var adminRole = await dbContext.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
    if (adminRole == null)
    {
        Log.Warning("Bootstrap admin seeding skipped because Admin role was not found.");
        return;
    }

    var existingUser = await dbContext.Users
        .IgnoreQueryFilters()
        .FirstOrDefaultAsync(u => u.Email == adminEmail);

    if (existingUser == null)
    {
        dbContext.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FullName = string.IsNullOrWhiteSpace(adminFullName) ? "Bootstrap Admin" : adminFullName,
            Email = adminEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
            RoleId = adminRole.Id,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync();
        Log.Information("Bootstrap admin user created from SeedSettings.");
        return;
    }

    existingUser.FullName = string.IsNullOrWhiteSpace(adminFullName) ? existingUser.FullName : adminFullName;
    existingUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword);
    existingUser.RoleId = adminRole.Id;
    existingUser.IsActive = true;
    existingUser.IsDeleted = false;
    existingUser.UpdatedAt = DateTime.UtcNow;

    await dbContext.SaveChangesAsync();
    Log.Information("Bootstrap admin user updated from SeedSettings.");
}

// Make Program accessible for integration tests
public partial class Program { }
