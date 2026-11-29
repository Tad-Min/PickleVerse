using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using PickleVerse.Multiplayer;

namespace PickleVerse.Tests
{
    public class MatchEnvironmentPayloadTests
    {
        /// <summary>Return the roster for match environment payload test fixture.</summary>
        static MatchRoster Roster()=>new MatchRoster{matchId="lighting-qa",region="asia",mode=PlayMode.Singles,custom=true,members=new List<RoomMember>{new RoomMember{id="host",team=0},new RoomMember{id="guest",team=1}}};

        /// <summary>Verify that host choice survives roster snapshot without changing room.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void HostChoiceSurvivesRosterSnapshotWithoutChangingRoom(bool night)
        {
            var room=Roster();room.night=!night;
            var client=JsonConvert.DeserializeObject<MatchRoster>(JsonConvert.SerializeObject(room.WithEnvironment(night)));
            Assert.That(client.night,Is.EqualTo(night));Assert.That(room.night,Is.EqualTo(!night));
            Assert.That(client.IsValid(),Is.True);Assert.That(client.matchId,Is.EqualTo(room.matchId));Assert.That(client.members.Count,Is.EqualTo(2));
        }
        /// <summary>Verify that roster without environment remains compatible and defaults to day.</summary>
        [Test]
        public void RosterWithoutEnvironmentRemainsCompatibleAndDefaultsToDay()
        {
            var client=JsonConvert.DeserializeObject<MatchRoster>("{\"matchId\":\"old-match\",\"mode\":1,\"custom\":true,\"members\":[{\"id\":\"a\",\"team\":0},{\"id\":\"b\",\"team\":1}]}");
            Assert.That(client.night,Is.False);Assert.That(client.IsValid(),Is.True);
            Assert.That(client.venue,Is.EqualTo(CourtVenue.Professional));
        }
        /// <summary>Verify behavior for every client receives the host venue in the match environment payload.</summary>
        [TestCase(CourtVenue.Professional, false)]
        [TestCase(CourtVenue.Professional, true)]
        [TestCase(CourtVenue.LowPoly, false)]
        [TestCase(CourtVenue.LowPoly, true)]
        public void EveryClientReceivesTheHostVenue(CourtVenue venue,bool night)
        {
            var room=Roster();room.venue=venue==CourtVenue.LowPoly?CourtVenue.Professional:CourtVenue.LowPoly;
            var selected=room.WithEnvironment(night,venue);
            for(int i=0;i<4;i++)
            {
                var client=JsonConvert.DeserializeObject<MatchRoster>(JsonConvert.SerializeObject(selected));
                Assert.That(client.venue,Is.EqualTo(venue));Assert.That(client.night,Is.EqualTo(night));Assert.That(client.IsValid(),Is.True);
            }
            Assert.That(room.venue,Is.Not.EqualTo(venue));
            Assert.That(selected.WithEnvironment(!night).venue,Is.EqualTo(venue));
        }
    }
}
