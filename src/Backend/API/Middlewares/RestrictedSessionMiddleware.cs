using API.Filters;
using Entities.DTOs.Common;

namespace API.Middlewares;

/// <summary>Checks the access policy of a restricted login before forwarding the request.</summary>
public sealed class RestrictedSessionMiddleware(RequestDelegate next)
{
    /// <summary>Reject appeals-only sessions on endpoints without the restricted-session allowance.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true && context.User.FindFirst("access_scope")?.Value == "appeals"
            && context.GetEndpoint()?.Metadata.GetMetadata<AllowRestrictedSessionAttribute>() == null)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(ApiResponse.ErrorResponse("Tài khoản chỉ được xem quyết định và gửi khiếu nại.", "account_restricted"));
            return;
        }
        await next(context);
    }
}
