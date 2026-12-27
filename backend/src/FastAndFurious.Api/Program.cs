using System.Text;
using FastAndFurious.Api.Configuration;
using FastAndFurious.Api.Endpoints;
using FastAndFurious.Api.Health;
using FastAndFurious.Api.Middleware;
using FastAndFurious.Api.Resilience;
using FastAndFurious.Application;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Infrastructure;
using FastAndFurious.Infrastructure.Persistence;
using FastAndFurious.Infrastructure.Seed;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

LoadDotEnvIfPresent();

var builder = WebApplication.CreateBuilder(args);

var jwt = RequiredEnvironment.Jwt();
_ = RequiredEnvironment.RequireInt("AUTH_RETRY_MAX_ATTEMPTS");
_ = RequiredEnvironment.RequireInt("AUTH_RETRY_BASE_DELAY_MS");
var connectionString = RequiredEnvironment.ConnectionString();
var swaggerEnabled = RequiredEnvironment.IsSwaggerEnabled();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString, jwt);
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy("El proceso está en ejecución."), tags: [HealthCheckTags.Live])
    .AddDbContextCheck<FastAndFuriousDbContext>("database", tags: [HealthCheckTags.Ready])
    .AddCheck<StartupReadinessHealthCheck>("startup", tags: [HealthCheckTags.Ready]);
builder.Services.AddSingleton<AuthRetryPipeline>();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(ApiResponse.Fail(401, "No autorizado.", ["UNAUTHORIZED"]));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(ApiResponse.Fail(403, "Prohibido.", ["FORBIDDEN"]));
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var origins = (Environment.GetEnvironmentVariable("CORS_ORIGINS") ?? "http://localhost:4200,http://127.0.0.1:4200")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

if (swaggerEnabled)
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "FastAndFurious API",
            Version = "v1",
            Description = "API de admisión, liquidación y reporte. Todas las respuestas usan { errors, message, data, succeeded, httpCode }."
        });
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "JWT Bearer. Ejemplo: Bearer {token}",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        });
        options.AddSecurityRequirement(document =>
        {
            var requirement = new OpenApiSecurityRequirement();
            requirement.Add(new OpenApiSecuritySchemeReference("Bearer", document), []);
            return requirement;
        });
    });
}

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (swaggerEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapHealthEndpoints();
app.MapApiEndpoints();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync(CancellationToken.None);
}

app.Run();

static void LoadDotEnvIfPresent()
{
    foreach (var path in EnumerateDotEnvCandidates())
    {
        if (!File.Exists(path))
        {
            continue;
        }

        foreach (var line in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
            {
                continue;
            }

            var idx = line.IndexOf('=');
            if (idx <= 0)
            {
                continue;
            }

            var key = line[..idx].Trim();
            var value = line[(idx + 1)..].Trim().Trim('"');
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }

        break;
    }
}

static IEnumerable<string> EnumerateDotEnvCandidates()
{
    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        var directory = new DirectoryInfo(Path.GetFullPath(start));
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, ".env");
            if (seen.Add(candidate))
            {
                yield return candidate;
            }

            directory = directory.Parent;
        }
    }
}

/// <summary>Punto de entrada de la API. Visible para las pruebas de integración.</summary>
public partial class Program;
