using NUnit.Framework;
using PickleVerse.Multiplayer;

public sealed class SwingLeadTests
{
    /// <summary>Verify that the lead is the round trip plus the view allowance, bounded, and 0 without a round trip.</summary>
    [TestCase(.034, .134f)] [TestCase(.16, .25f)] [TestCase(0, 0f)] [TestCase(-1, 0f)] [TestCase(double.NaN, 0f)]
    public void LeadFollowsTheRoundTrip(double rtt, float expected) =>
        Assert.That(SwingLead.Lead(rtt), Is.EqualTo(expected).Within(1e-5f));

    /// <summary>Verify that a lead lets the authority plan contacts sooner than a full swing, never closer than two steps.</summary>
    [TestCase(0f, .10f)] [TestCase(.05f, .05f)] [TestCase(.134f, 2f / 120)] [TestCase(.25f, 2f / 120)]
    public void EarliestContactShrinksWithTheLead(float lead, float expected) =>
        Assert.That(SwingLead.EarliestContact(lead), Is.EqualTo(expected).Within(1e-5f));

    /// <summary>Verify that a scheduled swing meets the ball exactly when it arrives, starting at most the lead in.</summary>
    [TestCase(.03f, .134f)] [TestCase(.09f, .134f)] [TestCase(.25f, .134f)] [TestCase(.45f, .134f)] [TestCase(.20f, 0f)]
    public void ScheduledContactArrivesWithTheBall(float remaining, float lead)
    {
        const float drive = .433f;
        var (contactDelay, elapsed) = SwingLead.Schedule(remaining, lead, drive);
        Assert.That(contactDelay - elapsed, Is.EqualTo(remaining).Within(1e-5f), "Contact comes when the ball does.");
        Assert.That(elapsed, Is.InRange(0f, lead));
        Assert.That(contactDelay, Is.InRange(SwingLead.ShortestSwing, drive + .08f));
    }

    /// <summary>Verify that a ball later than the longest swing keeps today's behaviour: a full swing from rest.</summary>
    [Test]
    public void LateBallKeepsAFullSwingFromRest()
    {
        var (contactDelay, elapsed) = SwingLead.Schedule(.70f, .134f, .433f);
        Assert.That(contactDelay, Is.EqualTo(.513f).Within(1e-5f));
        Assert.That(elapsed, Is.Zero);
    }
}
