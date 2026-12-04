// Mục đích tệp: thành phần Bh Tree Nodes.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using Unity.Behavior;
using Unity.Properties;
namespace PickleVerse.LocalMatch
{
    [Serializable]
    public abstract class BhTreeAction : Unity.Behavior.Action
    {
        protected BhTreeBot Bot => GameObject.GetComponent<BhTreeBot>();
        /// <summary>Execute the bh tree action.</summary>
        protected abstract bool Execute();
        /// <summary>Handle the start callback for bh tree action.</summary>
        protected override Status OnStart() => Execute() ? Status.Success : Status.Failure;
    }
    [Serializable]
    [GeneratePropertyBag]
    [NodeDescription(name: "Chờ trận", category: "PickleVerse", id: "01b00000000000000000000000000001")]
    public partial class BhWait : BhTreeAction { /* Execute the bh wait. */ protected override bool Execute() => Bot.Wait(); }
    [Serializable]
    [GeneratePropertyBag]
    [NodeDescription(name: "Giao bóng", category: "PickleVerse", id: "01b00000000000000000000000000002")]
    public partial class BhServe : BhTreeAction { /* Execute the bh serve. */ protected override bool Execute() => Bot.Serve(); }
    [Serializable]
    [GeneratePropertyBag]
    [NodeDescription(name: "Đập bóng hợp lệ", category: "PickleVerse", id: "01b00000000000000000000000000003")]
    public partial class BhSmash : BhTreeAction { /* Execute the bh smash. */ protected override bool Execute() => Bot.Shot(ShotKind.Smash); }
    [Serializable]
    [GeneratePropertyBag]
    [NodeDescription(name: "Hãm bóng khi bị ép", category: "PickleVerse", id: "01b00000000000000000000000000004")]
    public partial class BhReset : BhTreeAction { /* Execute the bh reset. */ protected override bool Execute() => Bot.Shot(ShotKind.Reset); }
    [Serializable]
    [GeneratePropertyBag]
    [NodeDescription(name: "Third-shot drop", category: "PickleVerse", id: "01b00000000000000000000000000005")]
    public partial class BhDrop : BhTreeAction { /* Execute the bh drop. */ protected override bool Execute() => Bot.Shot(ShotKind.Drop); }
    [Serializable]
    [GeneratePropertyBag]
    [NodeDescription(name: "Bóng ngắn gần lưới", category: "PickleVerse", id: "01b00000000000000000000000000006")]
    public partial class BhDink : BhTreeAction { /* Execute the bh dink. */ protected override bool Execute() => Bot.Shot(ShotKind.Dink); }
    [Serializable]
    [GeneratePropertyBag]
    [NodeDescription(name: "Vô lê hợp lệ", category: "PickleVerse", id: "01b00000000000000000000000000007")]
    public partial class BhVolley : BhTreeAction { /* Execute the bh volley. */ protected override bool Execute() => Bot.Shot(ShotKind.Volley); }
    [Serializable]
    [GeneratePropertyBag]
    [NodeDescription(name: "Đánh bạt sau nảy", category: "PickleVerse", id: "01b00000000000000000000000000008")]
    public partial class BhDrive : BhTreeAction { /* Execute the bh drive. */ protected override bool Execute() => Bot.Shot(ShotKind.Drive); }
    [Serializable]
    [GeneratePropertyBag]
    [NodeDescription(name: "Hồi vị", category: "PickleVerse", id: "01b00000000000000000000000000009")]
    public partial class BhRecover : BhTreeAction { /* Execute the bh recover. */ protected override bool Execute() => Bot.Recover(); }
}
