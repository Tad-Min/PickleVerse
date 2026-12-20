// Mục đích tệp: kiểm thử việc nạp trước chữ cho màn sắp mở.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Linq;
using NUnit.Framework;
using PickleVerse.Settings;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace PickleVerse.Tests
{
    /// <summary>The loading screen asks each dynamic font for the letters its scene will show, and for nothing it cannot draw.</summary>
    public sealed class FontWarmupTests
    {
        GameObject root;

        [SetUp] public void SetUp() => root = new GameObject("Fonts under test");
        [TearDown] public void TearDown() => Object.DestroyImmediate(root);

        TMP_Text Text(string value, TMP_FontAsset font)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(root.transform);
            go.SetActive(false);        // a hidden HUD counts too: it is what appears first in play
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            return text;
        }

        [Test]
        public void CollectsTheLettersOfHiddenTextsPerFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/PKV Court.asset");
            Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Dynamic));
            var needed = FontWarmup.Needed(new[] { Text("MẤT LƯỢT\n", font), Text("BẠN GHI ĐIỂM", font), null });
            Assert.That(needed.Count, Is.EqualTo(1));
            string letters = needed[font];
            foreach (char c in "MẤTLƯỢBẠNGHIĐỂ" + FontWarmup.Common)
                Assert.That(letters.Contains(c), Is.True, c.ToString());
            Assert.That(letters.Any(char.IsControl), Is.False);
            Assert.That(letters.Distinct().Count(), Is.EqualTo(letters.Length));
        }
    }
}
