using System.Net;
using Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Repositories.Context;
using Entities.Exceptions;
using Services.Implementations;
using static Repositories.Data.PostgresCommands;

static class SocialChecks
{
    public static async Task Run(DbContextOptions<PickleVerseContext> options, Action<bool, string> check)
    {
        async Task<T> Call<T>(Func<OnlineSocialService, Task<T>> call)
        {
            await using var db = new PickleVerseContext(options);
            return await call(new OnlineSocialService(new UnitOfWork(db), TestRedis.Leaderboard));
        }
        async Task Act(Guid self, Guid other, string action, int request = 0) => await Call(async s =>
        {
            await s.Act(self, new SocialActionRequest { PlayerId = other, Action = action, RequestId = request });
            return true;
        });
        async Task Rejected(Func<Task> call, string name)
        {
            bool rejected = false;
            try
            {
                await call();
            }
            catch (AppException ex)
            {
                rejected = ex.StatusCode == HttpStatusCode.Conflict;
            }
            check(rejected, name);
        }
        Guid a = Guid.NewGuid(), b = Guid.NewGuid(), c = Guid.NewGuid();
        await using (var db = new PickleVerseContext(options))
        {
            var sql = new PostgresCommands(db);var sqlData = new UnitOfWork(db);
            foreach (var item in new[] { (a, "SocialAlice", true), (b, "SocialBob", true), (c, "SocialUnverified", false) })
            {
                await sql.Run("INSERT INTO users(userid,email,passwordhash,roleid,isverified) SELECT @id,@email,'disabled',roleid,@verified FROM roles WHERE rolename='Player'",
                    P("id", item.Item1), P("email", item.Item2 + "@example.invalid"), P("verified", item.Item3));
                await sql.Run("INSERT INTO playerprofiles(userid,playername) VALUES(@id,@name)", P("id", item.Item1), P("name", item.Item2));
            }
            await sql.Run("""
                WITH added AS (
                  INSERT INTO users(email,passwordhash,roleid,isverified)
                  SELECT 'social-page-'||i||'@example.invalid','disabled',r.roleid,true FROM generate_series(1,51) i CROSS JOIN roles r WHERE r.rolename='Player'
                  RETURNING userid,email
                )
                INSERT INTO playerprofiles(userid,playername)
                SELECT userid,'SocialPage'||split_part(split_part(email,'-',3),'@',1) FROM added;
                """);
        }
        var directory = await Call(s => s.Read(a, "directory", "Social", 0));
        check(directory.Total == 52 && !directory.Players.Any(p => p.Id == a || p.Id == c) && directory.HasMore, "online directory paginates verified real profiles and excludes self/unverified accounts");
        var second = await Call(s => s.Read(a, "directory", "Social", 50));
        check(second.Players.Count == 2 && !second.HasMore && !second.Players.Any(p => directory.Players.Any(x => x.Id == p.Id)), "social pagination has stable ranks and no duplicated rows");
        var literal = await Call(s => s.Read(a, "directory", "%", 0));
        check(literal.Total == 0, "social search treats wildcard text literally");
        await Task.WhenAll(Act(a, b, "request"), Act(a, b, "request"));
        var outgoing = await Call(s => s.Read(a, "friends", null, 0));
        var incoming = await Call(s => s.Read(b, "friends", null, 0));
        var invite = incoming.Players.Single(p => p.Id == a);
        check(outgoing.Players.Single(p => p.Id == b).Relationship == "outgoing" && invite.Relationship == "incoming", "friend request remains pending until the other account accepts");
        await Rejected(() => Act(a, b, "accept", invite.RequestId), "sender cannot accept their own outgoing request");
        await Task.WhenAll(Act(b, a, "accept", invite.RequestId), Act(b, a, "accept", invite.RequestId));
        var friends = await Call(s => s.Read(a, "friends", null, 0));
        var receiverFriends = await Call(s => s.Read(b, "friends", null, 0));
        await using (var db = new PickleVerseContext(options))
            check(friends.FriendCount == 1 && friends.Players.Single().Id == b && friends.Players.Single().Relationship == "friend"
                && receiverFriends.FriendCount == 1 && receiverFriends.Players.Single().Id == a && receiverFriends.Players.Single().Relationship == "friend"
                && await db.Friendrequests.AnyAsync(x => x.Requestid == invite.RequestId && x.Status == FriendRequestStatus.Accepted && x.Respondedat != null),
                "TC-S14-01: concurrent acceptance records ACCEPTED and creates exactly one friendship visible to both players");
        await Act(a, b, "remove");
        await Rejected(() => Act(b, a, "accept", invite.RequestId), "old acceptance cannot recreate a removed friendship");
        await Act(a, b, "request");
        var reissued = await Call(s => s.Read(b, "friends", null, 0));
        check(reissued.Players.Single().Relationship == "incoming" && reissued.Players.Single().RequestId != invite.RequestId, "new invitation has a fresh identity and no unique-key error");
        await Rejected(() => Act(b, a, "accept", invite.RequestId), "a stale request ID cannot accept a new invitation");
        int reissuedId = reissued.Players.Single().RequestId;
        await Act(b, a, "decline", reissuedId);
        var senderAfterDecline = await Call(s => s.Read(a, "friends", null, 0));
        var receiverAfterDecline = await Call(s => s.Read(b, "friends", null, 0));
        await using (var db = new PickleVerseContext(options))
            check(senderAfterDecline.Total == 0 && receiverAfterDecline.Total == 0
                && await db.Friendrequests.AnyAsync(x => x.Requestid == reissuedId && x.Status == FriendRequestStatus.Declined && x.Respondedat != null),
                "TC-S14-02: declining records DECLINED and removes the invitation from both friend lists");
        await Act(a, b, "request");
        await Act(b, a, "block");
        var ownBlocked = await Call(s => s.Read(b, "blocked", a.ToString("N"), 0));
        check(ownBlocked.Players.Single().Id == a && ownBlocked.Players.Single().Relationship == "blocked", "blocked list contains only the caller's own block and supports copied ID");
        check((await Call(s => s.Read(a, "blocked", null, 0))).Total == 0, "blocked list does not reveal who blocked the caller");
        await Rejected(() => Act(a, b, "request"), "blocked users cannot reissue friend invitations");
        check((await Call(s => s.Read(a, "directory", "SocialBob", 0))).Total == 0 && (await Call(s => s.Read(b, "friends", null, 0))).Total == 0, "blocking removes relationships and hides the blocked profile from lists");
        await Act(b, a, "unblock");
        check((await Call(s => s.Read(b, "blocked", null, 0))).Total == 0 && (await Call(s => s.Read(b, "friends", null, 0))).FriendCount == 0, "unblocking does not recreate friendships");
    }
}
