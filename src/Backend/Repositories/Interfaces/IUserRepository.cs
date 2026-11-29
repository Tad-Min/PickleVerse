using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.Base;

namespace Repositories.Interfaces
{
    public interface IUserRepository : IGenericRepository<User>
    {
        /// <summary>Find an account by its email address.</summary>
        Task<User?> GetByEmailAsync(string email);
        /// <summary>Find an account and load its role and player profile.</summary>
        Task<User?> GetByIdWithRoleAndProfileAsync(Guid userId);
        /// <summary>Read a page of user accounts and their associated role and profile data.</summary>
        Task<List<User>> GetPagedUsersAsync(string? search, UserStatus? status, int page, int pageSize);
        /// <summary>Count accounts that match the supplied search and status filters.</summary>
        Task<int> GetTotalUsersCountAsync(string? search, UserStatus? status);
        /// <summary>Find a stored refresh token record by its lookup value.</summary>
        Task<Refreshtoken?> GetRefreshTokenAsync(string tokenHash);
        /// <summary>Track a new refresh token record for persistence.</summary>
        Task AddRefreshTokenAsync(Refreshtoken token);
        /// <summary>Mark the specified refresh token as revoked.</summary>
        Task RevokeRefreshTokenAsync(Refreshtoken token);
        /// <summary>Find a role by its configured name.</summary>
        Task<Role?> GetRoleByNameAsync(string roleName);
        /// <summary>Find a role by its primary key.</summary>
        Task<Role?> GetRoleByIdAsync(int roleId);
        /// <summary>Read the configured account roles.</summary>
        Task<List<Role>> GetAllRolesAsync();
        /// <summary>Assign the requested role to the target account.</summary>
        Task AssignRoleAsync(Guid userId, int roleId);
        /// <summary>Track a new email verification record.</summary>
        Task AddVerificationEmailAsync(Verificationemail ve);
        /// <summary>Find the most recent email verification record for the account.</summary>
        Task<Verificationemail?> GetLatestVerificationEmailAsync(Guid userId);
        /// <summary>Lock the account row so concurrent account changes are serialized.</summary>
        Task LockUserAsync(Guid userId);
        /// <summary>Read the account's current password reset challenge.</summary>
        Task<Passwordresetchallenge?> GetPasswordResetAsync(Guid userId);
        /// <summary>Store or update the account's password reset challenge.</summary>
        Task SavePasswordResetAsync(Passwordresetchallenge challenge);
        /// <summary>Revoke the active refresh tokens that belong to the account.</summary>
        Task RevokeAllRefreshTokensAsync(Guid userId);
        /// <summary>Check the authentication version of the account against the current stored value.</summary>
        Task<bool> IsAuthVersionValidAsync(Guid userId, int version);
    }
}
