using Entities.DTOs;
using Entities.Models;

namespace Services.Interfaces;

public interface IModerationService
{
    /// <summary>List moderation sanctions with an optional account filter.</summary>
    Task<List<UserSanction>> Sanctions(Guid? user);
    /// <summary>List sanctions with player display names for administration.</summary>
    Task<List<AdminSanctionDto>> AdminSanctions(Guid? user);
    /// <summary>List moderation appeals with an optional account filter.</summary>
    Task<List<SanctionAppeal>> Appeals(Guid? user);
    /// <summary>List appeals with player and reviewer display names for administration.</summary>
    Task<List<AdminAppealDto>> AdminAppeals(Guid? user);
    /// <summary>Apply an administrator's sanction request and return the resulting record.</summary>
    Task<UserSanction> Apply(Guid actor, SanctionRequest request);
    /// <summary>Lift the active sanction and refresh the account's access state.</summary>
    Task Revoke(Guid actor, Guid user, string reason);
    /// <summary>Record a moderation decision on a player report and apply any required follow-up restriction.</summary>
    Task ReviewReport(Guid actor, ReviewReportRequest request);
    /// <summary>Validate and record an appeal from a player affected by a sanction.</summary>
    Task<SanctionAppeal> SubmitAppeal(Guid user, AppealRequest request);
    /// <summary>Record the administrator's appeal decision and apply its effect on the sanction.</summary>
    Task<SanctionAppeal> ReviewAppeal(Guid actor, Guid appeal, AppealReviewRequest request);
    /// <summary>Record an authorized stop request for a live match.</summary>
    Task<DedicatedOperationRecord> StopMatch(Guid actor, Guid match, string reason);
    /// <summary>Read the available Dedicated stop operation for the match.</summary>
    Task<DedicatedOperationRecord?> StopOperation(Guid match);
    /// <summary>Expire ended sanctions and update affected account access.</summary>
    Task Expire();
}
