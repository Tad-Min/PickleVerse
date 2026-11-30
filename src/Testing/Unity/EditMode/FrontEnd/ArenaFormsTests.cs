using System.Collections.Generic;
using NUnit.Framework;
using PickleVerse.FrontEnd;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.Tests.FrontEnd
{
    public sealed class ArenaFormsTests
    {
        readonly List<Object> created = new List<Object>();
        Transform parent;

        /// <summary>Prepare the scene objects and state for the arena forms test fixture.</summary>
        [SetUp]
        public void SetUp()
        {
            var canvas = ArenaForms.Canvas("Arena Forms Test", 10);
            created.Add(canvas);
            parent = canvas.transform;
        }

        /// <summary>Release the scene objects and state created by the arena forms test fixture.</summary>
        [TearDown]
        public void TearDown()
        {
            foreach (var item in created)
                if (item)
                    Object.DestroyImmediate(item);
            created.Clear();
        }

        /// <summary>Verify that canvas uses the authored reference layout.</summary>
        [Test]
        public void CanvasUsesTheAuthoredReferenceLayout()
        {
            var scaler = parent.GetComponent<CanvasScaler>();
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920, 1080)));
            Assert.That(parent.GetComponent<Canvas>().sortingOrder, Is.EqualTo(10));
        }

        /// <summary>Verify that type scale stays readable on phones.</summary>
        [Test]
        public void TypeScaleStaysReadableOnPhones()
        {
            // 16 px at 1920x1080 is the smallest size that stays legible on a 6" Android screen.
            Assert.That(ArenaForms.HintSize, Is.GreaterThanOrEqualTo(16));
            Assert.That(ArenaForms.CaptionSize, Is.GreaterThan(ArenaForms.HintSize));
            Assert.That(ArenaForms.BodySize, Is.GreaterThan(ArenaForms.CaptionSize));
            Assert.That(ArenaForms.HeadingSize, Is.GreaterThan(ArenaForms.BodySize));
            Assert.That(ArenaForms.TitleSize, Is.GreaterThan(ArenaForms.HeadingSize));
        }

        [Test]
        public void RuntimeActionsReadTheCurrentSharedStyle()
        {
            var theme = ScreenUiTheme.Current;
            var oldGold = theme.palette.gold;
            var oldHeading = theme.typeScale.heading;
            try
            {
                theme.palette.gold = new Color(.91f, .57f, .27f);
                theme.typeScale.heading = 28;

                var button = ArenaForms.Action("Shared", parent, "Đồng bộ", false, null, ArenaGlyph.Sync);
                var label = button.transform.Find("Label").GetComponent<TMP_Text>();
                var icon = button.transform.Find("Icon").GetComponent<Image>();
                Assert.That(label.font, Is.SameAs(theme.font));
                Assert.That(label.fontSize, Is.EqualTo(28));
                Assert.That(icon.color, Is.EqualTo(theme.palette.gold));
                Assert.That(theme.TryGetButtonColors(UiButtonRole.Lobby, out var colors), Is.True);
                Assert.That(button.colors, Is.EqualTo(colors));
            }
            finally
            {
                theme.palette.gold = oldGold;
                theme.typeScale.heading = oldHeading;
            }
        }

        /// <summary>Verify that labels use the theme font and never block clicks.</summary>
        [Test]
        public void LabelsUseTheThemeFontAndNeverBlockClicks()
        {
            var label = ArenaForms.Label("Label", parent, "Xin chào", ArenaForms.BodySize, ScreenUiTheme.Text);
            Assert.That(label.font, Is.SameAs(ArenaForms.Font));
            Assert.That(label.raycastTarget, Is.False);
            Assert.That(label.richText, Is.False, "Server messages must not be interpreted as rich text.");
            Assert.That(label.fontSize, Is.EqualTo(ArenaForms.BodySize));
        }

        /// <summary>Verify that action runs its callback and carries an icon.</summary>
        [Test]
        public void ActionRunsItsCallbackAndCarriesAnIcon()
        {
            int clicks = 0;
            var button = ArenaForms.Action("Sync", parent, "Đồng bộ", true, () => clicks++, ArenaGlyph.Sync);
            button.onClick.Invoke();
            Assert.That(clicks, Is.EqualTo(1));
            var icon = button.transform.Find("Icon").GetComponent<Image>();
            Assert.That(icon, Is.Not.Null);
            Assert.That(icon.sprite, Is.SameAs(UiSpriteLibrary.Current.Glyph(ArenaGlyph.Sync)));
            Assert.That(icon.raycastTarget, Is.False);
            Assert.That(button.GetComponentInChildren<TMP_Text>(true).text, Is.EqualTo("Đồng bộ"));
        }

        /// <summary>Verify that action without callback has no listeners.</summary>
        [Test]
        public void ActionWithoutCallbackHasNoListeners()
        {
            var button = ArenaForms.Action("Idle", parent, "Đóng", false, null);
            Assert.That(button.onClick.GetPersistentEventCount(), Is.Zero);
            Assert.DoesNotThrow(() => button.onClick.Invoke());
            Assert.That(button.transform.Find("Icon"), Is.Null);
        }

        /// <summary>Verify that secondary choice keeps a muted caption under its title.</summary>
        [Test]
        public void SecondaryChoiceKeepsAMutedCaptionUnderItsTitle()
        {
            var choice = ArenaForms.Choice("Choice", parent, ArenaGlyph.Play, "Tôi đã biết chơi", "Vào thẳng sảnh chính", false, null);
            var title = choice.transform.Find("Title").GetComponent<TMP_Text>();
            var caption = choice.transform.Find("Caption").GetComponent<TMP_Text>();
            Assert.That(title.color, Is.EqualTo(ScreenUiTheme.Text));
            Assert.That(caption.color, Is.EqualTo(ScreenUiTheme.Muted));
            Assert.That(title.fontSize, Is.GreaterThan(caption.fontSize));
        }

        /// <summary>Verify that primary choice uses dark ink on the champagne surface.</summary>
        [Test]
        public void PrimaryChoiceUsesDarkInkOnTheChampagneSurface()
        {
            var choice = ArenaForms.Choice("Choice", parent, ArenaGlyph.Book, "Tôi là người mới", "Học từng bước", true, null);
            var title = choice.transform.Find("Title").GetComponent<TMP_Text>();
            Assert.That(title.color, Is.EqualTo(ScreenUiTheme.Ink));
        }

        /// <summary>Verify that input is multiline limited and has a readable placeholder.</summary>
        [Test]
        public void InputIsMultilineLimitedAndHasAReadablePlaceholder()
        {
            var input = ArenaForms.Input("Statement", parent, "Nhập nội dung…", 254);
            Assert.That(input.characterLimit, Is.EqualTo(254));
            Assert.That(input.lineType, Is.EqualTo(TMP_InputField.LineType.MultiLineNewline));
            Assert.That(input.richText, Is.False);
            Assert.That(input.customCaretColor, Is.True);
            var hint = input.placeholder.GetComponent<TMP_Text>();
            Assert.That(hint.text, Is.EqualTo("Nhập nội dung…"));
            Assert.That(hint.fontSize, Is.GreaterThanOrEqualTo(ArenaForms.CaptionSize));
            Assert.That(hint.color.a, Is.GreaterThanOrEqualTo(.75f), "Placeholder text must stay legible on dark glass.");
        }

        /// <summary>Verify behavior for scroll text scrolls vertically only in the arena forms.</summary>
        [Test]
        public void ScrollTextScrollsVerticallyOnly()
        {
            var text = ArenaForms.ScrollText("Details", parent, out var scroll);
            Assert.That(scroll.horizontal, Is.False);
            Assert.That(scroll.vertical, Is.True);
            Assert.That(scroll.content, Is.SameAs(text.rectTransform));
            Assert.That(text.textWrappingMode, Is.EqualTo(TextWrappingModes.Normal));
        }

        /// <summary>Verify behavior for set and show only touch changed state in the arena forms.</summary>
        [Test]
        public void SetAndShowOnlyTouchChangedState()
        {
            var label = ArenaForms.Label("Label", parent, "A", ArenaForms.BodySize, ScreenUiTheme.Text);
            ArenaForms.Set(label, "A");
            Assert.That(label.text, Is.EqualTo("A"));
            ArenaForms.Set(label, "B");
            Assert.That(label.text, Is.EqualTo("B"));
            Assert.DoesNotThrow(() => ArenaForms.Set(null, "C"));

            ArenaForms.Show(label, false);
            Assert.That(label.gameObject.activeSelf, Is.False);
            ArenaForms.Show(label, true);
            Assert.That(label.gameObject.activeSelf, Is.True);
            Assert.DoesNotThrow(() => ArenaForms.Show(null, true));
        }

        /// <summary>Verify behavior for new glyphs draw geometry in the arena forms.</summary>
        [Test]
        public void EveryGlyphHasAnImageSprite()
        {
            foreach (ArenaGlyph glyph in System.Enum.GetValues(typeof(ArenaGlyph)))
            {
                var icon = ArenaForms.Icon("Icon", parent, glyph, ScreenUiTheme.Gold);
                Assert.That(icon.sprite, Is.Not.Null, glyph.ToString());
                Assert.That(icon.preserveAspect, Is.True);
                Assert.That(icon.raycastTarget, Is.False);
            }
        }
    }

    public sealed class TrainingAccessBannerTests
    {
        /// <summary>Verify that offline without pending work explains local save.</summary>
        [Test]
        public void OfflineWithoutPendingWorkExplainsLocalSave()
        {
            var text = TrainingAccessOverlay.Describe(true, 0, null, false);
            Assert.That(text.title, Is.EqualTo("Đang luyện tập ngoại tuyến"));
            Assert.That(text.glyph, Is.EqualTo(ArenaGlyph.CloudOff));
            Assert.That(text.attention, Is.True);
            Assert.That(text.action, Is.EqualTo("Đăng nhập"));
            StringAssert.Contains("đăng nhập để đồng bộ", text.detail);
        }

        /// <summary>Verify that offline with pending work counts it.</summary>
        [Test]
        public void OfflineWithPendingWorkCountsIt()
        {
            var text = TrainingAccessOverlay.Describe(true, 3, "ignored", false);
            StringAssert.StartsWith("3 mục chờ đồng bộ", text.detail);
            Assert.That(text.glyph, Is.EqualTo(ArenaGlyph.CloudOff));
        }

        /// <summary>Verify that signed-in with pending work offers sync.</summary>
        [Test]
        public void SignedInWithPendingWorkOffersSync()
        {
            var text = TrainingAccessOverlay.Describe(false, 2, null, true);
            Assert.That(text.title, Is.EqualTo("Đang đồng bộ tiến trình"));
            Assert.That(text.action, Is.EqualTo("Đồng bộ"));
            Assert.That(text.glyph, Is.EqualTo(ArenaGlyph.Sync));
            Assert.That(text.attention, Is.True);
            StringAssert.StartsWith("2 mục chờ xác nhận", text.detail);
        }

        /// <summary>Verify that settled state shows the last message or a default.</summary>
        [Test]
        public void SettledStateShowsTheLastMessageOrADefault()
        {
            Assert.That(TrainingAccessOverlay.Describe(false, 0, "Không thể kết nối máy chủ.", true).detail, Is.EqualTo("Không thể kết nối máy chủ."));
            var settled = TrainingAccessOverlay.Describe(false, 0, "", true);
            Assert.That(settled.detail, Is.EqualTo("Tiến trình đã đồng bộ."));
            Assert.That(settled.attention, Is.False);
        }
    }
}
