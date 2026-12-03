// Mục đích tệp: thành phần xã hội Models.
// Nhóm chức năng: khai báo mô hình dữ liệu và hợp đồng dùng chung trong game. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using PickleVerse.Progression;

namespace PickleVerse.Social
{
    public sealed class SocialPlayer
    {
        public string Id { get; }
        public string Name { get; }
        public int Elo { get; }
        /// <summary>Create the social player from the supplied Elo.</summary>
        public SocialPlayer(string id, string name, int elo)
        {
            Id = id;
            Name = name;
            Elo = elo;
        }
        /// <summary>Compute the for the supplied player.</summary>
        public static SocialPlayer From(PlayerProfile player) => new SocialPlayer(player.id, player.playerName, player.elo);
    }

    public sealed class LeaderboardEntry
    {
        public int Position { get; }
        public SocialPlayer Player { get; }
        /// <summary>Create the leaderboard entry from the supplied position, player.</summary>
        public LeaderboardEntry(int position, SocialPlayer player)
        {
            Position = position;
            Player = player;
        }
    }


}
