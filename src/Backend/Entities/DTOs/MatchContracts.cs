using Entities.Enums;

namespace Entities.DTOs;

public class FinishMatchRequest
{
    public string MatchType { get; set; } = "1Vs1";
    public int TeamAScore { get; set; }
    public int TeamBScore { get; set; }
    public int DurationSeconds { get; set; }
    public string ReplayUrl { get; set; } = string.Empty;
    public List<PlayerMatchItem> Players { get; set; } = new List<PlayerMatchItem>();
}

public class PlayerMatchItem
{
    public Guid PlayerId { get; set; }
    public bool IsTeamA { get; set; }
}

public class MatchItemDto
{
    public Guid MatchId { get; set; }
    public string MatchType { get; set; } = string.Empty;
    public int TeamAScore { get; set; }
    public int TeamBScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsWinner { get; set; }
    public int ReceivedElo { get; set; }
    public string? ReplayUrl { get; set; }
}

public class SaveReplayRequest
{
    public Guid MatchId { get; set; }
    public string ReplayData { get; set; } = string.Empty; // JSON or telemetry stream
}

public class MatchReplayResponse
{
    public Guid MatchId { get; set; }
    public string ReplayUrl { get; set; } = string.Empty;
    public string? ReplayContent { get; set; }
}
