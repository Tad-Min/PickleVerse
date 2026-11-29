using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.Base;

namespace Repositories.Interfaces
{
    public interface IFriendRepository : IGenericRepository<Friendship>
    {
        /// <summary>Check whether a block affects interactions between two accounts.</summary>
        Task<bool> IsBlockedAsync(Guid userA, Guid userB);
        /// <summary>Check whether the two accounts have an active friendship.</summary>
        Task<bool> AreFriendsAsync(Guid user1, Guid user2);
        /// <summary>Find the friendship row for the specified pair.</summary>
        Task<Friendship?> GetFriendshipAsync(Guid user1, Guid user2);
        /// <summary>Read the existing friendships of the specified player.</summary>
        Task<List<Friendship>> GetFriendshipsAsync(Guid userId);
        /// <summary>Store the relationship between two friends.</summary>
        Task AddFriendshipAsync(Friendship friendship);
        /// <summary>Remove the friendship between the specified accounts.</summary>
        Task RemoveFriendshipAsync(Friendship friendship);
        /// <summary>Find the friend request by its identifier.</summary>
        Task<Friendrequest?> GetFriendRequestAsync(int requestId, Guid receiverId);
        /// <summary>Find a pending request between the sender and recipient.</summary>
        Task<Friendrequest?> GetPendingFriendRequestAsync(Guid senderId, Guid receiverId);
        /// <summary>Track a newly issued friend request.</summary>
        Task AddFriendRequestAsync(Friendrequest request);
        /// <summary>Update an existing friend request and its status.</summary>
        Task UpdateFriendRequestAsync(Friendrequest request);
        /// <summary>Check whether the specified player has blocked the target account.</summary>
        Task<bool> IsUserBlockedAsync(Guid userId, Guid blockedUserId);
        /// <summary>Track a new user block.</summary>
        Task AddBlockedUserAsync(Blockeduser blockedUser);
    }
}
