using System.Text.Json;
using Entities.DTOs;

namespace Services.Interfaces;

// Service contract cho trạng thái membership, checkout, refresh/webhook và gate quyền lợi.
public interface IMembershipService
{
    /// <summary>Return the player's current membership and eligible checkout offer.</summary>
    Task<MembershipOffer> Read(Guid player);
    /// <summary>Reuse an eligible payment order or create a new checkout for the player.</summary>
    Task<MembershipOffer> Checkout(Guid player, CancellationToken cancellation);
    /// <summary>Reconcile the player's pending checkout with PayOS and return the latest membership state.</summary>
    Task<MembershipOffer> Refresh(Guid player, CancellationToken cancellation);
    /// <summary>Verify a PayOS payment notification and reconcile the referenced membership order.</summary>
    Task ReceiveWebhook(JsonElement body, CancellationToken cancellation);
    /// <summary>Check that all supplied players have active membership.</summary>
    Task Require(params Guid[] players);
}
