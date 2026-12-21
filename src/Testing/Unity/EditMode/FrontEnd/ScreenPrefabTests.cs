using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PickleVerse.Settings;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.Tests
{
    /// <summary>The screens around the lobby: the authored prefabs hold every piece the code fills in by name.</summary>
    public sealed class ScreenPrefabTests
    {
        const string Ui = "Assets/Prefabs/UI/", Code = "Assets/Scripts/";
        // The name is a whole literal: "Title" counts, "Tab " + i does not. Lookups in the scene itself are not part of a prefab.
        static readonly Regex Named = new Regex(@"(?<!GameObject|transform|safeArea)\.(?:Text|Label|Press|Click|Show|Find|Picture|Part|Fill|Get<[\w.]+>)\(""([^""/]+)""\s*[,)]");

        static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            return prefab;
        }
        static IEnumerable<string> Names(string path) => Load(path).GetComponentsInChildren<Transform>(true).Select(part => part.name);

        /// <summary>A piece renamed in the Editor would only fail when the screen opens, so the names are compared here.</summary>
        [TestCase("Settings/SettingsScreen.cs", "Settings Panel")]
        [TestCase("Audio/MusicUI.cs", "MusicUI/Music Player")]
        [TestCase("Shop/ShopScreen.cs|Shop/ShopPrice.cs", "Shop Panel|Collection Panel")]
        [TestCase("FrontEnd/ModeSelectionMenu.cs", "Mode Panel")]
        [TestCase("Multiplayer/UI/PlayMultiplayerPresenter.cs|Multiplayer/UI/PlayMultiplayerPresenter.PositionSwaps.cs|Multiplayer/UI/LobbyFriendsSidebar.cs", "Room Panel")]
        [TestCase("FrontEnd/PlayerProgressionMenu.cs|FrontEnd/PlayerProgressionMenu.MatchDetail.cs", "Profile Panel")]
        [TestCase("FrontEnd/OfflineSocialMenu.cs", "Social Panel")]
        [TestCase("FrontEnd/MembershipPanel.cs", "Membership Panel")]
        [TestCase("FrontEnd/ModerationOverlay.cs", "Moderation")]
        [TestCase("FrontEnd/TrainingAccessOverlay.cs", "Training Access")]
        [TestCase("Settings/GameExitPrompt.cs", "Exit Prompt")]
        [TestCase("Multiplayer/RoomInvitationsRuntime.cs", "Room Invitation")]
        [TestCase("LocalMatch/MatchHudView.cs|LocalMatch/MatchHud.cs|LocalMatch/BotMatchIntro.cs|LocalMatch/BotMatchVictory.cs|LocalMatch/BotMatch.cs|Multiplayer/MultiplayerCourtUI.cs|Multiplayer/MultiplayerCinematic.cs", "Match Hud|Match Call")]
        [TestCase("LocalMatch/MatchAnnouncements.cs", "Match Call|Match Hud")]
        [TestCase("Settings/MatchScoreboard.cs", "Match Hud")]
        [TestCase("Multiplayer/MultiplayerResultScreen.cs", "Match Summary")]
        [TestCase("Multiplayer/SurrenderPanel.cs", "Surrender")]
        [TestCase("LocalMatch/CoachingSessionView.cs", "Coaching Panel")]
        [TestCase("LocalMatch/HitGradeFeedback.cs", "Hit Grade")]
        [TestCase("LocalMatch/MobileTouchPad.cs", "Touch Controls")]
        [TestCase("Replays/ReplayView.cs", "Replay Panel")]
        [TestCase("LocalMatch/TrainingHud.cs|LocalMatch/ShotCueCard.cs|LocalMatch/DrillArt.cs", "Academy Panel")]
        [TestCase("LocalMatch/TutorialHud.cs|LocalMatch/ShotCueCard.cs", "Tutorial Panel")]
        [TestCase("FrontEnd/AccountPanelView.cs", "Login Panel")]
        [TestCase("FrontEnd/WebReplayLauncher.cs", "Notice Sheet")]
        [TestCase("Multiplayer/MatchReadyOverlay.cs", "Ready Check")]
        public void EveryPieceTheCodeNamesIsAuthored(string scripts, string prefabs)
        {
            var authored = new HashSet<string>(prefabs.Split('|').SelectMany(name => Names(Ui + name + ".prefab")));
            var asked = scripts.Split('|').SelectMany(file => Named.Matches(File.ReadAllText(Code + file)).Cast<Match>().Select(match => match.Groups[1].Value)).Distinct().ToArray();
            Assert.That(asked, Is.Not.Empty);
            Assert.That(asked.Where(name => !authored.Contains(name)), Is.Empty, "Missing from " + prefabs);
        }

        [TestCase("Tab ", 5)]
        [TestCase("Page ", 5)]
        [TestCase("Preset ", 3)]
        [TestCase("Rate ", 3)]
        [TestCase("Smoothing ", 3)]
        [TestCase("Mode ", 3)]
        [TestCase("Size ", 3)]
        [TestCase("Scheme ", 3)]
        public void SettingsHasEveryChoice(string family, int count)
        {
            var names = new HashSet<string>(Names(Ui + "Settings Panel.prefab"));
            for (int i = 1; i <= count; i++)
                Assert.That(names, Does.Contain(family + i));
        }

        /// <summary>The sliders accept the same range as the saved settings, so opening the page never changes a value.</summary>
        [TestCase("Master", 0f, 1f)]
        [TestCase("Music", 0f, 1f)]
        [TestCase("Effects", 0f, 1f)]
        [TestCase("Sharpness", .5f, 1.25f)]
        [TestCase("Touch Size", .75f, 1.4f)]
        [TestCase("Touch Clarity", .35f, 1f)]
        [TestCase("Touch Deadzone", .02f, .25f)]
        public void SettingsSliderCoversTheSavedRange(string name, float low, float high)
        {
            var slider = Load(Ui + "Settings Panel.prefab").GetComponentsInChildren<Slider>(true).Single(part => part.name == name);
            Assert.That(slider.minValue, Is.EqualTo(low).Within(.0001f));
            Assert.That(slider.maxValue, Is.EqualTo(high).Within(.0001f));
            Assert.That(slider.fillRect && slider.handleRect, Is.True);
        }

        /// <summary>Four kinds of room, each with one seat for every player it takes.</summary>
        [TestCase("Solo", 1)]
        [TestCase("Duo", 2)]
        [TestCase("Duel", 2)]
        [TestCase("Squad", 4)]
        public void RoomHasASeatForEveryPlayer(string stage, int seats)
        {
            var room = Load(Ui + "Room Panel.prefab").GetComponentsInChildren<UiParts>(true).Single(part => part.name == stage);
            for (int i = 1; i <= seats; i++)
            {
                var seat = room.Part("Seat " + i);
                foreach (string piece in new[] { "Taken", "Empty", "Name", "Portrait", "Letter", "Elo", "Rank Ball", "Host Tape", "Kick", "Swap", "Invite" })
                    Assert.IsNotNull(seat.Find(piece), $"{stage}, seat {i}: {piece}");
            }
            Assert.IsNull(room.Find("Seat " + (seats + 1)));
        }

        /// <summary>Picking one card of the mode list lays the others down.</summary>
        [Test]
        public void OneModeCardIsRaisedAtATime()
        {
            var panel = (GameObject)PrefabUtility.InstantiatePrefab(Load(Ui + "Mode Panel.prefab"));
            try
            {
                var cards = panel.GetComponentsInChildren<LiftCard>(true);
                Assert.AreEqual(4, cards.Length);
                foreach (var card in cards)
                {
                    card.Raise();
                    Assert.AreEqual(new[] { card }, cards.Where(other => other.raised).ToArray());
                    Assert.IsTrue(card.lit.All(piece => piece.activeSelf) && card.resting.All(piece => !piece.activeSelf), card.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(panel);
            }
        }

        /// <summary>
        /// A scene points at a piece of its HUD prefab by number. Rebuilding the prefab can move that number to a neighbour,
        /// and then the scene still opens without a warning, so the pieces are looked up here.
        /// </summary>
        [TestCase("Assets/Scenes/Training.unity", "TrainingHud", "panel", "Lesson List")]
        [TestCase("Assets/Scenes/Training.unity", "TrainingHud", "announcements", "Fault Tape")]
        [TestCase("Assets/Scenes/Training.unity", "TrainingDirector", "touchRoot", "Joystick")]
        [TestCase("Assets/Scenes/Tutorial.unity", "TutorialHud", "safeArea", "Lesson Sheet")]
        [TestCase("Assets/Scenes/Tutorial.unity", "TutorialHud", "touchRoot", "Joystick")]
        [TestCase("Assets/Scenes/BotMatch.unity", "MatchHud", "view", "Scoreboard")]
        [TestCase("Assets/Scenes/BotMatch.unity", "MatchHud", "touchControls", "Joystick")]
        [TestCase("Assets/Scenes/MultiplayerCourt.unity", "MultiplayerCourtUI", "view", "Scoreboard")]
        [TestCase("Assets/Scenes/MultiplayerCourt.unity", "MultiplayerCourtUI", "surrender", "Question")]
        [TestCase("Assets/Scenes/Replay.unity", "ReplayView", "safeArea", "Seek")]
        [TestCase("Assets/Scenes/UI/Login.unity", "AccountPanelView", "safeArea", "Account Card")]
        public void SceneFindsItsHud(string path, string script, string field, string piece)
        {
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var owner = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).Single(part => part && part.GetType().Name == script);
                var target = new SerializedObject(owner).FindProperty(field).objectReferenceValue;
                Assert.IsNotNull(target, script + "." + field);
                var hud = target as GameObject ?? ((Component)target).gameObject;
                Assert.That(hud.GetComponentsInChildren<Transform>(true).Select(part => part.name), Does.Contain(piece));
                if (field == "announcements")
                    Assert.IsNotNull(new SerializedObject(target).FindProperty("panel").objectReferenceValue);
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(active);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        static IEnumerable<string> Screens() => new[] { "Settings Panel", "MusicUI/Music Player", "Shop Panel", "Collection Panel", "Profile Panel", "Social Panel", "Membership Panel", "Moderation", "Training Access", "Exit Prompt", "Room Invitation", "Mode Panel", "Room Panel", "Match Hud", "Match Call", "Match Summary", "Surrender", "Coaching Panel", "Hit Grade", "Touch Controls", "Replay Panel", "Academy Panel", "Tutorial Panel", "Login Panel", "Notice Sheet" };

        /// <summary>Missing scripts, fonts and unclickable buttons are authoring slips that a compile does not show.</summary>
        [TestCaseSource(nameof(Screens))]
        public void ScreenIsComplete(string name)
        {
            var screen = Load(Ui + name + ".prefab");
            foreach (var part in screen.GetComponentsInChildren<Transform>(true))
                Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(part.gameObject), Is.Zero, part.name);
            foreach (var label in screen.GetComponentsInChildren<TMP_Text>(true))
                Assert.IsNotNull(label.font, label.name);
            foreach (var button in screen.GetComponentsInChildren<Button>(true))
                Assert.That(button.targetGraphic && button.targetGraphic.raycastTarget, Is.True, button.name);
        }

        /// <summary>Every kind of drill has its picture, and every lesson of a tier has a ball for each trial.</summary>
        [Test]
        public void AcademyDrawsEveryDrill()
        {
            var academy = Load(Ui + "Academy Panel.prefab");
            var art = academy.GetComponentInChildren<PickleVerse.LocalMatch.DrillArt>(true);
            foreach (PickleVerse.Progression.TrainingSkill skill in System.Enum.GetValues(typeof(PickleVerse.Progression.TrainingSkill)))
                Assert.That(art.entries.Count(entry => entry.skill == skill && entry.icon && entry.field.a > 0), Is.EqualTo(1), skill.ToString());
            int balls = Names(Ui + "Academy Panel.prefab").Count(name => Regex.IsMatch(name, @"^Trial \d+$"));
            Assert.That(PickleVerse.Progression.TrainingCurriculum.Lessons.Max(lesson => lesson.trials), Is.LessThanOrEqualTo(balls));
        }

        /// <summary>A missing link on the sign-in sheet or the loading screen would only show when that page opens.</summary>
        [TestCase("Assets/Prefabs/UI/Login Panel.prefab", typeof(PickleVerse.FrontEnd.AccountPanelView))]
        [TestCase("Assets/Prefabs/UI/Login Panel.prefab", typeof(PickleVerse.FrontEnd.OtpCards))]
        [TestCase("Assets/Resources/Loading/LoadingScreen.prefab", typeof(LoadingScreenView))]
        public void EveryAuthoredLinkIsFilled(string path, System.Type type)
        {
            var link = new SerializedObject(Load(path).GetComponentInChildren(type, true)).GetIterator();
            int links = 0;
            while (link.NextVisible(true))
                if (link.propertyType == SerializedPropertyType.ObjectReference && link.name != "m_Script")
                {
                    links++;
                    // The Linux Editor cannot import the films, so CI leaves them out: there the link only has to name one.
                    bool film = Application.platform == RuntimePlatform.LinuxEditor && link.type.Contains("VideoClip");
                    Assert.That(film ? link.objectReferenceEntityIdValue != EntityId.None : link.objectReferenceValue, Is.True, link.propertyPath);
                }
            Assert.That(links, Is.GreaterThan(6));
        }

        [Test]
        public void EntrancesStartAwayAndEndAtRest([Values] UiEntrance.Style style)
        {
            Assert.That(UiEntrance.Progress(style, 0), Is.EqualTo(0).Within(.001f));
            Assert.That(UiEntrance.Progress(style, 1), Is.EqualTo(1).Within(.001f));
            Assert.That(UiEntrance.Progress(style, 5), Is.EqualTo(1).Within(.001f));
        }

        [Test]
        public void RowsAreReusedAndKeepTheirOrder()
        {
            var host = new GameObject("List", typeof(RectTransform));
            try
            {
                var template = new GameObject("Row", typeof(RectTransform), typeof(UiParts));
                template.transform.SetParent(host.transform, false);
                var rows = new UiRows(template.GetComponent<UiParts>());
                Assert.IsFalse(template.activeSelf, "The authored row is only a pattern.");
                rows.Add("A");
                rows.Add("B");
                rows.Clear();
                rows.Add("C");
                Assert.AreEqual(1, rows.Count);
                Assert.AreEqual(3, host.transform.childCount, "The second list reuses the first one's rows.");
                Assert.AreEqual(new[] { "C" }, host.transform.Cast<Transform>().Where(row => row.gameObject.activeSelf).Select(row => row.name).ToArray());
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
