using UnityEngine;
namespace PickleVerse.Settings
{
    public sealed class SettingsLauncher : MonoBehaviour
    {
        /// <summary>Open the settings.</summary>
        public void OpenSettings()
        {
            SettingsOverlay.Open();
        }
    }
}
