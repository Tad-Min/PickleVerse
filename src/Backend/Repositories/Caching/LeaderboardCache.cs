using StackExchange.Redis;
using Repositories.Game;

namespace Repositories.Caching;

/// <summary>Elo stays in PostgreSQL. A versioned Sorted Set is disposable and expires automatically.</summary>
public sealed class LeaderboardCache(IConnectionMultiplexer connection, RedisSettings settings)
{
    readonly IDatabase redis = connection.GetDatabase();
    string Prefix => settings.KeyPrefix + "{leaderboard}:";
    /// <summary>
    /// Reuse a valid leaderboard snapshot or rebuild it from PostgreSQL and publish it if the cache epoch
    /// remains current.
    /// </summary>
    public async Task<string> Snapshot(GameRepository data)
    {
        var cached = await redis.StringGetAsync(Prefix + "current");
        if (!cached.IsNullOrEmpty && await redis.KeyExistsAsync(cached.ToString()))
            return cached!;
        string key = Prefix + "scores:" + Guid.NewGuid().ToString("N");
        var epoch = await redis.StringGetAsync(Prefix + "epoch");
        var rows = (await data.LeaderboardScores()).Select(p => new SortedSetEntry(p.id.ToString("N"), -p.elo)).ToList();
        // A sentinel permits caching an empty leaderboard; it sorts after every valid Elo.
        rows.Add(new SortedSetEntry("~empty", double.MaxValue));
        var tx = redis.CreateTransaction();
        _ = tx.SortedSetAddAsync(key, rows.ToArray());
        _ = tx.KeyExpireAsync(key, TimeSpan.FromSeconds(settings.LeaderboardCacheSeconds * 2));
        await tx.ExecuteAsync();
        var published = await redis.ScriptEvaluateAsync("""
            if (redis.call('GET',KEYS[1]) or '')~=ARGV[1] then return 0 end
            redis.call('SET',KEYS[2],ARGV[2],'EX',ARGV[3]); return 1
            """, [Prefix + "epoch", Prefix + "current"], [epoch.IsNull ? "" : epoch.ToString(), key, settings.LeaderboardCacheSeconds]);
        if ((int)published == 0)
        {
            await redis.KeyDeleteAsync(key);
            return await Snapshot(data);
        }
        return key;
    }
    /// <summary>Read the leaderboard positions for the requested players.</summary>
    public async Task<List<(Guid id, int position)>> Ranks(string key, Guid[] candidates)
    {
        var ranks = await Task.WhenAll(candidates.Select(id => redis.SortedSetRankAsync(key, id.ToString("N"))));
        return candidates.Select((id, i) => (id, rank: ranks[i])).Where(x => x.rank.HasValue)
            .Select(x => (x.id, position: checked((int)x.rank!.Value + 1))).OrderBy(x => x.position).ToList();
    }
    /// <summary>Read the highest-ranked entries from the active leaderboard.</summary>
    public async Task<Guid[]> Top(string key, int count) => (await redis.SortedSetRangeByRankAsync(key, 0, count - 1))
        .Where(x => x != "~empty").Select(x => Guid.Parse(x.ToString())).ToArray();
    /// <summary>Return the player's one-based leaderboard position, or zero when the player is absent.</summary>
    public async Task<int> Rank(string key, Guid id) => (int)((await redis.SortedSetRankAsync(key, id.ToString("N"))) + 1 ?? 0);
    /// <summary>Count sorted leaderboard entries excluding the empty-cache sentinel.</summary>
    public async Task<int> Count(string key) => (int)Math.Max(0, await redis.SortedSetLengthAsync(key) - 1);
    /// <summary>Invalidate the Redis leaderboard so a later read rebuilds it from PostgreSQL.</summary>
    public async Task Invalidate() => await redis.ScriptEvaluateAsync("redis.call('INCR',KEYS[1]);redis.call('DEL',KEYS[2]);return 1", [Prefix + "epoch", Prefix + "current"]);
}
