using Repositories.UnitOfWork;
using Entities.DTOs;
using Services.Implementations;
using Services.Interfaces;

namespace Services.Implementations;

// Retain existing HTTP contracts while sharing the locked mutations used by the online menu.
/// <summary>Routes friend requests and player blocks through the shared social rules and data.</summary>
public sealed class FriendService(IUnitOfWork unitOfWork, IOnlineSocialService online) : IFriendService
{
    /// <summary>Create a friend request from the sender to an eligible recipient.</summary>
    public async Task<bool> SendFriendRequestAsync(Guid senderId, Guid receiverId)
    {
        await online.Act(senderId, new SocialActionRequest { PlayerId = receiverId, Action = "request" });
        return true;
    }
    /// <summary>Accept or decline a pending friend request and establish the friendship when accepted.</summary>
    public async Task<bool> RespondFriendRequestAsync(Guid receiverId, RespondFriendRequestDto request)
    {
        var sender = await unitOfWork.Game.FriendRequestSender(receiverId, request.RequestId);
        if (!sender.HasValue)
            return false;
        await online.Act(receiverId, new SocialActionRequest { PlayerId = sender.Value, RequestId = request.RequestId, Action = request.Accept ? "accept" : "decline" });
        return true;
    }
    /// <summary>Remove the friendship between the current player and the specified account.</summary>
    public async Task<bool> UnfriendAsync(Guid userId, Guid friendId)
    {
        await online.Act(userId, new SocialActionRequest { PlayerId = friendId, Action = "remove" });
        return true;
    }
    /// <summary>Block interactions with the selected account and update related friend state.</summary>
    public async Task<bool> BlockUserAsync(Guid userId, Guid blockedUserId)
    {
        await online.Act(userId, new SocialActionRequest { PlayerId = blockedUserId, Action = "block" });
        return true;
    }
    /// <summary>Read the current player's friends and their profile details.</summary>
    public async Task<List<FriendDto>> GetFriendsListAsync(Guid userId)
    {
        var friendships = await unitOfWork.Friends.GetFriendshipsAsync(userId);
        var result = new List<FriendDto>();
        foreach (var friendship in friendships)
        {
            var id = friendship.Userid1 == userId ? friendship.Userid2 : friendship.Userid1;
            var p = await unitOfWork.Profiles.GetByUserIdAsync(id);
            if (p != null)
                result.Add(new FriendDto { FriendId = p.Userid, PlayerName = p.Playername, Avatar = p.Avatar, Level = p.Level, Elo = p.Elo });
        }
        return result;
    }
}
