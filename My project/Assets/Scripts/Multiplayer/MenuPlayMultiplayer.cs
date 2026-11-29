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
