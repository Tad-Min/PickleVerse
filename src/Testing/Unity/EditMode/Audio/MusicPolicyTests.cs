using NUnit.Framework;
using PickleVerse.Audio;
using PickleVerse.Settings;
using UnityEngine;
using UnityEditor;

namespace PickleVerse.Tests
{
    public sealed class MusicPolicyTests
    {
        /// <summary>Verify behavior for only front end pages have music in the music policy.</summary>
        [TestCase("Menu",true)] [TestCase("ModeSelection",true)] [TestCase("PlayMultiplayer",true)] [TestCase("Shop",true)] [TestCase("Collection",true)]
        [TestCase("BotMatch",false)] [TestCase("MultiplayerCourt",false)] [TestCase("Training",true)] [TestCase("SampleScene",false)] [TestCase("Settings",false)] [TestCase(null,false)]
        public void OnlyFrontEndPagesHaveMusic(string scene,bool expected){Assert.That(MusicScenePolicy.Allows(scene),Is.EqualTo(expected));}
        /// <summary>Verify that only lobby has music widget.</summary>
        [TestCase("Menu",true)] [TestCase("Shop",false)] [TestCase("Collection",false)] [TestCase("ModeSelection",false)] [TestCase("PlayMultiplayer",false)] [TestCase("BotMatch",false)] [TestCase("Training",false)] [TestCase(null,false)]
        public void OnlyLobbyHasMusicWidget(string scene,bool expected){Assert.That(MusicScenePolicy.ShowsWidget(scene),Is.EqualTo(expected));}
        /// <summary>Verify that training has music only outside exercise.</summary>
        [Test]public void TrainingHasMusicOnlyOutsideExercise()
        {Assert.IsTrue(MusicScenePolicy.Allows("Training",false));Assert.IsFalse(MusicScenePolicy.Allows("Training",true));Assert.IsTrue(MusicScenePolicy.Allows("Menu",true));Assert.IsFalse(MusicScenePolicy.Allows("BotMatch",false));}
        /// <summary>Verify behavior for playlist cycles in both directions in the music policy.</summary>
        [Test] public void PlaylistCyclesInBothDirections()
        {Assert.That(MusicScenePolicy.Wrap(4,4),Is.EqualTo(0));Assert.That(MusicScenePolicy.Wrap(-1,4),Is.EqualTo(3));Assert.That(MusicScenePolicy.Wrap(0,0),Is.EqualTo(-1));}
        /// <summary>Verify that another owner cannot steal or release music modal.</summary>
        [Test] public void AnotherOwnerCannotStealOrReleaseMusicModal()
        {
            var music=new object();var other=new object();
            try{Assert.That(FrontEndModalInput.TryAcquire(music));Assert.That(FrontEndModalInput.TryAcquire(other),Is.False);FrontEndModalInput.Release(other);Assert.That(FrontEndModalInput.IsOpen);}
            finally{FrontEndModalInput.Release(music);}
            Assert.That(FrontEndModalInput.IsOpen,Is.False);
        }
        /// <summary>Verify behavior for catalog contains ten matching discs and audio in the music policy.</summary>
        [Test] public void CatalogContainsTenMatchingDiscsAndAudio()
        {
            var library=Resources.Load<MusicLibrary>("Audio/Front End Music");Assert.That(library);Assert.That(library.uiPrefab);Assert.That(library.tracks.Length,Is.EqualTo(10));
            foreach(var track in library.tracks){Assert.That(track.clip);Assert.That(track.disc);Assert.That(track.clip.channels,Is.EqualTo(2));Assert.That(track.clip.loadType,Is.EqualTo(AudioClipLoadType.Streaming));Assert.That(track.clip.length,Is.GreaterThan(140));var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(track.clip));Assert.That(importer.loadInBackground);Assert.That(importer.defaultSampleSettings.preloadAudioData,Is.False);}
        }
    }
}
