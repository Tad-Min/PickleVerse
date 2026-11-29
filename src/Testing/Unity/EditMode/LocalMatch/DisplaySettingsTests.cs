using NUnit.Framework;
using PickleVerse.Settings;
using UnityEngine;

namespace PickleVerse.LocalMatch.Tests
{
    public sealed class DisplaySettingsTests
    {
        /// <summary>Verify that defaults keep borderless startup and automatic window size.</summary>
        [Test] public void DefaultsKeepBorderlessStartupAndAutomaticWindowSize()
        {
            var data = SettingsData.Defaults();
            Assert.AreEqual(DisplayMode.Borderless, data.Display);
            Assert.AreEqual(0, data.windowWidth);
            Assert.AreEqual(0, data.windowHeight);
        }
        /// <summary>Verify behavior for preferences saved before disPlay Modes stay borderless in the display settings.</summary>
        [Test] public void PreferencesSavedBeforeDisplayModesStayBorderless()
        {
            var old = SettingsData.Defaults();
            var json = JsonUtility.ToJson(old).Replace("\"displayMode\":2,", "").Replace("\"windowWidth\":0,", "").Replace("\"windowHeight\":0,", "");
            StringAssert.DoesNotContain("displayMode", json);
            var loaded = JsonUtility.FromJson<SettingsData>(json);
            loaded.Validate();
            Assert.AreEqual(DisplayMode.Borderless, loaded.Display);
        }
        /// <summary>Verify behavior for validate repairs unknown modes and impossible window sizes in the display settings.</summary>
        [Test] public void ValidateRepairsUnknownModesAndImpossibleWindowSizes()
        {
            var data = SettingsData.Defaults();
            data.displayMode = 7;
            data.windowWidth = 320;
            data.windowHeight = 200;
            data.Validate();
            Assert.AreEqual(DisplayMode.Borderless, data.Display);
            Assert.AreEqual(0, data.windowWidth);
            Assert.AreEqual(0, data.windowHeight);

            data.displayMode = (int)DisplayMode.Windowed;
            data.windowWidth = 1600;
            data.windowHeight = 900;
            data.Validate();
            Assert.AreEqual(DisplayMode.Windowed, data.Display);
            Assert.AreEqual(new Vector2Int(1600, 900), new Vector2Int(data.windowWidth, data.windowHeight));
        }
        /// <summary>Verify behavior for full hd monitor offers the three largest Windows that fit in the display settings.</summary>
        [Test] public void FullHdMonitorOffersTheThreeLargestWindowsThatFit()
        {
            CollectionAssert.AreEqual(new[] { new Vector2Int(1280, 720), new Vector2Int(1366, 768), new Vector2Int(1600, 900) }, WindowSizes.Choices(1920, 1080));
            CollectionAssert.AreEqual(new[] { new Vector2Int(1366, 768), new Vector2Int(1600, 900), new Vector2Int(1920, 1080) }, WindowSizes.Choices(2560, 1440));
        }
        /// <summary>Verify behavior for small monitor still gets the smallest window in the display settings.</summary>
        [Test] public void SmallMonitorStillGetsTheSmallestWindow()
        {
            CollectionAssert.AreEqual(new[] { new Vector2Int(960, 540) }, WindowSizes.Choices(1024, 600));
        }
        /// <summary>Verify that resolve keeps a fitting size and otherwise uses the largest choice.</summary>
        [Test] public void ResolveKeepsAFittingSizeAndOtherwiseUsesTheLargestChoice()
        {
            Assert.AreEqual(new Vector2Int(1280, 720), WindowSizes.Resolve(1280, 720, 1920, 1080));
            Assert.AreEqual(new Vector2Int(1600, 900), WindowSizes.Resolve(0, 0, 1920, 1080));
            // A 1440p window saved on another monitor does not fit a 1080p screen.
            Assert.AreEqual(new Vector2Int(1600, 900), WindowSizes.Resolve(2560, 1440, 1920, 1080));
        }
        /// <summary>Verify that title bar is removed only from the top of the safe area.</summary>
        [Test] public void TitleBarIsRemovedOnlyFromTheTopOfTheSafeArea()
        {
            Assert.AreEqual(new Rect(0, 0, 1600, 866), DesktopWindow.Inset(new Rect(0, 0, 1600, 900), 900, 34));
            // A notch that already lowers the top edge further is kept.
            Assert.AreEqual(new Rect(0, 20, 1600, 820), DesktopWindow.Inset(new Rect(0, 20, 1600, 820), 900, 34));
            Assert.AreEqual(new Rect(0, 0, 1600, 900), DesktopWindow.Inset(new Rect(0, 0, 1600, 900), 900, 0));
        }
    }
}
