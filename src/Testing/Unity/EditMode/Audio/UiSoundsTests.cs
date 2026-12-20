// Mục đích tệp: kiểm thử tiếng của giao diện: bấm nút nghe tiếng đánh bóng, mảnh giao diện hiện ra nghe tiếng lật thẻ.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PickleVerse.Audio;
using PickleVerse.Settings;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.Tests
{
    /// <summary>A click sounds exactly when the button under it acts, and a screen coming in sounds like a few cards, not like a pile.</summary>
    public sealed class UiSoundsTests
    {
        readonly List<GameObject> made = new List<GameObject>();
        int heard;

        [SetUp]
        public void SetUp()
        {
            heard = 0;
            UiCues.Appeared += Hear;
        }
        [TearDown]
        public void TearDown()
        {
            UiCues.Appeared -= Hear;
            foreach (var item in made)
                if (item)
                    Object.DestroyImmediate(item);
            made.Clear();
        }
        void Hear() => heard++;

        GameObject Make(string name, GameObject parent, params System.Type[] parts)
        {
            var item = new GameObject(name, parts);
            if (parent)
                item.transform.SetParent(parent.transform, false);
            else made.Add(item);
            return item;
        }

        [Test]
        public void AClickIsAPressAndAReleaseOverTheSameButton()
        {
            var one = Make("One", null, typeof(RectTransform), typeof(Button));
            var label = Make("Label", one, typeof(RectTransform));
            var two = Make("Two", null, typeof(RectTransform), typeof(Button));
            var click = new UiClick();
            click.Down(label, Vector2.zero);
            click.Move(new Vector2(40, 0), 10);
            Assert.AreSame(one, click.Up(one), "a child of the button counts as the button; a button outside a list does not mind moving");
            Assert.IsNull(click.Up(one), "one press, one click");
            click.Down(one, Vector2.zero);
            Assert.IsNull(click.Up(two), "released over another button");
            click.Down(one, Vector2.zero);
            Assert.IsNull(click.Up(null), "released beside it");
            click.Down(null, Vector2.zero);
            Assert.IsNull(click.Up(one), "pressed beside it");
        }

        [Test]
        public void ScrollingAListByItsRowsIsNotAClick()
        {
            var list = Make("List", null, typeof(RectTransform), typeof(ScrollRect));
            var row = Make("Row", list, typeof(RectTransform), typeof(Button));
            var click = new UiClick();
            click.Down(row, Vector2.zero);
            click.Move(new Vector2(0, 4), 10);
            Assert.AreSame(row, click.Up(row), "a hand that trembles still clicks");
            click.Down(row, Vector2.zero);
            click.Move(new Vector2(0, 30), 10);
            click.Move(Vector2.zero, 10);
            Assert.IsNull(click.Up(row), "dragged away and back");
        }

        [Test]
        public void OnlyButtonsThatCanBePressedSound()
        {
            var button = Make("Button", null, typeof(RectTransform), typeof(Button));
            Assert.IsTrue(UiSounds.IsButton(button));
            button.GetComponent<Button>().interactable = false;
            Assert.IsFalse(UiSounds.IsButton(button), "switched off");
            Assert.IsTrue(UiSounds.IsButton(Make("Toggle", null, typeof(RectTransform), typeof(Toggle))));
            Assert.IsFalse(UiSounds.IsButton(Make("Slider", null, typeof(RectTransform), typeof(Slider))));
            Assert.IsFalse(UiSounds.IsButton(Make("Picture", null, typeof(RectTransform), typeof(Image))));
            Assert.IsFalse(UiSounds.IsButton(null));
        }

        [Test]
        public void ManyPiecesAtOnceAreDealtNotPiledUp()
        {
            var deal = new CardDeal();
            Assert.AreEqual(1, deal.Next(10));
            Assert.AreEqual(0, deal.Next(10), "the same moment");
            Assert.AreEqual(0, deal.Next(10 + CardDeal.Gap * .5));
            var loud = new List<float> { 1 };
            for (int i = 1; i < 12; i++)
            {
                float gain = deal.Next(10 + i * (CardDeal.Gap + .001));
                if (gain > 0)
                    loud.Add(gain);
            }
            Assert.AreEqual(CardDeal.Most, loud.Count);
            CollectionAssert.AreEqual(loud.OrderByDescending(gain => gain), loud, "each softer than the one before");
            Assert.AreEqual(1, deal.Next(20), "the next screen starts afresh");
        }

        [Test]
        public void EveryPieceOfAnEntranceSoundsAsItSetsOff()
        {
            Assert.AreEqual(0, UiEntrance.Started(.05f, .1f, 0, 1));
            Assert.AreEqual(1, UiEntrance.Started(.1f, .1f, 0, 1));
            Assert.AreEqual(1, UiEntrance.Started(.04f, .04f, .035f, 9));
            Assert.AreEqual(3, UiEntrance.Started(.11f, .04f, .035f, 9));
            Assert.AreEqual(9, UiEntrance.Started(2, .04f, .035f, 9));
            Assert.AreEqual(0, UiEntrance.Started(2, .04f, .035f, 0), "an empty list is silent");
        }

        [Test]
        public void TurningAPageSoundsAndAHiddenPanelDoesNot()
        {
            var panel = Make("Panel", null, typeof(RectTransform), typeof(Canvas), typeof(UiParts));
            Make("First Page", panel, typeof(RectTransform));
            Make("Page 2", panel, typeof(RectTransform)).SetActive(false);
            Make("Tape", panel, typeof(RectTransform)).SetActive(false);
            var parts = panel.GetComponent<UiParts>();
            parts.Show("First Page", true);
            Assert.AreEqual(0, heard, "already shown");
            parts.Show("First Page", false);
            parts.Show("Page 2", true);
            parts.Show("Tape", true);
            Assert.AreEqual(1, heard, "one page turned; small marks are silent");
            parts.Show("Page 2", false);
            panel.GetComponent<Canvas>().enabled = false;
            parts.Show("Page 2", true);
            Assert.AreEqual(1, heard, "a panel waiting with its canvas off");
        }

        [Test]
        public void TheTwoRecordingsAreReady()
        {
            var library = Resources.Load<SfxLibrary>("Audio/Match SFX");
            Assert.AreEqual("Assets/Audio/SFX/smash-normal.wav", AssetDatabase.GetAssetPath(library.uiPress));
            Assert.AreEqual("Assets/Audio/SFX/sound-card.mp3", AssetDatabase.GetAssetPath(library.uiCard));
            Assert.AreEqual(8, library.clips.Length, "the sounds of the match are numbered");
            foreach (var clip in new[] { library.uiPress, library.uiCard })
            {
                Assert.IsTrue(clip.preloadAudioData, clip.name + " must not load at the first press");
                Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, clip.loadType, clip.name);
            }
            // The flip starts after the silence at its head: nothing that can be heard is cut, and little silence is left.
            var card = library.uiCard;
            card.LoadAudioData();
            var samples = new float[card.samples * card.channels];
            Assert.IsTrue(card.GetData(samples, 0));
            float peak = samples.Max(sample => Mathf.Abs(sample));
            float first = System.Array.FindIndex(samples, sample => Mathf.Abs(sample) > peak * .06f) / (float)(card.frequency * card.channels);
            Assert.That(UiSounds.CardLead, Is.InRange(first - .08f, first + .002f), $"sound begins at {first:0.000} s");
        }
    }
}
