using Entities.Game;
using PickleVerse.Progression;
using PickleVerse.Multiplayer;
using PickleVerse.Replays;
namespace Services.Interfaces;

public interface IOnlineSocialService
{
    /// <summary>Read the requested social view with pagination and optional search.</summary>
    Task<OnlineSocialPage> Read(Guid self, string view, string? query, int offset);
    /// <summary>Apply a social action and return the updated social state.</summary>
    Task Act(Guid self, SocialActionRequest input);
}
