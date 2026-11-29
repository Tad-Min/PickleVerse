using Entities.Game;
using PickleVerse.Progression;

namespace Services.Interfaces;

public interface IOnlineGameService
{
    /// <summary>Reconcile any pending online match and read a fresh gameplay snapshot.</summary>
    Task<GameSnapshot> Read(Guid id);
    /// <summary>Record the player's experience choice and apply its onboarding progression effects.</summary>
    Task<GameSnapshot> Onboarding(Guid id, OnboardingRequest request);
    /// <summary>Claim an eligible reward using an idempotent game command.</summary>
    Task<GameSnapshot> Claim(Guid id, GameCommand request);
    /// <summary>Record tutorial completion, skipping, or checkpoint progress.</summary>
    Task<GameSnapshot> Tutorial(Guid id, TutorialUpdateRequest request);
    /// <summary>Validate ownership and funds, then purchase the requested cosmetic.</summary>
    Task<GameSnapshot> Purchase(Guid id, GameCommand request);
    /// <summary>Equip the requested cosmetic after verifying ownership.</summary>
    Task<GameSnapshot> Equip(Guid id, GameCommand request);
    /// <summary>Resolve the old numeric reward identifier and submit a standard claim command.</summary>
    Task<GameSnapshot> LegacyClaim(Guid id, int definition, bool achievement, string requestId);
    /// <summary>Resolve the old numeric cosmetic identifier and submit the requested purchase or equip command.</summary>
    Task<GameSnapshot> LegacyCosmetic(Guid id, int cosmetic, bool purchase, bool equip, string requestId);
}
