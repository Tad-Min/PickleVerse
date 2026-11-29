using Entities.Enums;

namespace Entities.DTOs;

public class AdminUserDto
{
    public bool EmailVerified { get; set; }
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PlayerName { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public UserStatus Status { get; set; }
    public int Elo { get; set; }
    public long TimePlayedSeconds { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AssignRoleRequest
{
    public Guid UserId { get; set; }
    public int RoleId { get; set; }
}

public class AdminAnalyticsResponse
{
    public int TotalUsers { get; set; }
    public int ActiveUsersToday { get; set; }
    public int TotalMatchesPlayed { get; set; }
    public long TotalPlayTimeSeconds { get; set; }
    public int TotalReportsPending { get; set; }
}

public class AiTechniqueErrorHeatmapDto
{
    public int TechniqueId { get; set; }
    public string TechniqueName { get; set; } = string.Empty;
    public int TotalErrorsCount { get; set; }
    public List<ErrorTypeBreakdownDto> ErrorBreakdown { get; set; } = new List<ErrorTypeBreakdownDto>();
}

public class ErrorTypeBreakdownDto
{
    public string ErrorType { get; set; } = string.Empty;
    public int Count { get; set; }
}
