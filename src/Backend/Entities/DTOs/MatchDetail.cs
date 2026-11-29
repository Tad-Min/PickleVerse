namespace Entities.DTOs;

/// <summary>Contains the completed match outcome, game scores, participant information, and Elo delta visible to the caller.</summary>
public sealed record MatchDetail(Guid MatchId, string Kind, int Mode, DateTime EndedAt, int? EloDelta,
    int TeamAWins, int TeamBWins, string Reason, IReadOnlyList<MatchDetailGame> Games, IReadOnlyList<MatchDetailPlayer> Players);
/// <summary>Contains the canonical team scores, completion flag, and optional starting side for one game.</summary>
public sealed record MatchDetailGame(int GameNumber, int TeamAScore, int TeamBScore, bool Completed, int? TeamAStartSide);
/// <summary>Contains a participant's display details, report eligibility, and per-game analysis status.</summary>
public sealed record MatchDetailPlayer(Guid PlayerId, string Name, int Team, bool CanReport,
    string AnalysisState, IReadOnlyList<MatchGameTags> Games);
/// <summary>Groups aggregated technique error metrics for a game by its game number.</summary>
public sealed record MatchGameTags(int GameNumber, IReadOnlyList<MatchTag> Metrics);
/// <summary>Contains the technique, error code, and observed error and opportunity counts.</summary>
public sealed record MatchTag(string Technique, string Code, int Errors, int Opportunities);
