using System.ComponentModel.DataAnnotations;
using Entities.Enums;
using Entities.Models;

namespace Entities.DTOs;

public sealed record AdminProfileResponse(string FullName, DateOnly? DateOfBirth, string? Gender,
    string? Address, string? PhoneNumber)
{
    public static AdminProfileResponse FromProfile(AdminProfile? profile) => new(
        profile?.FullName ?? string.Empty, profile?.DateOfBirth, profile?.Gender, profile?.Address, profile?.PhoneNumber);
}

public sealed class UpdateAdminProfileRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(160, ErrorMessage = "Họ tên tối đa 160 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    public DateOnly? DateOfBirth { get; set; }

    [StringLength(16)]
    public string? Gender { get; set; }

    [StringLength(500, ErrorMessage = "Địa chỉ tối đa 500 ký tự.")]
    public string? Address { get; set; }

    [StringLength(32, ErrorMessage = "Số điện thoại tối đa 32 ký tự.")]
    public string? PhoneNumber { get; set; }
}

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
