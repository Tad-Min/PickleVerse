using Entities.DTOs;

namespace Services.Interfaces;

public interface IProgressResetService
{
    /// <summary>Summarize which progression records would be affected by the selected reset.</summary>
    Task<ProgressResetPreview> Preview(Guid player, ProgressResetSelection selection);
    /// <summary>Reset the selected progress under lock and record the operation in the audit log.</summary>
    Task<ProgressResetReceipt> Execute(Guid actor, Guid player, ExecuteProgressReset request);
}
