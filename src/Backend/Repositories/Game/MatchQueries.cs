using Entities.Models;
using Microsoft.EntityFrameworkCore;
using Repositories.Context;
namespace Repositories.Game;
public static class MatchQueries
{
    // Dùng chung một truy vấn EF không tracking để service nhận match cùng roster,
    // cosmetic đang trang bị, score và ledger mà không phát sinh truy vấn con lặp lại.
    /// <summary>Build the untracked split query for matches, participants, equipped cosmetics, game scores, and rating changes.</summary>
    public static IQueryable<Gamematch> Query(PickleVerseContext db) => db.Gamematches.AsNoTracking()
        .Include(m => m.Gamematchplayers).ThenInclude(p => p.Player)
            .ThenInclude(p => p.Playercosmetics.Where(c => c.Equipped)).ThenInclude(c => c.Cosmetic)
        .Include(m => m.Matchscores).Include(m => m.Ratingledgers).AsSplitQuery();

}
