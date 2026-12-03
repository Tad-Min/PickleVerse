// Mục đích tệp: thành phần menu Play nhiều người chơi.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.SceneManagement;
namespace PickleVerse.Multiplayer
{
    public sealed class MenuPlayMultiplayer : MonoBehaviour
    {
        // Retain the existing Menu button component and serialized listener.
        /// <summary>Play the menu play multiplayer.</summary>
        public void Play()
        {
            PickleVerse.Shop.LobbyNavigation.OpenModes();
        }
    }
}
