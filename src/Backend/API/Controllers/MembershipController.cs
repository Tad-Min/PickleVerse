using System.Text.Json;
using Entities.DTOs;
using Entities.DTOs.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes membership status, checkout, payment refresh, and the PayOS webhook.</summary>
[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/Game/membership")]
public sealed class MembershipController(IMembershipService membership) : ControllerBase
{
    Guid Player => User.GetPlayerId();

    /// <summary>Return the current membership offer and purchase state for the signed-in player.</summary>
    [HttpGet]
    public Task<MembershipOffer> Read() => membership.Read(Player);

    /// <summary>Create or resume the player's membership checkout.</summary>
    [HttpPost("checkout"), EnableRateLimiting("auth")]
    public Task<MembershipOffer> Checkout(CancellationToken cancellation) => membership.Checkout(Player, cancellation);

    /// <summary>Reconcile the player's current purchase status and return the updated membership offer.</summary>
    [HttpPost("refresh")]
    public Task<MembershipOffer> Refresh(CancellationToken cancellation) => membership.Refresh(Player, cancellation);

    /// <summary>Pass a PayOS notification to the membership service and acknowledge successful processing.</summary>
    [HttpPost("/api/payments/payos/webhook"), AllowAnonymous, RequestSizeLimit(32 * 1024)]
    public async Task<ApiResponse> Webhook(JsonElement body, CancellationToken cancellation)
    {
        await membership.ReceiveWebhook(body, cancellation);
        return ApiResponse.SuccessResponse();
    }
}
