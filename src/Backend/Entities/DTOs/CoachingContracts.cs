namespace Entities.DTOs;

public class MasteryDto
{
    public int TechniqueId { get; set; }
    public string TechniqueName { get; set; } = string.Empty;
    public int MasteryScore { get; set; } // % 0 - 100
    public int TotalAttempts { get; set; }
    public int TotalErrors { get; set; }
}

public class RecommendationResponse
{
    public string WeakestTechniqueName { get; set; } = string.Empty;
    public int CurrentMasteryScore { get; set; }
    public string CoachMessage { get; set; } = string.Empty;
    public List<DrillDto> RecommendedDrills { get; set; } = new List<DrillDto>();
}

public class LogTechniqueErrorRequest
{
    public int TechniqueId { get; set; }
    public Guid? MatchId { get; set; }
    public int? LessonId { get; set; }
    public string ErrorType { get; set; } = string.Empty;
    public string CoachingTip { get; set; } = string.Empty;
}
