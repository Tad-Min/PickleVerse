// Mục đích tệp: thành phần Elo Policy.
// Nhóm chức năng: quản lý cấp độ, phần thưởng, danh mục và tiến trình luyện tập. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;

namespace PickleVerse.Progression
{
    public static class EloPolicy
    {
        public const int Minimum = 100, Window = 120;
        public const string LegacyVersion = "legacy-v1", CurrentVersion = "elo-v2";
        /// <summary>Calculate the Elo adjustment with the default rating policy for the supplied outcome.</summary>
        public static int Delta(int own, int opponent, bool won, int priorWins, int priorLosses)
            => StandardDelta(own, opponent, won);
        /// <summary>Select the Elo calculation using the rating policy version saved for the match.</summary>
        public static int VersionedDelta(string version, int own, int opponent, bool won, int priorWins, int priorLosses)
            => version is CurrentVersion or MatchResult.DoublesStandardRating
                ? StandardDelta(own, opponent, won) : LegacyDelta(own, opponent, won, priorWins, priorLosses);
        /// <summary>Calculate the standard Elo adjustment from the expected and actual outcome.</summary>
        public static int StandardDelta(int own, int opponent, bool won)
        {
            double expected = 1d / (1d + Math.Pow(10, ((double)opponent - own) / 400d));
            long delta = (long)Math.Round(32 * ((won ? 1d : 0d) - expected), MidpointRounding.AwayFromZero);
            long next = Math.Max(Minimum, Math.Min(int.MaxValue, own + delta));
            return (int)(next - own);
        }
        /// <summary>Calculate the legacy Elo adjustment using ratings and prior streaks.</summary>
        public static int LegacyDelta(int own, int opponent, bool won, int priorWins, int priorLosses)
        {
            double magnitude = opponent > own ? (opponent - (double)own) / 2 : opponent == own ? 20 : won ? (own - (double)opponent) / 4 : (own - (double)opponent) * 4;
            if (won)
            {
                magnitude *= 1 + Math.Min(.5, .1 * Math.Max(0, priorWins + 1 - 2));
                magnitude *= Math.Max(.5, 1 - .05 * priorLosses);
            }
            else magnitude *= 1 + Math.Min(.5, .1 * Math.Max(0, priorLosses));
            long rounded = Math.Max(1, (long)Math.Round(magnitude, MidpointRounding.AwayFromZero));
            long next = won ? Math.Min(int.MaxValue, own + rounded) : Math.Max(Minimum, own - rounded);
            return (int)(next - own);
        }
        /// <summary>Elo at which each rank starts, from Đồng to Huyền Thoại.</summary>
        public static readonly int[] RankFloors = { 0, 500, 1000, 2000, 3500, 5000, 7000 };
        /// <summary>Return the rank tier associated with the player's Elo.</summary>
        public static string Rank(int elo) => elo < 500 ? "Đồng" : elo < 1000 ? "Bạc" : elo < 2000 ? "Vàng" : elo < 3500 ? "Bạch Kim" : elo < 5000 ? "Kim Cương" : elo < 7000 ? "Cao Thủ" : "Huyền Thoại";
        /// <summary>Calculate the fallback bot's Elo from the player's rating and loss streak.</summary>
        public static int BotElo(int own, int losses) => losses >= 5 ? own - 100 : (int)Math.Min(int.MaxValue, (long)own + 120);
        /// <summary>Return the fallback bot's contact probability at the supplied Elo.</summary>
        public static int BotAccuracy(int elo) => Math.Min(100, 25 + Math.Max(0, elo - 100) / 120);
        /// <summary>Sample whether a bot makes contact using the probability for its Elo.</summary>
        public static bool BotDecision(Random random, int elo) => random.NextDouble() < BotAccuracy(elo) / 100d;
        /// <summary>Build the Elo queue groups for the current search expansion and loss streak.</summary>
        public static List<string> PairingKeys(int elo, int losses, bool expanded)
        {
            var keys = new List<string>();
            long first = Math.Max(Minimum, (long)elo - (expanded || losses >= 5 ? Window : 0));
            long last = Math.Min(int.MaxValue, (long)elo + (expanded || losses < 5 ? Window : 0));
            for (long candidate = first; candidate <= last; candidate++)
                keys.Add(Math.Min(elo, candidate) + ":" + Math.Max(elo, candidate));
            return keys;
        }
        // Unity permits at most 100 items in a CustomData array. Every canonical pair belongs
        // to one of three shared UTC phases; the full ±120 window is covered every 30 seconds.
        /// <summary>Return the current phase of the rotating matchmaking window.</summary>
        public static int TicketPhase(DateTime utc) => (int)(utc.Ticks / TimeSpan.TicksPerSecond / 10 % 3);
        /// <summary>Return the time until the next matchmaking phase begins.</summary>
        public static double TicketPhaseRemaining(DateTime utc) => 10 - (utc.Ticks / (double)TimeSpan.TicksPerSecond % 10);
        /// <summary>Build the queue band keys used for the given matchmaking phase.</summary>
        public static List<string> TicketKeys(int elo, int losses, bool expanded, int phase)
        {
            var selected = new List<string>();
            foreach (var key in PairingKeys(elo, losses, expanded))
            {
                var pair = key.Split(':');
                if ((long.Parse(pair[0]) + long.Parse(pair[1])) % 3 == phase)
                    selected.Add(key);
            }
            return selected;
        }
    }
    public enum SearchDecision { Pending, Human, Bot, Cancelled }
    // All claim paths share this gate. Once claimed, cancellation or a late response cannot start a second match.
    public sealed class RankedSearchGate
    {
        public const double PrioritySeconds = 30, DeadlineSeconds = 360;
        double began;
        public SearchDecision Decision { get; private set; } = SearchDecision.Cancelled;
        /// <summary>Record the search start time and enter the pending state.</summary>
        public void Start(double now)
        {
            began = now;
            Decision = SearchDecision.Pending;
        }
        /// <summary>Return the elapsed search time, clamped to zero.</summary>
        public double Elapsed(double now) => Math.Max(0, now - began);
        /// <summary>Check whether the initial matchmaking window has elapsed.</summary>
        public bool Expanded(double now) => Elapsed(now) >= PrioritySeconds;
        /// <summary>Select the human match path while the search is pending and within its deadline.</summary>
        public bool ClaimHuman(double now)
        {
            if (Decision != SearchDecision.Pending || Elapsed(now) >= DeadlineSeconds)
                return false;
            Decision = SearchDecision.Human;
            return true;
        }
        /// <summary>Select the bot fallback path once a pending search reaches its deadline.</summary>
        public bool ClaimBot(double now)
        {
            if (Decision != SearchDecision.Pending || Elapsed(now) < DeadlineSeconds)
                return false;
            Decision = SearchDecision.Bot;
            return true;
        }
        /// <summary>Cancel a pending search without changing an already claimed decision.</summary>
        public void Cancel()
        {
            if (Decision == SearchDecision.Pending)
                Decision = SearchDecision.Cancelled;
        }
        /// <summary>Reopen a claimed human search when its match could not proceed.</summary>
        public void RetryHuman()
        {
            if (Decision == SearchDecision.Human)
                Decision = SearchDecision.Pending;
        }
    }
}
