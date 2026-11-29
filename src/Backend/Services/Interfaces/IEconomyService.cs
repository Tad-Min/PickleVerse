using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entities.DTOs;

namespace Services.Interfaces
{
    public interface IEconomyService
    {
        /// <summary>Read the player's balances by currency.</summary>
        Task<List<CurrencyDto>> GetCurrenciesBalanceAsync(Guid playerId);
        /// <summary>Read the shop items and prices needed to render the requested catalog.</summary>
        Task<List<CosmeticShopItemDto>> GetShopItemsAsync(Guid playerId, string? type);
        /// <summary>Purchase a shop item using the chosen currency after checking its price and the available balance.</summary>
        Task<(bool Success, string Message)> BuyCosmeticAsync(Guid playerId, int cosmeticId);
        /// <summary>Read the player's owned cosmetics and equipped item.</summary>
        Task<List<PlayerCosmeticDto>> GetMyCosmeticsAsync(Guid playerId);
        /// <summary>Equip an owned cosmetic for the player.</summary>
        Task<(bool Success, string Message)> EquipCosmeticAsync(Guid playerId, int cosmeticId, bool equip);
    }
}
