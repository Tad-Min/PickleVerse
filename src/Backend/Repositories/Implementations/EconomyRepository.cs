using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using Repositories.Base;
using Repositories.Context;
using Repositories.Interfaces;

namespace Repositories.Implementations
{
    public class EconomyRepository : GenericRepository<Currency>, IEconomyRepository
    {
        /// <summary>Uses the supplied context to access balances, cosmetics, and shop prices.</summary>
        public EconomyRepository(PickleVerseContext context) : base(context)
        {
        }

        /// <summary>Read the currencies available in the game.</summary>
        public async Task<List<Currency>> GetAllCurrenciesAsync()
        {
            return await _context.Currencies.ToListAsync();
        }

        /// <summary>Read the balances stored for the player across currencies.</summary>
        public async Task<List<Playercurrency>> GetPlayerCurrenciesAsync(Guid playerId)
        {
            return await _context.Playercurrencies
                .Where(pc => pc.Playerid == playerId)
                .ToListAsync();
        }

        /// <summary>Read the player's balance for one currency.</summary>
        public async Task<Playercurrency?> GetPlayerCurrencyAsync(Guid playerId, int currencyId)
        {
            return await _context.Playercurrencies
                .FirstOrDefaultAsync(pc => pc.Playerid == playerId && pc.Currencyid == currencyId);
        }

        /// <summary>Track a new balance for the player and currency.</summary>
        public async Task AddPlayerCurrencyAsync(Playercurrency pc)
        {
            await _context.Playercurrencies.AddAsync(pc);
        }

        /// <summary>Update the player's stored currency balance.</summary>
        public Task UpdatePlayerCurrencyAsync(Playercurrency pc)
        {
            _context.Playercurrencies.Update(pc);
            return Task.CompletedTask;
        }

        /// <summary>Read the cosmetics used in the shop listing.</summary>
        public async Task<List<Cosmetic>> GetShopCosmeticsAsync(string? type)
        {
            var query = _context.Cosmetics
                .Include(c => c.Currency)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(type))
            {
                var normType = type.ToLower();
                query = query.Where(c => c.Type.ToLower() == normType);
            }

            return await query.ToListAsync();
        }

        /// <summary>Find a cosmetic by its database identifier.</summary>
        public async Task<Cosmetic?> GetCosmeticByIdAsync(int cosmeticId)
        {
            return await _context.Cosmetics
                .Include(c => c.Currency)
                .FirstOrDefaultAsync(c => c.Cosmeticid == cosmeticId);
        }

        /// <summary>Read the player's owned cosmetics and their equipped state.</summary>
        public async Task<List<Playercosmetic>> GetPlayerCosmeticsAsync(Guid playerId)
        {
            return await _context.Playercosmetics
                .Include(pc => pc.Cosmetic)
                .Where(pc => pc.Playerid == playerId)
                .ToListAsync();
        }

        /// <summary>Find the ownership record for the player and cosmetic.</summary>
        public async Task<Playercosmetic?> GetPlayerCosmeticAsync(Guid playerId, int cosmeticId)
        {
            return await _context.Playercosmetics
                .Include(pc => pc.Cosmetic)
                .FirstOrDefaultAsync(pc => pc.Playerid == playerId && pc.Cosmeticid == cosmeticId);
        }

        /// <summary>Track a cosmetic ownership record for the player.</summary>
        public async Task AddPlayerCosmeticAsync(Playercosmetic pc)
        {
            await _context.Playercosmetics.AddAsync(pc);
        }

        /// <summary>Update a cosmetic ownership record or its equipped state.</summary>
        public Task UpdatePlayerCosmeticAsync(Playercosmetic pc)
        {
            _context.Playercosmetics.Update(pc);
            return Task.CompletedTask;
        }

        /// <summary>Find a cosmetic by its public catalog code.</summary>
        public Task<Cosmetic?> GetCosmeticByCodeAsync(string code)
        {
            return _context.Cosmetics.FirstOrDefaultAsync(c => c.Itemcode == code);
        }

        /// <summary>Track a new cosmetic definition for persistence.</summary>
        public async Task AddCosmeticAsync(Cosmetic item)
        {
            await _context.Cosmetics.AddAsync(item);
        }

        /// <summary>Track the cosmetic definition for deletion.</summary>
        public void RemoveCosmetic(Cosmetic item)
        {
            _context.Cosmetics.Remove(item);
        }

        /// <summary>Read the prices of the requested cosmetics by currency.</summary>
        public Task<List<CosmeticPrice>> GetCosmeticPricesAsync()
        {
            return _context.CosmeticPrices.AsNoTracking().ToListAsync();
        }

        /// <summary>Synchronize the item's stored prices with the supplied currency prices.</summary>
        public async Task SetCosmeticPricesAsync(int cosmeticId, IReadOnlyDictionary<int, int> prices)
        {
            var current = await _context.CosmeticPrices.Where(p => p.CosmeticId == cosmeticId).ToListAsync();
            _context.CosmeticPrices.RemoveRange(current.Where(p => !prices.ContainsKey(p.CurrencyId)));
            foreach (var (currency, price) in prices)
            {
                var row = current.FirstOrDefault(p => p.CurrencyId == currency);
                if (row != null)
                    row.Price = price;
                else
                    await _context.CosmeticPrices.AddAsync(new CosmeticPrice { CosmeticId = cosmeticId, CurrencyId = currency, Price = price });
            }
        }

        /// <summary>Count the owners of each cosmetic with at least one ownership record.</summary>
        public Task<Dictionary<int, int>> GetCosmeticOwnersAsync()
        {
            return _context.Playercosmetics.GroupBy(p => p.Cosmeticid).Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.Key, g => g.Count);
        }
    }
}
