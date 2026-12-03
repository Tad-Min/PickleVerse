// Mục đích tệp: thành phần tiến trình Models.
// Nhóm chức năng: khai báo mô hình dữ liệu và hợp đồng dùng chung trong game. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;

namespace PickleVerse.Progression
{
    [Serializable]
    public sealed class RuntimeMatchmakingSettings
    {
        public int botFallbackSeconds, readyConfirmationSeconds;
    }
    [Serializable]
    public sealed class RuntimeOnlineMatchSettings
    {
        public int disconnectTimeoutSeconds, heartbeatSeconds;
    }
    public enum ProgressScope { Achievement, Daily, Weekly }
    public enum ProgressMetric { Matches, Wins, Points, Returns, Serves, BotMatches, HumanMatches, HumanWins, RankedWins, DoublesWins, BestStreak, HigherRatedWins }
    public enum MatchKind { BotPractice, RankedSingles, RankedBot, MatchedDoubles, Custom }
    public enum MatchOutcome { Won, Lost, Interrupted }

    [Serializable]
    public struct RewardBundle
    {
        public int coins, gems, xp;
        /// <summary>Sets the coin, premium currency, and experience amounts in a reward.</summary>
        public RewardBundle(int coins, int gems, int xp)
        {
            this.coins = coins;
            this.gems = gems;
            this.xp = xp;
        }
        /// <summary>Format the Tokenpad and XP amounts for reward display.</summary>
        public override string ToString() => $"{coins} TOKENPAD  ·  {xp} XP";
    }
    [Serializable]
    public sealed class ProgressDefinition
    {
        public string id, title;
        public ProgressScope scope;
        public ProgressMetric metric;
        public int target;
        public RewardBundle reward;
        /// <summary>Sets a progression objective's identifier, scope, metric, target, and reward.</summary>
        public ProgressDefinition(string id, string title, ProgressScope scope, ProgressMetric metric, int target, RewardBundle reward)
        {
            this.id = id;
            this.title = title;
            this.scope = scope;
            this.metric = metric;
            this.target = target;
            this.reward = reward;
        }
    }
    [Serializable]
    public sealed class ProgressCounters
    {
        public long matches, wins, points, returns, serves, botMatches, humanMatches, humanWins, rankedWins, doublesWins, higherRatedWins;
        public int streak, bestStreak;
        /// <summary>Return the accumulated value of the requested progression metric.</summary>
        public long Get(ProgressMetric metric)
        {
            switch (metric)
            {
                case ProgressMetric.Matches: return matches;
                case ProgressMetric.Wins: return wins;
                case ProgressMetric.Points: return points;
                case ProgressMetric.Returns: return returns;
                case ProgressMetric.Serves: return serves;
                case ProgressMetric.BotMatches: return botMatches;
                case ProgressMetric.HumanMatches: return humanMatches;
                case ProgressMetric.HumanWins: return humanWins;
                case ProgressMetric.RankedWins: return rankedWins;
                case ProgressMetric.DoublesWins: return doublesWins;
                case ProgressMetric.HigherRatedWins: return higherRatedWins;
                default: return bestStreak;
            }
        }
    }
    [Serializable]
    public sealed class MissionPeriod
    {
        public string key = "";
        public ProgressCounters counters = new ProgressCounters();
        public List<string> claimed = new List<string>();
        public bool bonusClaimed;
    }
    [Serializable]
    public sealed class OpponentInfo
    {
        public string id, name;
        public int elo;
    }
    [Serializable]
    public sealed class GameScore
    {
        public int own, opponent;
        public bool completed;
        public int? teamAStartSide;
        /// <summary>Create an empty game score for field-based deserialization.</summary>
        public GameScore() { }
        /// <summary>Create a game score with both participant scores, completion state, and any recorded starting side.</summary>
        public GameScore(int own, int opponent, bool completed, int? teamAStartSide = null)
        {
            this.own = own;
            this.opponent = opponent;
            this.completed = completed;
            this.teamAStartSide = teamAStartSide;
        }
    }
    [Serializable]
    public sealed class MatchResult
    {
        // Missing on saved pre-cutover matches: finish under their original policy.
        public string ratingPolicyVersion = "legacy-v1";
        public string id, playerId, reason = "";
        public long startedUtcTicks, endedUtcTicks;
        public MatchKind kind;
        public MatchOutcome outcome;
        public bool localForfeit;
        public int ownElo = 100, opponentElo = 100, eloDelta, gamesWon, gamesLost, points, validReturns, validServes;
        public List<OpponentInfo> opponents = new List<OpponentInfo>();
        public List<GameScore> scores = new List<GameScore>();
        public const string DoublesStandardRating = "doubles-elo-v2", DoublesLegacyRating = "doubles-legacy-v1";
        // Stored as the end reason of every participant; the labels below recognise it.
        public const string SurrenderReason = "Đội thua đã đầu hàng.";
        public bool Surrendered => outcome != MatchOutcome.Interrupted && reason == SurrenderReason;
        public bool Ranked => kind == MatchKind.RankedSingles || kind == MatchKind.RankedBot
            || kind == MatchKind.MatchedDoubles && (ratingPolicyVersion == DoublesStandardRating || ratingPolicyVersion == DoublesLegacyRating);
        public bool Bot => kind == MatchKind.BotPractice || kind == MatchKind.RankedBot;
        public bool Eligible => kind != MatchKind.Custom;
        public string KindLabel => kind == MatchKind.BotPractice ? "Đấu máy" : kind == MatchKind.RankedBot ? "Xếp hạng · Máy" : kind == MatchKind.RankedSingles ? "Xếp hạng · 1v1" : kind == MatchKind.MatchedDoubles ? "Tìm trận · 2v2" : "Phòng riêng";
        public string OutcomeLabel => outcome == MatchOutcome.Interrupted ? "Gián đoạn" : localForfeit ? Surrendered ? "Thua · Đầu hàng" : "Thua · Bỏ trận" : outcome == MatchOutcome.Won ? "Thắng" : "Thua";
    }
    [Serializable]
    public sealed class PlayerProfile
    {
        public const int LevelXpStep = 10;
        public int version = 1;
        public string id, playerName, avatarId = "initial";
        public long createdUtcTicks, totalXp, coins, gems, wins, losses;
        // Keep the legacy JSON balance names; coins = TOKENPAD, gems = paid ELITE TOKEN.
        public int currencyVersion;
        public string shopData = "";
        public int elo = 100, level = 1, levelXp, rankWinStreak, rankLossStreak;
        public double activeSeconds;
        public ProgressCounters lifetime = new ProgressCounters();
        public MissionPeriod daily = new MissionPeriod(), weekly = new MissionPeriod();
        public List<MissionPeriod> previousDays = new List<MissionPeriod>(), previousWeeks = new List<MissionPeriod>();
        public List<string> achievementClaims = new List<string>(), processedMatches = new List<string>();
        public List<MatchResult> history = new List<MatchResult>();
        public MatchResult pendingMatch;
        public TrainingProfile training = new TrainingProfile();
        public DailyStreakData dailyStreak;
        public long NextLevelXp => (long)level * LevelXpStep;
        public double WinRate => wins + losses == 0 ? 0 : 100d * wins / (wins + losses);
    }
}
