using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickleVerse.LocalMatch
{
    public sealed class TutorialLauncher : MonoBehaviour
    {
        /// <summary>Load the tutorial scene to replay the tutorial.</summary>
        public void Replay()
        {
            PickleVerse.Settings.SceneLoading.Load("Tutorial");
        }
    }
}
