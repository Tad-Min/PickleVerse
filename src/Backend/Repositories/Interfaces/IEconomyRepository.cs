using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.Models;
using Repositories.Base;

namespace Repositories.Interfaces
{
    public interface IEconomyRepository : IGenericRepository<Currency>
    {
        /// <summary>Read the currencies available in the game.</summary>
        Task<List<Currency>> GetAllCurrenciesAsync();
        /// <summary>Read the balances stored for the player across currencies.</summary>
        Task<List<Playercurrency>> GetPlayerCurrenciesAsync(Guid playerId);
        /// <summary>Read the player's balance for one currency.</summary>
        Task<Playercurrency?> GetPlayerCurrencyAsync(Guid playerId, int currencyId);
        /// <summary>Track a new balance for the player and currency.</summary>
        Task AddPlayerCurrencyAsync(Playercurrency pc);
        /// <summary>Update the player's stored currency balance.</summary>
        Task UpdatePlayerCurrencyAsync(Playercurrency pc);
        /// <summary>Read the cosmetics used in the shop listing.</summary>
        Task<List<Cosmetic>> GetShopCosmeticsAsync(string? type);
        /// <summary>Find a cosmetic by its database identifier.</summary>
        Task<Cosmetic?> GetCosmeticByIdAsync(int cosmeticId);
        /// <summary>Read the player's owned cosmetics and their equipped state.</summary>
        Task<List<Playercosmetic>> GetPlayerCosmeticsAsync(Guid playerId);
        /// <summary>Find the ownership record for the player and cosmetic.</summary>
        Task<Playercosmetic?> GetPlayerCosmeticAsync(Guid playerId, int cosmeticId);
        /// <summary>Track a cosmetic ownership record for the player.</summary>
        Task AddPlayerCosmeticAsync(Playercosmetic pc);
        /// <summary>Update a cosmetic ownership record or its equipped state.</summary>
        Task UpdatePlayerCosmeticAsync(Playercosmetic pc);
        /// <summary>Find a cosmetic by its public catalog code.</summary>
        Task<Cosmetic?> GetCosmeticByCodeAsync(string code);
        /// <summary>Track a new cosmetic definition for persistence.</summary>
        Task AddCosmeticAsync(Cosmetic item);
        /// <summary>Track the cosmetic definition for deletion.</summary>
        void RemoveCosmetic(Cosmetic item);
        /// <summary>Read the prices of the requested cosmetics by currency.</summary>
        Task<List<CosmeticPrice>> GetCosmeticPricesAsync();
        /// <summary>Replace the item's prices with the supplied prices by currency code.</summary>
        Task SetCosmeticPricesAsync(int cosmeticId, IReadOnlyDictionary<int, int> prices);
        /// <summary>Count owners by item ID.</summary>
        Task<Dictionary<int, int>> GetCosmeticOwnersAsync();
    }
}
