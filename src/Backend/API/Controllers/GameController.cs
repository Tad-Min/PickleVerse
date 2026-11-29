using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes the game catalog, player snapshot, rewards, purchases, and tutorial state.</summary>
[ApiController]
[Authorize]
[Route("api/Game")]
public sealed class GameController(IOnlineGameService game, IGameCatalogService catalogs) : ControllerBase
{
    Guid Player => User.GetPlayerId();
    /// <summary>Save the requested onboarding progress and return the player's updated game state.</summary>
    [HttpPost("onboarding")] public Task<GameSnapshot> Onboarding(OnboardingRequest request) => game.Onboarding(Player, request);
    /// <summary>Return the current game catalog and its progression rules.</summary>
    [HttpGet("catalog")]
    public Task<GameCatalog> Catalog() => catalogs.Load();
    /// <summary>Return the signed-in player's current game state.</summary>
    [HttpGet("state")]
    public Task<GameSnapshot> State() => game.Read(Player);
    /// <summary>Claim the requested progression reward and return the player's updated game state.</summary>
    [HttpPost("claim")]
    public Task<GameSnapshot> Claim(GameCommand request) => game.Claim(Player, request);
    /// <summary>Purchase the requested cosmetic and return the player's updated game state.</summary>
    [HttpPost("purchase")]
    public Task<GameSnapshot> Purchase(GameCommand request) => game.Purchase(Player, request);
    /// <summary>Equip the requested cosmetic and return the player's updated game state.</summary>
    [HttpPost("equip")]
    public Task<GameSnapshot> Equip(GameCommand request) => game.Equip(Player, request);
    /// <summary>Record the player's tutorial status or checkpoint and return updated game state.</summary>
    [HttpPost("tutorial")]
    public Task<GameSnapshot> Tutorial(TutorialUpdateRequest request) => game.Tutorial(Player, request);
}
