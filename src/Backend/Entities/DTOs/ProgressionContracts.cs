using System.ComponentModel.DataAnnotations;

namespace Entities.DTOs;

public class MissionDto
{
    public int MissionId { get; set; }
    public string MissionName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // DAILY, WEEKLY, EVENT
    public int Target { get; set; }
    public string Reward { get; set; } = string.Empty;
    public int CurrentProgress { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsClaimed { get; set; }
}

public class AchievementDto
{
    public int AchievementId { get; set; }
    public string AchievementCode { get; set; } = string.Empty;
    public string AchievementName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int Target { get; set; }
    public string Reward { get; set; } = string.Empty;
    public int CurrentProgress { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsClaimed { get; set; }
}

public class CreateMissionRequest
{
    public PickleVerse.Progression.ProgressMetric Metric { get; set; } = PickleVerse.Progression.ProgressMetric.Matches;
    [Required(ErrorMessage = "Vui lòng nhập thông tin bắt buộc.")]
    public string MissionName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = "DAILY"; // DAILY, WEEKLY
    public int Target { get; set; } = 5;
    public PickleVerse.Progression.RewardBundle Reward { get; set; } = new(100, 0, 0);
}
