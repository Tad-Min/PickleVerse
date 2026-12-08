using System.Net;
using System.Security.Cryptography;
using Entities.DTOs;
using Entities.Enums;
using Entities.Exceptions;
using Entities.Game;
using PickleVerse.Replays;
using Repositories.Caching;
using Repositories.UnitOfWork;
using Services.Interfaces;

namespace Services.Implementations;

// These capabilities only read one replay; they never create a login or alter a game session.
/// <summary>Issues and validates short-lived administrator grants for replay playback.</summary>
public sealed class ReplayLaunchService(IUnitOfWork unit, IMatchReplayService replays,
    ReplayLaunchRepository grants, TimeProvider clock) : IReplayLaunchService
{
    static readonly TimeSpan LaunchLifetime = TimeSpan.FromMinutes(2);
    static readonly TimeSpan ViewLifetime = TimeSpan.FromHours(2);
    DateTime Now => clock.GetUtcNow().UtcDateTime;
    /// <summary>Generate a random token for a replay launch code or viewing session.</summary>
    static string Token() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    /// <summary>Check whether the presented replay credential has the expected format.</summary>
    static bool Valid(string token) => token is { Length: 64 } && token.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
    /// <summary>Create the response for an invalid or expired replay launch credential.</summary>
    static AppException Expired() => new("Vé xem replay đã hết hạn hoặc đã được sử dụng. Hãy mở lại replay từ mục bằng chứng trên trang Admin.", HttpStatusCode.Unauthorized);
    /// <summary>Require an active administrator session before issuing or redeeming replay access.</summary>
    async Task Guard(ReplayLaunchAccess access)
    {
        if (access.ExpiresAt <= Now) throw Expired();
        var user = await unit.Users.GetByIdWithRoleAndProfileAsync(access.AdminId);
        if (user == null || user.Authversion != access.AuthVersion || user.Status != UserStatus.Active || user.Role?.Rolename != "Admin")
            throw new AppException("Quyền xem replay của phiên Admin này đã bị thu hồi.", HttpStatusCode.Forbidden);
    }
    /// <summary>Issue an expiring one-time launch code for the authorized administrator and match.</summary>
    public async Task<ReplayLaunchLink> Issue(Guid admin, int authVersion, Guid match)
    {
        var access = new ReplayLaunchAccess(admin, authVersion, match, Now + LaunchLifetime);
        await Guard(access);
        await replays.Read(admin, match, admin: true);
        string code = Token();
        if (!await grants.Issue(code, access, LaunchLifetime)) throw new AppException("Chưa thể mở replay. Hãy quay lại mục bằng chứng trên trang Admin.", HttpStatusCode.ServiceUnavailable);
        return new(match, $"pickleverse://replay/{match:N}?code={code}", access.ExpiresAt);
    }
    /// <summary>Consume a launch code and issue a short-lived viewing token for the match.</summary>
    public async Task<ReplayLaunchView> Redeem(string code)
    {
        if (!Valid(code)) throw Expired();
        var access = await grants.ReadCode(code) ?? throw Expired();
        await Guard(access);
        var metadata = await replays.Read(access.AdminId, access.MatchId, admin: true);
        string token = Token();
        var view = access with { ExpiresAt = Now + ViewLifetime };
        // Consume only after metadata is available. Concurrent redeems have exactly one winner.
        if (!await grants.Exchange(code, access, token, view, ViewLifetime)) throw Expired();
        return new(access.MatchId, token, view.ExpiresAt, metadata);
    }
    /// <summary>Validate the viewing token, match, and administrator session.</summary>
    async Task<ReplayLaunchAccess> Access(string token, Guid match)
    {
        if (!Valid(token)) throw Expired();
        var access = await grants.ReadView(token) ?? throw Expired();
        await Guard(access);
        if (access.MatchId != match) throw new AppException("Vé xem không thuộc replay này.", HttpStatusCode.Forbidden);
        return access;
    }
    /// <summary>Read the replay manifest using a valid viewing token.</summary>
    public async Task<ReplayMetadata> Read(string token, Guid match)
    {
        var access = await Access(token, match);
        return await replays.Read(access.AdminId, match, admin: true);
    }
    /// <summary>Read one replay chunk using a valid viewing token.</summary>
    public async Task<ReplayChunkUpload> Chunk(string token, Guid match, int index)
    {
        var access = await Access(token, match);
        return await replays.Chunk(access.AdminId, match, index, admin: true);
    }
}
