// Mục đích tệp: kiểm thử màn xác nhận trận: nhịp khớp với phim, luật xếp chỗ, đồng hồ, phim và tiếng gắn trong prefab.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Collections.Generic;
using NUnit.Framework;
using PickleVerse.Multiplayer;
using PickleVerse.Settings;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using L = PickleVerse.Multiplayer.ReadyCheckTimeline;

namespace PickleVerse.Tests.Multiplayer
{
    /// <summary>The interface lands on the beats of the film, inside the grace the server gives before the confirmation.</summary>
    public sealed class ReadyCheckTimelineTests
    {
        [Test]
        public void TheIntroFitsInTheServersGrace()
        {
            Assert.That(MatchReadyOverlay.IntroSeconds, Is.InRange(3f, 4f), "Matchmaking:ReadyIntroSeconds is 4");
            Assert.That(L.Intro, Is.EqualTo(104 / 30f).Within(1e-5f), "104 frames of the trailer cut");
            Assert.That(L.FilmSeconds, Is.GreaterThanOrEqualTo(L.Intro + 10), "the film never loops inside the 10 s confirmation");
        }

        [Test]
        public void PiecesLandInOrderAndSettle()
        {
            Assert.That(new[] { L.Title, L.Mine, L.Theirs, L.Clock, L.Buttons }, Is.Ordered.Ascending);
            float done = MatchReadyOverlay.IntroSeconds + .05f;
            Assert.That(L.TitleScale(done), Is.EqualTo(1).Within(1e-4f));
            Assert.That(L.TitleAlpha(done), Is.EqualTo(1));
            Assert.That(L.CardAway(done, L.Theirs + L.Pair), Is.EqualTo(0).Within(1e-4f));
            Assert.That(L.RiseAway(done, L.Buttons), Is.EqualTo(0).Within(1e-4f));
            Assert.That(L.TitleScale(L.Title + L.TitleSlam * .2f), Is.GreaterThan(1.1f), "the title slams down from large");
            Assert.That(L.CardAway(L.Mine, L.Mine), Is.EqualTo(1));
            Assert.That(L.Shake(L.Title + .17f + 2, 0).magnitude, Is.LessThan(.01f), "every shake dies away");
        }

        [Test]
        public void ACardTurnsOverOnceAndSwells()
        {
            const float at = 5;
            Assert.That(L.FlipWidth(at - .01f, at), Is.EqualTo(1));
            Assert.That(L.FlipWidth(at + L.Flip / 2, at), Is.LessThan(.05f), "edge-on halfway");
            Assert.IsFalse(L.Flipped(at + L.Flip * .4f, at));
            Assert.IsTrue(L.Flipped(at + L.Flip * .6f, at), "the face changes while the card is edge-on");
            Assert.That(L.FlipWidth(at + L.Flip, at), Is.EqualTo(1));
            Assert.That(L.FlipPop(at + L.Flip + L.Pop * .4f, at), Is.GreaterThan(1.01f));
            Assert.That(L.FlipPop(at + L.Flip + L.Pop, at), Is.EqualTo(1));
            Assert.That(L.DigitHeight(0), Is.EqualTo(1)); Assert.That(L.DigitHeight(.07f), Is.LessThan(.05f)); Assert.That(L.DigitHeight(.2f), Is.EqualTo(1));
        }

        [Test]
        public void TheFinaleLeavesLandsFlashesAndGoesDark()
        {
            const float a = 9;
            Assert.That(L.Leaving(a - .1f, a), Is.EqualTo(0)); Assert.That(L.Leaving(a + L.Leave + 1e-3f, a), Is.EqualTo(1).Within(1e-4f));
            Assert.That(L.Leaving(20, -1), Is.EqualTo(0), "no finale without everyone ready");
            Assert.That(L.GoAlpha(a + L.GoAt - .01f, a), Is.EqualTo(0)); Assert.That(L.GoScale(a + L.GoAt + L.GoSlam, a), Is.EqualTo(1).Within(1e-4f));
            Assert.That(L.FlashWhite(a + L.FlashAt + .15f, a), Is.EqualTo(1).Within(1e-4f)); Assert.That(L.FlashDark(a + L.Dark, a), Is.EqualTo(1).Within(1e-4f));
            Assert.That(L.FlashWhite(a + L.Dark, a), Is.EqualTo(0));
        }
    }

    /// <summary>The prefab holds the approved films, sounds and portraits; the films are sharp 1080p at 30 frames a second.</summary>
    public sealed class ReadyCheckMediaTests
    {
        const string Prefab = "Assets/Prefabs/UI/Ready Check.prefab";

        [Test]
        public void ThePrefabIsInTheThemeAndAboveTheLobby()
        {
            var theme = Resources.Load<ScreenUiTheme>("ScreenUiTheme");
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), theme.readyCheck);
            var canvas = theme.readyCheck.GetComponent<Canvas>();
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
            Assert.That(canvas.sortingOrder, Is.GreaterThan(1000).And.LessThan(32000), "above the room and invitations, under the loading screen");
            foreach (var raw in theme.readyCheck.GetComponentsInChildren<RawImage>(true)) Assert.IsFalse(raw.raycastTarget, raw.name);
        }

        [Test]
        public void TheFilmsAndSoundsAreThere()
        {
            var media = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab).GetComponent<ReadyCheckMedia>();
            Assert.IsTrue(media.introSound && media.finaleSound && media.malePortrait && media.femalePortrait);
            Assert.That(media.introSound.length, Is.GreaterThanOrEqualTo(L.Intro), "the intro's sounds last as long as its cut");
            Assert.That(media.finaleSound.length, Is.GreaterThanOrEqualTo(L.Finale));
            Assert.That(media.introSound.channels, Is.EqualTo(2), "the lamps are heard left and right");
            // The Linux Editor of the CI cannot import H.264, so the films are left out of its checkout (as the other films).
            if (Application.platform == RuntimePlatform.LinuxEditor)
            {
                var links = new SerializedObject(media);
                Assert.AreNotEqual(EntityId.None, links.FindProperty("intro").objectReferenceEntityIdValue);
                Assert.AreNotEqual(EntityId.None, links.FindProperty("finale").objectReferenceEntityIdValue);
                return;
            }
            foreach (var clip in new[] { media.intro, media.finale })
            {
                Assert.IsTrue(clip, "film");
                Assert.AreEqual(1920u, clip.width, clip.name); Assert.AreEqual(1080u, clip.height, clip.name);
                Assert.That(clip.frameRate, Is.EqualTo(30).Within(.01), clip.name);
                Assert.That(clip.audioTrackCount, Is.EqualTo(0), "sounds are clips of their own, at the effects volume");
            }
            Assert.That(media.intro.length, Is.GreaterThanOrEqualTo(L.FilmSeconds - .05f));
            Assert.That(media.finale.length, Is.GreaterThanOrEqualTo(L.Finale - .05f));
        }
    }

    public sealed class MatchReadyOverlayRulesTests
    {
        /// <summary>Create the ready check seat for match ready overlay rules test fixture.</summary>
        static ReadyCheckSeat Seat(string id, int team, bool ready = false) => new ReadyCheckSeat { id = id, name = id, team = team, ready = ready };

        /// <summary>
        /// Verify behavior for doubles put the local team left with the local player first in the match ready
        /// overlay rules.
        /// </summary>
        [Test]
        public void DoublesPutTheLocalTeamLeftWithTheLocalPlayerFirst()
        {
            var seats = new List<ReadyCheckSeat> { Seat("a", 1), Seat("b", 0), Seat("me", 1), Seat("c", 0) };
            var left = new List<ReadyCheckSeat>();
            var right = new List<ReadyCheckSeat>();
            MatchReadyOverlay.Arrange(seats, "me", left, right);
            Assert.That(left.ConvertAll(s => s.id), Is.EqualTo(new[] { "me", "a" }));
            Assert.That(right.ConvertAll(s => s.id), Is.EqualTo(new[] { "b", "c" }));
        }

        /// <summary>Verify behavior for singles show one player per side in the match ready overlay rules.</summary>
        [Test]
        public void SinglesShowOnePlayerPerSide()
        {
            var seats = new List<ReadyCheckSeat> { Seat("me", 0), Seat("rival", 1) };
            var left = new List<ReadyCheckSeat>();
            var right = new List<ReadyCheckSeat>();
            MatchReadyOverlay.Arrange(seats, "me", left, right);
            Assert.That(left.Count, Is.EqualTo(1));
            Assert.That(right.Count, Is.EqualTo(1));
            Assert.That(right[0].id, Is.EqualTo("rival"));
        }

        /// <summary>The line under the clock counts whole seconds up and follows the decision.</summary>
        [Test]
        public void TheHintCountsWholeSecondsUpAndFollowsTheDecision()
        {
            Assert.That(MatchReadyOverlay.HintText(7.2f, false, false, true, false), Is.EqualTo("TỰ HỦY SAU 08 GIÂY"));
            Assert.That(MatchReadyOverlay.HintText(0, false, false, true, false), Is.EqualTo("TỰ HỦY SAU 00 GIÂY"));
            Assert.That(MatchReadyOverlay.HintText(3, true, false, false, false), Is.EqualTo("CHỜ MỌI NGƯỜI XÁC NHẬN"));
            Assert.That(MatchReadyOverlay.HintText(3, false, true, false, false), Is.EqualTo("ĐANG GỬI…"));
            Assert.That(MatchReadyOverlay.HintText(3, true, false, false, true), Is.EqualTo("MỌI NGƯỜI ĐÃ SẴN SÀNG"));
        }

        /// <summary>Verify that controls wait for the intro when the server grants grace.</summary>
        [Test]
        public void ControlsWaitForTheIntroWhenTheServerGrantsGrace()
        {
            float intro = MatchReadyOverlay.IntroSeconds;
            Assert.That(intro, Is.GreaterThan(L.Title), "buttons come after the title");
            // server window = 4 s grace + 10 s confirmation, read ~0.2 s after it opened
            Assert.That(MatchReadyOverlay.ControlsDelay(13.8f, 10, intro, false), Is.EqualTo(intro).Within(1e-4f));
            // the countdown then starts full
            Assert.That(MatchReadyOverlay.VisibleSeconds(13.8f - intro, 10), Is.EqualTo(10).Within(1e-4f));
        }

        /// <summary>Verify behavior for controls never eat into decision time in the match ready overlay rules.</summary>
        [Test]
        public void ControlsNeverEatIntoDecisionTime()
        {
            float intro = MatchReadyOverlay.IntroSeconds;
            Assert.That(MatchReadyOverlay.ControlsDelay(10, 10, intro, false), Is.EqualTo(0), "no grace from the server: show at once");
            Assert.That(MatchReadyOverlay.ControlsDelay(11.2f, 10, intro, false), Is.EqualTo(1.2f).Within(1e-4f), "late arrival: only the grace left");
            Assert.That(MatchReadyOverlay.ControlsDelay(14, 10, intro, true), Is.EqualTo(0), "already accepted");
            Assert.That(MatchReadyOverlay.VisibleSeconds(2.5f, 10), Is.EqualTo(2.5f));
            Assert.That(MatchReadyOverlay.VisibleSeconds(-1, 10), Is.EqualTo(0));
        }

        /// <summary>Verify that default avatar uses the first letter.</summary>
        [Test]
        public void DefaultAvatarUsesTheFirstLetter()
        {
            Assert.That(MatchReadyOverlay.Initial("smashKing"), Is.EqualTo("S"));
            Assert.That(MatchReadyOverlay.Initial("  đạt"), Is.EqualTo("Đ"));
            Assert.That(MatchReadyOverlay.Initial(""), Is.EqualTo("?"));
        }

        /// <summary>Verify that snapshot counts ready players.</summary>
        [Test]
        public void SnapshotCountsReadyPlayers()
        {
            var snapshot = new ReadyCheckSnapshot();
            snapshot.seats.Add(Seat("a", 0, true));
            snapshot.seats.Add(Seat("b", 1));
            Assert.That(snapshot.ReadyCount, Is.EqualTo(1));
            Assert.That(snapshot.AllReady, Is.False);
            snapshot.seats[1].ready = true;
            Assert.That(snapshot.AllReady, Is.True);
        }
    }
}
