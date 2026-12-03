// Mục đích tệp: định nghĩa dữ liệu trao đổi giữa game client và dịch vụ game trực tuyến.
// Nhóm chức năng: quản lý cấp độ, phần thưởng, danh mục và tiến trình luyện tập. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;

namespace PickleVerse.Progression
{
    [Serializable]
    public sealed class OnlineCosmeticOffer
    {
        public string id, title, description, collection;
        public int tokenpadPrice, elitePrice, releaseOrder;
        public bool gemstone;
    }
    [Serializable]
    public sealed class OnlineGameCatalog
    {
        public int contentSchemaVersion;
        public bool dedicatedServerEnabled;
        public BotPolicy botPolicy = new BotPolicy();
        public bool hybridTelemetryEnabled, hybridCoachingEnabled;
        public string version;
        public RuntimeMatchmakingSettings matchmaking;
        public RuntimeOnlineMatchSettings onlineMatch;
        public int lossXp;
        public RewardBundle dailyBonus, weeklyBonus;
        public List<ProgressDefinition> definitions;
        public TrainingDrill[] lessons;
        public OnlineCosmeticOffer[] cosmetics;
    }
    [Serializable]
    public sealed class OnlineInventory
    {
        public long tokenpad, elite;
        public List<string> owned;
        public string equippedPaddle;
    }
    [Serializable]
    public sealed class OnlineTutorialState { public bool completed, skipped; public int checkpoint; }
    [Serializable]
    public sealed class OnlineGameSnapshot
    {
        public long revision;
        public bool hasMembership;
        public long learningEpoch;
        public string experienceChoice;
        public bool isMale;
        public PlayerProfile player;
        public OnlineInventory inventory;
        public OnlineGameCatalog catalog;
        public OnlineTutorialState tutorial;
    }
}
