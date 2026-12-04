using Entities.Enums;

namespace Entities.Models;

public sealed class EmailChallenge
{
    public Guid UserId { get; set; }
    public EmailChallengePurpose Purpose { get; set; }
    public Guid ChallengeId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int FailedAttempts { get; set; }
    public bool Consumed { get; set; }
}
