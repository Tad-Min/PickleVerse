namespace Entities.DTOs;

public class LessonDto
{
    public int LessonId { get; set; }
    public string LessonName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "LOCKED"; // UNLOCKED, COMPLETED, LOCKED
    public List<DrillDto> Drills { get; set; } = new List<DrillDto>();
}

public class DrillDto
{
    public int DrillId { get; set; }
    public int TechniqueId { get; set; }
    public string TechniqueName { get; set; } = string.Empty;
    public string DrillName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Target { get; set; }
    public int BestScore { get; set; }
    public bool IsClaimedReward { get; set; }
}

public class SubmitDrillRequest
{
    public int LessonId { get; set; }
    public int DrillId { get; set; }
    public int Score { get; set; } // 1 - 3
    public int TotalAttempts { get; set; } = 1;
    public int TotalErrors { get; set; } = 0;
}

public class SubmitDrillResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ExpGained { get; set; }
    public bool LevelUp { get; set; }
    public int NewLevel { get; set; }
    public int NewExp { get; set; }
}
