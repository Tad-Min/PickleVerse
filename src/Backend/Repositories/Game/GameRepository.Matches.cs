using System.Linq.Expressions;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using PickleVerse.Multiplayer;
using PickleVerse.Progression;

namespace Repositories.Game;

public sealed partial class GameRepository
{
    // Lớp truy cập EF Core cho vòng đời dữ liệu trận: đọc match/roster/history,
    // tạo record và cập nhật trạng thái/participant/score trong transaction do service mở.
    /// <summary>Read a single match that satisfies the predicate using the shared match query.</summary>
    public Task<Gamematch?> Match(Expression<Func<Gamematch, bool>> predicate) => MatchQueries.Query(db).SingleOrDefaultAsync(predicate);
    /// <summary>Track a new game match for persistence.</summary>
    public void AddMatch(Gamematch match) => db.Gamematches.Add(match);
    /// <summary>Track a new participant seat for the match.</summary>
    public void AddParticipant(Gamematchplayer participant) => db.Gamematchplayers.Add(participant);
    /// <summary>Read a player's completed match history within the requested limit.</summary>
    public Task<List<Gamematch>> MatchHistory(Guid player) => MatchQueries.Query(db)
        .Where(m => m.Status == MatchStatus.Finished && m.Gamematchplayers.Any(p => p.Playerid == player && p.Finalizedat != null))
        .OrderByDescending(m => m.Endedat).ThenByDescending(m => m.Sequence).Take(20).ToListAsync();
    /// <summary>Read match IDs which already contributed to player progression.</summary>
    public Task<List<Guid>> ProcessedMatches(Guid player) => db.Gamematchplayers.AsNoTracking()
        .Where(p => p.Playerid == player && p.Finalizedat != null && p.Match.Status == MatchStatus.Finished).Select(p => p.Matchid).ToListAsync();
    /// <summary>Read the days attributed to completed play for streak calculations.</summary>
    public Task<List<DateTime>> PlayedDays(Guid player, DateTime enabled) => db.Gamematchplayers.AsNoTracking()
        .Where(p => p.Playerid == player && p.Finalizedat != null && p.Match.Status == MatchStatus.Finished
            && (p.Outcome == "WIN" || p.Outcome == "LOSE") && !p.Localforfeit && p.Match.Endedat >= enabled)
        .Select(p => p.Match.Endedat!.Value.Date).Distinct().OrderBy(d => d).ToListAsync();
    /// <summary>Read the player's match whose result is still outstanding.</summary>
    public Task<Gamematch?> PendingMatch(Guid player)
    {
        bool systemBot = SystemBots.Contains(player);
        return MatchQueries.Query(db)
            .Where(m => m.Status == MatchStatus.Playing && (!systemBot || m.Kind != "MatchedDoubles")
                && m.Gamematchplayers.Any(p => p.Playerid == player && (m.Kind != "BotPractice" || p.Isreplaywriter)))
            .OrderByDescending(m => m.Createdat).ThenByDescending(m => m.Matchid).FirstOrDefaultAsync();
    }
    /// <summary>Find an online match that has yet to be completed for the player.</summary>
    public Task<Guid?> PendingOnline(Guid player) => db.Gamematches.AsNoTracking()
        .Where(m => m.Status == MatchStatus.Playing && m.Kind != "BotPractice" && m.Gamematchplayers.Any(p => p.Playerid == player))
        .OrderBy(m => m.Createdat).Select(m => (Guid?)m.Matchid).FirstOrDefaultAsync();
    /// <summary>Read the timestamp at which the match ended.</summary>
    public Task<bool> MatchEnded(Guid match) => db.Gamematches.AnyAsync(m => m.Matchid == match && (m.Status == MatchStatus.Finished || m.Status == MatchStatus.Cancelled));
    /// <summary>Find the player's online matches that are still in preparation.</summary>
    public Task<bool> WaitingOnline(Guid match) => db.Gamematches.AnyAsync(m => m.Matchid == match && m.Status == MatchStatus.Preparing);
    /// <summary>Find the player's online match in the playing state.</summary>
    public Task<bool> PlayingOnline(Guid match) => db.Gamematches.AnyAsync(m => m.Matchid == match && m.Status == MatchStatus.Playing);
    /// <summary>Read when the match record was created.</summary>
    public Task<DateTime> MatchCreated(Guid match) => db.Gamematches.Where(m => m.Matchid == match).Select(m => m.Createdat).SingleAsync();
    /// <summary>Check whether the player is currently involved in an online match.</summary>
    public Task<bool> InMatch(Guid player, DateTime readyAfter) => db.Gamematches.AnyAsync(m => (m.Status == MatchStatus.Playing || m.Status == MatchStatus.Preparing && m.Createdat >= readyAfter)
        && m.Gamematchplayers.Any(p => p.Playerid == player));
    /// <summary>Change an eligible preparation from pending to cancelled.</summary>
    public Task CancelPreparation(Guid match, DateTime now) => db.Gamematches.Where(m => m.Matchid == match && m.Status == MatchStatus.Preparing)
        .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MatchStatus.Cancelled).SetProperty(m => m.Updatedat, now));
    /// <summary>Update the online match status and its timestamps.</summary>
    public Task SaveOnline(Guid match, MatchStatus phase, DateTime? started, DateTime now) => db.Gamematches.Where(m => m.Matchid == match)
        .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, phase).SetProperty(m => m.Updatedat, now).SetProperty(m => m.Startedat, m => m.Startedat ?? started));
    /// <summary>Update the last-seen timestamp for the specified participant seats.</summary>
    public Task TouchParticipants(Guid match, Guid? player, DateTime now) => db.Gamematchplayers.Where(p => p.Matchid == match && (player == null || p.Playerid == player))
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.Lastseenat, now));
    /// <summary>Write the final outcome and per-seat statistics to a participant record.</summary>
    public Task<int> FinalizeParticipant(Guid match, Guid player, string outcome, bool forfeit, int returns, int serves, string reason, DateTime now) =>
        db.Gamematchplayers.Where(p => p.Matchid == match && p.Playerid == player && p.Finalizedat == null)
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.Outcome, outcome).SetProperty(p => p.Localforfeit, forfeit)
            .SetProperty(p => p.Finalizedat, now).SetProperty(p => p.Validreturns, returns).SetProperty(p => p.Validserves, serves)
            .SetProperty(p => p.Endreason, reason).SetProperty(p => p.Reportedat, p => p.Reportedat ?? now));
    /// <summary>Record the final status and completion time of the match.</summary>
    public async Task<int> FinalizeMatch(Guid match, DateTime now)
    {
        var sequence = await db.Database.SqlQueryRaw<long>("""SELECT nextval('gamematches_history_seq') AS "Value" """).SingleAsync();
        return await db.Gamematches.Where(m => m.Matchid == match && m.Status == MatchStatus.Playing)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MatchStatus.Finished).SetProperty(m => m.Endedat, now)
                .SetProperty(m => m.Updatedat, now).SetProperty(m => m.Sequence, m => m.Sequence ?? sequence));
    }
    /// <summary>Store the participant's reported result for later reconciliation.</summary>
    public Task SaveSubmittedResult(Guid match, Guid player, int returns, int serves, DateTime at) =>
        db.Gamematchplayers.Where(p => p.Matchid == match && p.Playerid == player && p.Finalizedat == null)
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.Validreturns, returns).SetProperty(p => p.Validserves, serves)
            .SetProperty(p => p.Reportedat, at).SetProperty(p => p.Lastseenat, at));
    /// <summary>Persist the match's game scores in canonical team order.</summary>
    public Task SaveScores(Guid match, IReadOnlyList<GameScore> scores) => MatchScoreStore.Save(db, match, scores);
    /// <summary>Record the player's rating change for an eligible match.</summary>
    public Task RecordRating(Guid player, Guid match, int before, int delta, int opponent, string policy) => db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO ratingledger(playerid,matchid,beforeelo,afterelo,opponentelo,delta,policyversion)
        VALUES({player},{match},{before},{before + delta},{opponent},{delta},{policy}) ON CONFLICT DO NOTHING
        """);
    /// <summary>Resolve the bot used for a practice match.</summary>
    public Task<Playerprofile?> PracticeBot(Guid[] bots) => db.Playerprofiles.AsNoTracking()
        .Where(p => bots.Contains(p.Userid) && p.User.Status == UserStatus.Active).OrderBy(p => EF.Functions.Random()).FirstOrDefaultAsync();
    /// <summary>Read active bots without a playing or recent pending ranked singles match in randomized order.</summary>
    public Task<List<Guid>> AvailableBots(Guid[] bots, DateTime cutoff) => db.Playerprofiles.Where(p => bots.Contains(p.Userid) && p.User.Status == UserStatus.Active
        && !p.Gamematchplayers.Any(gp => gp.Match.Kind == "RankedSingles" && (gp.Match.Status == MatchStatus.Playing || gp.Match.Status == MatchStatus.Preparing && gp.Match.Createdat > cutoff)))
        .OrderBy(p => EF.Functions.Random()).Select(p => p.Userid).ToListAsync();
    /// <summary>Project bot profiles into room members with a default team and bot flag.</summary>
    static IQueryable<RoomMember> BotRoster(IQueryable<Playerprofile> profiles) => profiles.Select(p => new RoomMember
    {
        id = p.Userid.ToString("N"), name = p.Playername, gender = p.Ismale ? "Male" : "Female",
        bot = true, team = 1, group = p.Userid.ToString("N")
    });
    /// <summary>Read the roster details for a specific bot.</summary>
    public Task<RoomMember?> BotMember(Guid bot) => BotRoster(db.Playerprofiles.AsNoTracking()
        .Where(p => p.Userid == bot && p.User.Status == UserStatus.Active)).SingleOrDefaultAsync();
    /// <summary>Select up to the requested number of eligible active bot profiles at random and build their roster entries.</summary>
    public Task<List<RoomMember>> BotMembers(Guid[] bots, int count) => BotRoster(db.Playerprofiles.AsNoTracking()
        .Where(p => bots.Contains(p.Userid) && p.User.Status == UserStatus.Active).OrderBy(p => EF.Functions.Random()).Take(count)).ToListAsync();

    /// <summary>Contains a match's start time, state, and writer flag for replay authorization.</summary>
    public sealed record ReplayAccess(DateTime started, MatchStatus Status, bool writer);
    /// <summary>Read the participant's writer flag and the match status and start time used to authorize replay uploads.</summary>
    public Task<ReplayAccess?> ReplayWriter(Guid player, Guid match) => db.Gamematches.AsNoTracking()
        .Where(m => m.Matchid == match && m.Gamematchplayers.Any(p => p.Playerid == player))
        .Select(m => new ReplayAccess(m.Startedat ?? m.Createdat, m.Status, m.Gamematchplayers.Any(p => p.Playerid == player && p.Isreplaywriter))).SingleOrDefaultAsync();
    /// <summary>Read up to twenty recently finished match IDs visible to the requesting player or administrator.</summary>
    public Task<List<Guid>> ReplayMatches(Guid player, bool admin) => db.Gamematches.AsNoTracking()
        .Where(m => m.Status == MatchStatus.Finished && m.Endedat != null && (admin || m.Gamematchplayers.Any(p => p.Playerid == player && p.Finalizedat != null)))
        .OrderByDescending(m => m.Endedat).ThenByDescending(m => m.Sequence).Take(20).Select(m => m.Matchid).ToListAsync();
    /// <summary>
    /// Read the indexed manifest key for a visible finished match, using the supplied canonical key when no
    /// index exists.
    /// </summary>
    public Task<string?> ReplayKey(Guid player, Guid match, bool admin, string canonical) => db.Gamematches.AsNoTracking()
        .Where(m => m.Matchid == match && m.Status == MatchStatus.Finished && m.Endedat != null && (admin || m.Gamematchplayers.Any(p => p.Playerid == player && p.Finalizedat != null)))
        .Select(m => m.Matchhistoryreplay == null ? canonical : m.Matchhistoryreplay.Objectkey).SingleOrDefaultAsync();
    /// <summary>Read the participant seats used to check replay authorization.</summary>
    public async Task<List<(Guid id, int team)>> ReplaySeats(Guid match) => (await db.Gamematchplayers.AsNoTracking()
        .Where(p => p.Matchid == match).Select(p => new { p.Playerid, p.Team }).ToListAsync()).Select(p => (p.Playerid, (int)p.Team)).ToList();
    /// <summary>Record the link from the match to its replay manifest.</summary>
    public Task IndexReplay(Guid match, string key) => db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO matchhistoryreplay(matchid,objectkey)
        SELECT matchid,{key} FROM gamematches WHERE matchid={match} AND status='FINISHED' AND endedat IS NOT NULL
        ON CONFLICT(matchid) DO UPDATE SET objectkey=EXCLUDED.objectkey
        """);
}
