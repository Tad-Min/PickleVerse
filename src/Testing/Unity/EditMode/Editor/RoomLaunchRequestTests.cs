using NUnit.Framework;
using PickleVerse.Multiplayer;
using PickleVerse.Multiplayer.UI;
namespace PickleVerse.Tests
{
    public sealed class RoomLaunchRequestTests
    {
        /// <summary>Release the scene objects and state created by the room launch request test fixture.</summary>
        [TearDown]public void Clean(){RoomLaunchRequest.Clear();}
        /// <summary>Verify that room type survives navigation exactly once.</summary>
        [TestCase(PlayMode.Singles,RoomLaunchAction.CreateSingles)]
        [TestCase(PlayMode.Doubles,RoomLaunchAction.CreateDoubles)]
        public void RoomTypeSurvivesNavigationExactlyOnce(PlayMode mode,RoomLaunchAction expected)
        {RoomLaunchRequest.Create(mode);Assert.AreEqual(expected,RoomLaunchRequest.Consume(out var code));Assert.IsNull(code);Assert.AreEqual(RoomLaunchAction.None,RoomLaunchRequest.Consume(out code));}
        /// <summary>Verify that join normalizes shared code.</summary>
        [Test]public void JoinNormalizesSharedCode()
        {RoomLaunchRequest.Join("  abcD12 ");Assert.AreEqual(RoomLaunchAction.Join,RoomLaunchRequest.Consume(out var code));Assert.AreEqual("ABCD12",code);}
        /// <summary>Verify behavior for blank code never schedules connection in the room launch request.</summary>
        [TestCase(null)][TestCase("")][TestCase("   ")]
        public void BlankCodeNeverSchedulesConnection(string code)
        {Assert.Throws<System.ArgumentException>(()=>RoomLaunchRequest.Join(code));Assert.AreEqual(RoomLaunchAction.None,RoomLaunchRequest.Action);}
        /// <summary>Verify that ranked entry clears private intent.</summary>
        [Test]public void RankedEntryClearsPrivateIntent()
        {RoomLaunchRequest.Create(PlayMode.Doubles);RoomLaunchRequest.Clear();Assert.AreEqual(RoomLaunchAction.None,RoomLaunchRequest.Consume(out var code));Assert.IsNull(code);}
        /// <summary>Verify that invitation region survives navigation exactly once.</summary>
        [Test]public void InvitationRegionSurvivesNavigationExactlyOnce()
        {
            RoomLaunchRequest.Join("  ROOM1234 ","asia");
            Assert.AreEqual(RoomLaunchAction.Join,RoomLaunchRequest.Consume(out var code,out var region));
            Assert.AreEqual("ROOM1234",code);Assert.AreEqual("asia",region);
            Assert.AreEqual(RoomLaunchAction.None,RoomLaunchRequest.Consume(out code,out region));Assert.IsNull(region);
        }
        /// <summary>Verify that creating custom room clears previous invitation region.</summary>
        [Test]public void CreatingCustomRoomClearsPreviousInvitationRegion()
        {RoomLaunchRequest.Join("ROOM1234","eu");RoomLaunchRequest.Create(PlayMode.Doubles);RoomLaunchRequest.Consume(out _,out var region);Assert.IsNull(region);}
    }
}
