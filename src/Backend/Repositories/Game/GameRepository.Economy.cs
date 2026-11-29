using Entities.Models;
using Microsoft.EntityFrameworkCore;
using PickleVerse.Progression;

namespace Repositories.Game;

public sealed partial class GameRepository
{
    /// <summary>
    /// Seed missing balances and default paddle ownership, then read the player's balances, owned items, and
    /// equipped paddle.
    /// </summary>
    public async Task<OnlineInventory> Inventory(Guid player)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO playercurrencies(playerid,currencyid,amount)
            SELECT {player},currencyid,0 FROM currencies WHERE currencyname IN ('TOKENPAD','ELITE TOKEN') ON CONFLICT DO NOTHING
            """);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO playercosmetics(playerid,cosmeticid,equipped)
            SELECT {player},cosmeticid,NOT EXISTS(SELECT 1 FROM playercosmetics WHERE playerid={player} AND equipped)
            FROM cosmetics WHERE itemcode='paddle.default' ON CONFLICT DO NOTHING
            """);
        var balances = await db.Playercurrencies.AsNoTracking().Where(p => p.Playerid == player)
            .Select(p => new { Name = p.Currency.Currencyname, p.Amount }).ToListAsync();
        var items = await db.Playercosmetics.AsNoTracking().Where(p => p.Playerid == player).OrderBy(p => p.Cosmeticid)
            .Select(p => new { Code = p.Cosmetic.Itemcode, p.Equipped }).ToListAsync();
        return new OnlineInventory
        {
            tokenpad = balances.SingleOrDefault(b => b.Name == "TOKENPAD")?.Amount ?? 0,
            elite = balances.SingleOrDefault(b => b.Name == "ELITE TOKEN")?.Amount ?? 0,
            owned = items.Select(i => i.Code).ToList(),
            equippedPaddle = items.FirstOrDefault(i => i.Equipped)?.Code ?? "paddle.default"
        };
    }

    /// <summary>Update the currency balance and add a ledger entry when the amount changes.</summary>
    public async Task SaveBalance(Guid player, string currency, int amount, long before, string command, string reason)
    {
        var currencyId = await db.Currencies.Where(c => c.Currencyname == currency).Select(c => c.Currencyid).SingleAsync();
        await db.Playercurrencies.Where(p => p.Playerid == player && p.Currencyid == currencyId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Amount, amount));
        if (amount != before)
            db.CurrencyTransactions.Add(new CurrencyTransaction { PlayerId = player, CurrencyId = currencyId, CommandId = command,
                Delta = amount - before, BalanceAfter = amount, Reason = reason });
    }

    /// <summary>Contains the purchasable currency amount and matching cosmetic ID.</summary>
    public sealed record ShopPrice(int price, int id);
    /// <summary>Find the configured price and cosmetic ID for the requested item code and currency.</summary>
    public Task<ShopPrice?> Price(string code, string currency) =>
        (from price in db.CosmeticPrices
         join cosmetic in db.Cosmetics on price.CosmeticId equals cosmetic.Cosmeticid
         join unit in db.Currencies on price.CurrencyId equals unit.Currencyid
         where cosmetic.Itemcode == code && unit.Currencyname == currency
         select new ShopPrice(price.Price, cosmetic.Cosmeticid)).SingleOrDefaultAsync();
    /// <summary>Track ownership of the cosmetic for the specified player.</summary>
    public void AddCosmetic(Guid player, int cosmetic) => db.Playercosmetics.Add(new Playercosmetic { Playerid = player, Cosmeticid = cosmetic, Equipped = false });
    /// <summary>Clear the player's equipped items and equip the owned cosmetic matching the supplied code.</summary>
    public async Task Equip(Guid player, string code)
    {
        await db.Playercosmetics.Where(p => p.Playerid == player).ExecuteUpdateAsync(s => s.SetProperty(p => p.Equipped, false));
        await db.Playercosmetics.Where(p => p.Playerid == player && p.Cosmetic.Itemcode == code)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Equipped, true));
    }

    /// <summary>Contains a cosmetic's public code and associated currency.</summary>
    public sealed record CosmeticInfo(string code, string currency);
    /// <summary>Read the item code and default currency for the cosmetic ID.</summary>
    public Task<CosmeticInfo?> Cosmetic(int id) => db.Cosmetics.Where(c => c.Cosmeticid == id)
        .Select(c => new CosmeticInfo(c.Itemcode, c.Currency.Currencyname)).SingleOrDefaultAsync();
}
