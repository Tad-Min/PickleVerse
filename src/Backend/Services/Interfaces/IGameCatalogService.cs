using Entities.Game;
using PickleVerse.Progression;
using PickleVerse.Multiplayer;
using PickleVerse.Replays;
namespace Services.Interfaces;

public interface IGameCatalogService
{
    /// <summary>Load published content and validated gameplay settings for the current game catalog.</summary>
    Task<GameCatalog> Load();
}
