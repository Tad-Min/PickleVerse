using UnityEngine;

namespace PickleVerse.Shop
{
    public sealed class ShopLauncher : MonoBehaviour
    {
        /// <summary>Open the shop.</summary>
        public void OpenShop()
        {
            LobbyNavigation.OpenShop();
        }
        /// <summary>Open the collection.</summary>
        public void OpenCollection()
        {
            LobbyNavigation.OpenCollection();
        }
    }
}
