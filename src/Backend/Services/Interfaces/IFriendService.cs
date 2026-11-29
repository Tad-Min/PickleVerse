using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.DTOs;

namespace Services.Interfaces
{
    public interface IFriendService
    {
        /// <summary>Create a friend request from the sender to an eligible recipient.</summary>
        Task<bool> SendFriendRequestAsync(Guid senderId, Guid receiverId);
        /// <summary>Accept or decline a pending friend request and establish the friendship when accepted.</summary>
        Task<bool> RespondFriendRequestAsync(Guid receiverId, RespondFriendRequestDto request);
        /// <summary>Read the current player's friends and their profile details.</summary>
        Task<List<FriendDto>> GetFriendsListAsync(Guid userId);
        /// <summary>Block interactions with the selected account and update related friend state.</summary>
        Task<bool> BlockUserAsync(Guid userId, Guid blockedUserId);
        /// <summary>Remove the friendship between the current player and the specified account.</summary>
        Task<bool> UnfriendAsync(Guid userId, Guid friendId);
    }
}
