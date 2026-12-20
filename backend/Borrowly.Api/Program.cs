using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Borrowly.Api.Configuration;
using Borrowly.Api.Hubs;
using Borrowly.Api.Middleware;
using Borrowly.Api.Services;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DependencyInjection;
using Borrowly.Infrastructure.DependencyInjection;
using Borrowly.Infrastructure.Options;
using Borrowly.Infrastructure.Persistence;
using Borrowly.Api.OpenApi;
using Borrowly.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

DotEnvLoader.Configure(builder);

// Register Clean Architecture layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddSignalR();

builder.Services.AddSingleton<RealtimeSessionRegistry>();
builder.Services.AddSingleton<MessagingRateLimiter>();
builder.Services.AddSingleton<IRealtimeSessionRevoker>(
    sp => sp.GetRequiredService<RealtimeSessionRegistry>());

builder.Services.AddScoped<
    INotificationPublisher,
    SignalRNotificationPublisher>();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<
        BearerSecuritySchemeTransformer>();

    options.AddOperationTransformer<
        BearerSecurityOperationTransformer>();
});
// Configure CORS for frontend dev & configured origins
var configuredOrigins = (builder.Configuration["Cors:AllowedOrigins"] ?? string.Empty)
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

var allowedOrigins = configuredOrigins.Length == 0 && builder.Environment.IsDevelopment()
    ? new[] { "http://localhost:5173", "https://localhost:5173" }
    : configuredOrigins;

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Configure sliding-window rate limiting on sensitive auth endpoints
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        var payload = JsonSerializer.Serialize(new
        {
            statusCode = StatusCodes.Status429TooManyRequests,
            code = "RATE_LIMITED",
            message = "Too many requests from your IP address. Please wait a moment and try again.",
            traceId = context.HttpContext.TraceIdentifier
        });
        await context.HttpContext.Response.WriteAsync(payload, cancellationToken);
    };

    var authPermitLimit = builder.Configuration.GetValue<int?>("RateLimiting:AuthPermitLimitPerMinute") ?? 15;

    options.AddPolicy("AuthSensitivePolicy", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: ip,
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = authPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 4,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });
});

// Configure JWT Bearer Authentication
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services
    .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>, IServiceProvider>((options, jwtOptionsAccessor, sp) =>
    {
        var timeProvider = sp.GetService<TimeProvider>();
        if (timeProvider is not null)
        {
            options.TimeProvider = timeProvider;
        }

        var jwt = jwtOptionsAccessor.Value;
        var keyBytes = string.IsNullOrWhiteSpace(jwt.SecretKey)
            ? []
            : Encoding.UTF8.GetBytes(jwt.SecretKey);

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = keyBytes.Length >= 32 &&
                !jwt.SecretKey.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase)
                ? new SymmetricSecurityKey(keyBytes)
                : throw new InvalidOperationException("A valid JWT signing key is required."),
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var userIdRaw = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var stamp = context.Principal?.FindFirstValue(JwtTokenService.SecurityStampClaimType);

                if (!int.TryParse(userIdRaw, out var userId) || string.IsNullOrWhiteSpace(stamp))
                {
                    context.Fail("Invalid token claims.");
                    return;
                }

                var userRepository = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                var user = await userRepository.GetActiveByIdAsync(userId, context.HttpContext.RequestAborted);

                if (user is null ||
                    user.IsSuspended ||
                    !user.IsEmailVerified ||
                    !string.Equals(user.SecurityStamp, stamp, StringComparison.Ordinal))
                {
                    context.Fail("Session has been invalidated.");
                }
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";

                var payload = JsonSerializer.Serialize(new
                {
                    statusCode = StatusCodes.Status401Unauthorized,
                    code = "UNAUTHORIZED",
                    message = "Authentication is required to access this resource.",
                    traceId = context.HttpContext.TraceIdentifier
                });

                await context.Response.WriteAsync(payload);
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";

                var payload = JsonSerializer.Serialize(new
                {
                    statusCode = StatusCodes.Status403Forbidden,
                    code = "FORBIDDEN",
                    message = "You do not have permission to perform this action.",
                    traceId = context.HttpContext.TraceIdentifier
                });

                await context.Response.WriteAsync(payload);
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json",
            "Borrowly API v1");
    });
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors("FrontendCors");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat", options =>
{
    options.CloseOnAuthenticationExpiration = true;
});

app.MapHub<NotificationHub>(
    "/hubs/notifications",
    options =>
    {
        options.CloseOnAuthenticationExpiration = true;
    });

if (!EF.IsDesignTime && app.Environment.IsDevelopment())
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BorrowlyDbContext>();
        if (db.Database.IsRelational())
        {
            await db.Database.MigrateAsync();
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Skipped automatic database migration on startup.");
    }
}

if (!EF.IsDesignTime &&
    app.Environment.IsDevelopment() &&
    app.Configuration.GetValue<bool>("Database:SeedTestUsers"))
{
    try
    {
        await DatabaseSeeder.SeedTestUsersAsync(app.Services);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Skipped automatic test user seeding on startup.");
    }
}
if (!EF.IsDesignTime &&
    app.Environment.IsDevelopment() &&
    app.Configuration.GetValue<bool>("Database:SeedDemoData"))
{
    try
    {
        await DatabaseSeeder.SeedDemoDataAsync(app.Services);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Skipped demo data seeding on startup.");
    }
}

app.Run();

public partial class Program;
