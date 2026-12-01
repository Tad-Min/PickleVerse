using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using API.Filters;
using API.Middlewares;
using API.OpenApi;
using Entities.DTOs.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Services.Interfaces;

namespace API.Configuration;

internal static class ApiHosting
{
    /// <summary>Configure controller JSON for Unity, request decompression, and the admin web CORS policy.</summary>
    internal static void RegisterHttpServices(IServiceCollection services)
    {
        services.AddControllers(options => options.Filters.Add<ApiResponseFilter>()).AddJsonOptions(options =>
        {
            // The shared Unity game models use serializable fields and named enums.
            options.JsonSerializerOptions.IncludeFields = true;
            options.JsonSerializerOptions.IgnoreReadOnlyProperties = true;
            options.JsonSerializerOptions.Converters.Add(new Entities.Enums.GameplayEnumConverter());
        });
        services.AddRequestDecompression();

        services.AddCors(options =>
        {
            options.AddPolicy("AdminWebPolicy", policy =>
            {
                policy.WithOrigins("http://localhost:5173", "http://localhost:3000", "http://127.0.0.1:5173")
                      .WithExposedHeaders("Content-Disposition", "X-Dataset-Sha256")
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .AllowCredentials();
            });
        });
    }

    /// <summary>Đăng ký JWT, authorization và giới hạn tần suất cho các endpoint auth theo địa chỉ client.</summary>
    internal static void RegisterSecurity(IServiceCollection services, IConfiguration configuration, string jwtKey)
    {
        var jwtIssuer = configuration["Jwt:Issuer"] ?? "PickleVerseAPI";
        var jwtAudience = configuration["Jwt:Audience"] ?? "PickleVerseClient";

        // Khi request mang Bearer token, handler kiểm chữ ký, issuer/audience và hạn JWT.
        // Nếu các bước này đạt, OnTokenValidated tiếp tục đối chiếu phiên trong database.
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ValidateActiveSession
                };
            });

        services.AddAuthorization();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await context.HttpContext.Response.WriteAsJsonAsync(ApiResponse.ErrorResponse("Quá nhiều yêu cầu. Vui lòng thử lại sau 60 giây.", "rate_limited"), cancellationToken);
            };
        });
    }

    /// <summary>Register the central exception handler and OpenAPI response envelope transformer.</summary>
    internal static void RegisterApiResponses(IServiceCollection services)
    {
        services.AddOpenApi(options => options.AddOperationTransformer<ApiResponseOperationTransformer>());

        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();
    }

    /// <summary>Ensure the object storage bucket exists before the API starts handling requests.</summary>
    internal static async Task InitializeStorage(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var storageService = scope.ServiceProvider.GetRequiredService<IStorageService>();
        await storageService.EnsureBucketExistsAsync();
    }

    /// <summary>Lắp middleware HTTP theo thứ tự xử lý lỗi -> xác thực danh tính -> kiểm soát quyền truy cập.</summary>
    internal static void ConfigureRequestPipeline(WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages(async statusContext =>
        {
            var context = statusContext.HttpContext;
            if (context.Request.Path.StartsWithSegments("/api"))
                await context.Response.WriteAsJsonAsync(ApiResponse.ErrorResponse(ApiResponseFilter.DefaultMessage(context.Response.StatusCode)));
        });
        app.UseRequestDecompression();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", "PickleVerse API v1");
                options.DocumentTitle = "PickleVerse API";
            });
        }

        // Docker dev exposes HTTP; deployed environments must terminate TLS.
        if (!app.Environment.IsDevelopment())
            app.UseHttpsRedirection();

        app.UseCors("AdminWebPolicy");
        app.UseRateLimiter();
        // Authentication tạo ClaimsPrincipal từ JWT trước; RestrictedSessionMiddleware
        // và Authorization phía sau dùng danh tính/scope đó để quyết định request được đi tiếp.
        app.UseAuthentication();
        app.UseMiddleware<RestrictedSessionMiddleware>();
        app.UseAuthorization();
    }

    /// <summary>Return HTTP 200 when the backend dependencies are ready, or 503 when a readiness probe fails.</summary>
    internal static async Task<IResult> Readiness(IReadinessService readiness, CancellationToken ct) =>
        await readiness.Check(ct) ? Results.Ok(new { status = "ready" }) : Results.StatusCode(503);

    /// <summary>Sau khi JWT hợp lệ về chữ ký, kiểm tra user/auth_version/scope còn khớp trạng thái hiện tại hay không.</summary>
    static async Task ValidateActiveSession(TokenValidatedContext context)
    {
        // Logout, đổi mật khẩu hoặc thay đổi trạng thái sẽ tăng auth_version; vì vậy JWT cũ
        // bị từ chối tại đây trước khi controller xử lý endpoint có [Authorize].
        var principal = context.Principal;
        if (!Guid.TryParse(principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ||
            !int.TryParse(principal?.FindFirst("auth_version")?.Value, out int version) ||
            !await context.HttpContext.RequestServices.GetRequiredService<IAuthService>().ValidateSessionAsync(id, version,
                principal?.FindFirst("access_scope")?.Value ?? "game"))
            context.Fail("Phiên đăng nhập đã hết hiệu lực.");
    }
}
