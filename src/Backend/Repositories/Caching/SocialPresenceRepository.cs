using StackExchange.Redis;

namespace Repositories.Caching;

/// <summary>Stores social connection presence and short-lived playback grants in Redis.</summary>
public sealed class SocialPresenceRepository(IConnectionMultiplexer connection, RedisSettings settings)
{
    /// <summary>Associates a video grant with the viewer, session version, and authorized post.</summary>
    public sealed record VideoGrant(Guid PlayerId, int AuthVersion, long PostId);
    IDatabase Redis => connection.GetDatabase();
    /// <summary>Build the player's Redis key for active social connection IDs.</summary>
    RedisKey Key(Guid player) => settings.KeyPrefix + "{social-presence}:" + player.ToString("N");
    /// <summary>Refresh the connection expiry and prune expired presence entries, honoring the per-player connection limit.</summary>
    public async Task Touch(Guid player, string connectionId)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        await Redis.ScriptEvaluateAsync("""
            redis.call('ZREMRANGEBYSCORE',KEYS[1],'-inf',ARGV[1])
            if redis.call('ZCARD',KEYS[1])>=8 and not redis.call('ZSCORE',KEYS[1],ARGV[2]) then
              redis.call('ZPOPMIN',KEYS[1])
            end
            redis.call('ZADD',KEYS[1],ARGV[3],ARGV[2])
            redis.call('PEXPIRE',KEYS[1],45000)
            """, [Key(player)], [now, connectionId, now + 45000]);
    }
    /// <summary>Remove the specified connection from the player's Redis presence.</summary>
    public Task Clear(Guid player, string connectionId) => Redis.SortedSetRemoveAsync(Key(player), connectionId);
    /// <summary>Read the player's currently unexpired social connection IDs.</summary>
    public async Task<string[]> Connections(Guid player) =>
        (await Redis.SortedSetRangeByScoreAsync(Key(player), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            double.PositiveInfinity, Exclude.Start)).Select(value => value.ToString()).ToArray();

    /// <summary>Store a video playback grant in Redis for twenty minutes.</summary>
    public Task GrantVideo(string token, VideoGrant grant) => Redis.StringSetAsync(
        settings.KeyPrefix + "social-video:" + token, Entities.Game.GameJson.Write(grant), TimeSpan.FromMinutes(20));
    /// <summary>Read the playback grant associated with the supplied video token.</summary>
    public async Task<VideoGrant?> ReadVideoGrant(string token)
    {
        var raw = await Redis.StringGetAsync(settings.KeyPrefix + "social-video:" + token);
        return raw.IsNullOrEmpty ? null : Entities.Game.GameJson.Read<VideoGrant>(raw!);
    }
}
