using System.ComponentModel.DataAnnotations;

namespace Entities.DTOs;

public class PlayerProfileResponse
{
    public Guid UserId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public int Elo { get; set; }
    public bool IsMale { get; set; }
    public int Level { get; set; }
    public int Exp { get; set; }
    public int WinStreak { get; set; }
    public int DayStreak { get; set; }
    public int WinCount { get; set; }
    public int LoseCount { get; set; }
    public double WinRate { get; set; }
    public long TimePlayedSeconds { get; set; }
    public string TimePlayedFormatted { get; set; } = string.Empty;
}

public class UpdateProfileRequest
{
    [MinLength(3, ErrorMessage = "Tên người chơi cần ít nhất 3 ký tự.")]
    [MaxLength(18, ErrorMessage = "Tên người chơi tối đa 18 ký tự.")]
    public string? PlayerName { get; set; }
    public string? Avatar { get; set; }
    public bool? IsMale { get; set; }
}

public class SyncTimeRequest
{
    public long PlayedSeconds { get; set; }
}
