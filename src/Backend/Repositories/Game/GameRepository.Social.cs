using Entities.Models;
using Microsoft.EntityFrameworkCore;
using PickleVerse.Multiplayer;

namespace Repositories.Game;

public sealed partial class GameRepository
{
    IQueryable<Playerprofile> VerifiedPlayers => db.Playerprofiles.AsNoTracking().Where(p => p.User.Status == UserStatus.Active
        && p.User.Verificationemails.OrderByDescending(v => v.Createdat).ThenByDescending(v => v.Verificationemailid)
            .Select(v => v.Isverified).FirstOrDefault());
    /// <summary>Read Elo for active players with a verified email, ordered by descending rating and player ID.</summary>
    public async Task<List<(Guid id, int elo)>> LeaderboardScores() => (await VerifiedPlayers.OrderByDescending(p => p.Elo).ThenBy(p => p.Userid)
        .Select(p => new { p.Userid, p.Elo }).ToListAsync()).Select(p => (p.Userid, p.Elo)).ToList();
    /// <summary>Build a filtered player directory or leaderboard page with relationship details and optionally cached ranks.</summary>
    public async Task<OnlineSocialPage> SocialPage(Guid self, string view, string query, int offset, Repositories.Caching.LeaderboardCache? cache = null)
    {
        if (view == "blocked")
        {
            var rows = from block in db.Blockedusers.AsNoTracking()
                       join profile in db.Playerprofiles.AsNoTracking() on block.Blockeduserid equals profile.Userid
                       where block.Userid == self && (profile.Playername.ToLower().Contains(query.ToLower()) || profile.Userid.ToString().Replace("-", "").Contains(query.Replace("-", "").ToLower()))
                       orderby block.Createdat descending, profile.Userid
                       select new OnlineSocialPlayer { Id = profile.Userid, Name = profile.Playername,
                           Elo = profile.Elo, Avatar = profile.Avatar, Level = profile.Level, Relationship = "blocked" };
            int total = await rows.CountAsync();
            return new() { Players = await rows.Skip(offset).Take(50).ToListAsync(), Total = total,
                Offset = offset, HasMore = offset + 50 < total };
        }
        await using var tx = await BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        var players = await VerifiedPlayers.OrderByDescending(p => p.Elo).ThenBy(p => p.Userid)
            .Select(p => new OnlineSocialPlayer { Id = p.Userid, Name = p.Playername, Elo = p.Elo, Avatar = p.Avatar, Level = p.Level }).ToListAsync();
        for (int i = 0; i < players.Count; i++) players[i].Position = i + 1;
        var friends = await db.Friendships.AsNoTracking().Where(f => f.Userid1 == self || f.Userid2 == self)
            .Select(f => f.Userid1 == self ? f.Userid2 : f.Userid1).ToListAsync();
        var blocked = await db.Blockedusers.Where(b => b.Userid == self || b.Blockeduserid == self)
            .Select(b => b.Userid == self ? b.Blockeduserid : b.Userid).ToListAsync();
        var requests = await db.Friendrequests.AsNoTracking().Where(r => r.Status == FriendRequestStatus.Pending && (r.Senderid == self || r.Receiverid == self))
            .OrderByDescending(r => r.Createdat).ThenByDescending(r => r.Requestid).ToListAsync();
        var visible = players.Where(p => !blocked.Contains(p.Id)).ToList();
        foreach (var p in visible)
        {
            var request = requests.FirstOrDefault(r => r.Senderid == p.Id || r.Receiverid == p.Id);
            p.RequestId = request?.Requestid ?? 0;
            p.Relationship = p.Id == self ? "self" : friends.Contains(p.Id) ? "friend" : request == null ? "none" : request.Senderid == self ? "outgoing" : "incoming";
        }
        int myPosition = players.FirstOrDefault(p => p.Id == self)?.Position ?? 0;
        int playerCount = players.Count;
        int friendCount = visible.Count(p => p.Relationship == "friend");
        if (cache != null)
        {
            var key = await cache.Snapshot(this);
            var ranks = await cache.Ranks(key, visible.Select(p => p.Id).ToArray());
            var positions = ranks.ToDictionary(r => r.id, r => r.position);
            visible = visible.Where(p => positions.ContainsKey(p.Id)).ToList();
            foreach (var p in visible) p.Position = positions[p.Id];
            myPosition = await cache.Rank(key, self);
            playerCount = await cache.Count(key);
        }
        var filtered = visible.Where(p => (view != "friends" || p.Relationship is "friend" or "incoming" or "outgoing")
            && (view == "leaderboard" || p.Id != self)
            && (p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || p.Id.ToString("N").Contains(query.Replace("-", ""), StringComparison.OrdinalIgnoreCase)))
            .OrderBy(p => p.Position).ToList();
        var selected = filtered.Skip(offset).Take(50).ToList();
        await tx.CommitAsync();
        return new OnlineSocialPage { Players = selected, Total = filtered.Count, MyPosition = myPosition, PlayerCount = playerCount,
            FriendCount = friendCount, Offset = offset, HasMore = offset + selected.Count < filtered.Count };
    }
    /// <summary>Lock the player rows in stable order before changing shared social state.</summary>
    public async Task<int> LockPlayers(Guid a, Guid b) => (await db.Playerprofiles
        .FromSqlInterpolated($"SELECT * FROM playerprofiles WHERE userid IN ({a},{b}) ORDER BY userid FOR UPDATE")
        .AsNoTracking().ToListAsync()).Count;
    /// <summary>Check whether a block affects interactions between the two players.</summary>
    public Task<bool> Blocked(Guid a, Guid b) => db.Blockedusers.AnyAsync(x => x.Userid == a && x.Blockeduserid == b || x.Userid == b && x.Blockeduserid == a);
    /// <summary>Check whether the two player IDs are linked by a friendship in either order.</summary>
    public Task<bool> Friends(Guid a, Guid b) => db.Friendships.AnyAsync(f => f.Userid1 == a && f.Userid2 == b || f.Userid1 == b && f.Userid2 == a);
    /// <summary>Check whether the account is active and has a verified email.</summary>
    public Task<bool> ActiveVerified(Guid player) => VerifiedPlayers.AnyAsync(p => p.Userid == player);
    /// <summary>Read the pending friend requests received by the player.</summary>
    public Task<int> PendingIncoming(Guid self, Guid target) => db.Friendrequests.Where(r => r.Senderid == target && r.Receiverid == self && r.Status == FriendRequestStatus.Pending)
        .Select(r => r.Requestid).FirstOrDefaultAsync();
    /// <summary>Read the sender UUID of the specified friend request.</summary>
    public Task<Guid?> FriendRequestSender(Guid receiver, int request) => db.Friendrequests.Where(r => r.Requestid == request && r.Receiverid == receiver)
        .Select(r => (Guid?)r.Senderid).SingleOrDefaultAsync();
    /// <summary>Create a friend request from the sender to an eligible recipient.</summary>
    public Task SendFriendRequest(Guid sender, Guid receiver) => db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO friendrequests(senderid,receiverid,status) VALUES({sender},{receiver},'PENDING')
        ON CONFLICT(senderid,receiverid) DO UPDATE SET requestid=nextval(pg_get_serial_sequence('friendrequests','requestid')),
            status='PENDING',createdat=CURRENT_TIMESTAMP,respondedat=NULL WHERE friendrequests.status<>'PENDING'
        """);
    /// <summary>Accept or decline a pending friend request and establish the friendship when accepted.</summary>
    public Task<int> RespondFriendRequest(Guid self, Guid target, int request, FriendRequestStatus status) => db.Friendrequests
        .Where(r => r.Requestid == request && r.Senderid == target && r.Receiverid == self && r.Status == FriendRequestStatus.Pending)
        .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, status).SetProperty(r => r.Respondedat, DateTime.UtcNow));
    /// <summary>Check whether the friend request has the supplied status.</summary>
    public Task<bool> FriendRequestHasStatus(Guid self, Guid target, int request, FriendRequestStatus status) => db.Friendrequests
        .AnyAsync(r => r.Requestid == request && r.Senderid == target && r.Receiverid == self && r.Status == status);
    /// <summary>Store the relationship between two friends.</summary>
    public Task AddFriendship(Guid a, Guid b) => db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO friendships(userid1,userid2) VALUES(LEAST({a},{b}),GREATEST({a},{b})) ON CONFLICT DO NOTHING
        """);
    /// <summary>Remove the friendship between the specified accounts.</summary>
    public Task RemoveFriendship(Guid a, Guid b) => db.Friendships.Where(f => f.Userid1 == a && f.Userid2 == b || f.Userid1 == b && f.Userid2 == a).ExecuteDeleteAsync();
    /// <summary>Decline pending friend requests between the two players.</summary>
    public Task DeclineRequests(Guid a, Guid b) => db.Friendrequests.Where(r => r.Senderid == a && r.Receiverid == b || r.Senderid == b && r.Receiverid == a)
        .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, FriendRequestStatus.Declined).SetProperty(r => r.Respondedat, DateTime.UtcNow));
    /// <summary>Store a block from the acting player to the target.</summary>
    public Task Block(Guid self, Guid target) => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO blockedusers(userid,blockeduserid) VALUES({self},{target}) ON CONFLICT DO NOTHING");
    /// <summary>Remove the acting player's block against the specified target.</summary>
    public Task Unblock(Guid self, Guid target) => db.Blockedusers.Where(b => b.Userid == self && b.Blockeduserid == target).ExecuteDeleteAsync();
    /// <summary>Check whether the sender is allowed to invite the target player.</summary>
    public async Task<bool> CanInvite(Guid a, Guid b) => await Friends(a, b) && !await Blocked(a, b) && await db.Users.AnyAsync(u => u.Userid == b && u.Status == UserStatus.Active);
    /// <summary>Read friends eligible to receive an invitation from the player.</summary>
    public Task<List<InvitableFriend>> InvitableFriends(Guid self, string query, int offset) => db.Playerprofiles.AsNoTracking()
        .Where(p => p.User.Status == UserStatus.Active && p.Userid != self
            && db.Friendships.Any(f => f.Userid1 == self && f.Userid2 == p.Userid || f.Userid1 == p.Userid && f.Userid2 == self)
            && !db.Blockedusers.Any(b => b.Userid == self && b.Blockeduserid == p.Userid || b.Userid == p.Userid && b.Blockeduserid == self)
            && (p.Playername.ToLower().Contains(query.ToLower()) || p.Userid.ToString().Replace("-", "").Contains(query.ToLower().Replace("-", ""))))
        .OrderBy(p => p.Playername.ToLower()).ThenBy(p => p.Userid).Skip(offset).Take(51)
        .Select(p => new InvitableFriend { Id = p.Userid.ToString("N"), Name = p.Playername, Elo = p.Elo }).ToListAsync();
}
