// Mục đích tệp: nạp trước chữ của màn sắp mở.
// Nhóm chức năng: tải màn chơi êm, không khựng ở lần đầu một dòng chữ hiện ra.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace PickleVerse.Settings
{
    /// <summary>
    /// Dynamic fonts rasterize a letter, and look up its kerning, the first time a text shows it. In a match that happened when
    /// the HUD appeared after the introduction and cost a visible stutter. The loading screen now does that work, for exactly
    /// the letters the scene's own texts hold plus the plain Latin alphabet used by scores and names.
    /// </summary>
    public static class FontWarmup
    {
        public const string Common = "0123456789 .,:;!?%+-–•/()ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

        /// <summary>The letters each dynamic font of the supplied texts needs (pure, unit-tested).</summary>
        public static Dictionary<TMP_FontAsset, string> Needed(IEnumerable<TMP_Text> texts)
        {
            var letters = new Dictionary<TMP_FontAsset, HashSet<char>>();
            foreach (var text in texts)
            {
                var font = text ? text.font : null;
                if (!font || font.atlasPopulationMode != AtlasPopulationMode.Dynamic)
                    continue;
                if (!letters.TryGetValue(font, out var set))
                    letters.Add(font, set = new HashSet<char>(Common));
                foreach (char c in text.text ?? "")
                    if (!char.IsControl(c) && !char.IsSurrogate(c))
                        set.Add(c);
            }
            return letters.ToDictionary(p => p.Key, p => new string(p.Value.OrderBy(c => c).ToArray()));
        }

        /// <summary>Prepare every font of the loaded scenes, one per frame so the loading screen keeps moving.</summary>
        public static IEnumerator Prepare()
        {
            // In the Editor a dynamic atlas is the project asset itself: adding letters there would dirty it on every play.
            if (Application.isEditor)
                yield break;
            foreach (var pair in Needed(Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include)))
            {
                if (pair.Key)
                    pair.Key.TryAddCharacters(pair.Value);
                yield return null;
            }
        }
    }
}
