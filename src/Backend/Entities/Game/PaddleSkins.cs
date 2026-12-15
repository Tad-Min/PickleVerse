namespace Entities.Game;

/// <summary>
/// Paddles with models in the Unity shop catalog. The admin site can list these paddles for sale.
/// The game skips unknown model codes. Builds before November 25, 2026 fail to load profiles with unknown codes.
/// Add an entry here for each new model. The Unity test ServerKnowsEverySkinThatHasAModel checks the catalog.
/// </summary>
public static class PaddleSkins
{
    /// <summary>Describes a supported paddle model and the suggested metadata for its shop listing.</summary>
    public sealed record Skin(string Code, string Title, string Description, string Collection, bool Premium);

    public const string Prefix = "paddle.", Default = "paddle.default";

    public static readonly IReadOnlyList<Skin> All =
    [
        new("paddle.gemstone", "GEMSTONE", "Viền đá quý, sắc vàng và mặt carbon. Ánh lấp lánh tinh tế khi xoay dưới ánh sáng.", "BỘ SƯU TẬP TINH ANH", true),
        new("paddle.thot", "THOT", "Hoa văn nổi bật cho phong cách thi đấu riêng. Chọn Tokenpad hoặc Elite để sở hữu.", "BỘ SƯU TẬP DẤU ẤN", false),
        new("paddle.dragonruby", "DRAGON RUBY", "Rồng phương Đông chạm nổi trên mặt sơn mài đen. Thân rồng hồng ngọc quấn quanh cán bọc da, đầu rồng sừng vàng ngự ở chuôi.", "BỘ SƯU TẬP TINH ANH", true),
        // List this unseeded paddle from the admin site after the game build containing the model is released.
        new("paddle.bluephoenix", "BLUE PHOENIX", "Phượng hoàng lửa xanh chạm nổi giữa mây bạc trên nền đá đen. Cán bọc da quấn dải lửa xanh và dây bạc, chuôi khắc biểu tượng phượng hoàng.", "BỘ SƯU TẬP TINH ANH", true),
        new("paddle.sakura", "SAKURA", "Cây anh đào nở rộ chạm nổi trên mặt vợt, trăng tròn và núi tuyết giữa sóng mây xanh hồng. Khung hồng bóng, cán quấn lụa hồng trắng điểm hoa nhỏ, chuôi kết chùm hoa anh đào.", "BỘ SƯU TẬP TINH ANH", true),
        new("paddle.k18", "K18", "Tri ân bốn năm đại học của khóa K18 tại Trường Đại học FPT. Mặt carbon đen chạm nổi linh vật cóc FPT, chữ K18 và đường bo mạch phát sáng cam, xanh lá, xanh dương; viền neon ba màu, cán quấn dây ba màu, đuôi vợt gắn logo FPT.", "BỘ SƯU TẬP TINH ANH", true),
    ];

    /// <summary>Find the configured paddle skin whose catalog code matches the requested code.</summary>
    public static Skin? Find(string? code) => All.FirstOrDefault(s => s.Code == code);
}
