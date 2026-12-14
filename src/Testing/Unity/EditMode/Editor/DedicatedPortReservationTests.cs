using System.Net;
using NUnit.Framework;
using PickleVerse.Multiplayer;

public sealed class DedicatedPortReservationTests
{
    /// <summary>Verify that a range or a single port is read, and malformed values are not.</summary>
    [TestCase("3669-4168", 3669, 4168)]
    [TestCase(" 3669 - 3673 ", 3669, 3673)]
    [TestCase("3669", 3669, 3669)]
    public void RangesAreRead(string value, int first, int last)
    {
        Assert.That(DedicatedPortReservation.TryParseRange(value, out ushort a, out ushort b), Is.True);
        Assert.That((int)a, Is.EqualTo(first));
        Assert.That((int)b, Is.EqualTo(last));
    }

    /// <summary>Verify that empty, reversed, zero and out-of-range values are rejected.</summary>
    [TestCase(null)] [TestCase("")] [TestCase("4168-3669")] [TestCase("0-10")] [TestCase("3669-70000")] [TestCase("abc")]
    public void MalformedRangesAreRejected(string value) =>
        Assert.That(DedicatedPortReservation.TryParseRange(value, out _, out _), Is.False);

    /// <summary>Verify that two workers claim different ports and a released port can be claimed again.</summary>
    [Test]
    public void WorkersClaimDifferentPortsUntilReleased()
    {
        const ushort first = 47211, last = 47219;
        using var a = DedicatedPortReservation.Claim(first, last, IPAddress.Loopback);
        Assert.That(a, Is.Not.Null);
        using (var b = DedicatedPortReservation.Claim(first, last, IPAddress.Loopback))
        {
            Assert.That(b, Is.Not.Null);
            Assert.That(b.Port, Is.Not.EqualTo(a.Port), "A second worker must not take the first worker's port.");
            ushort freed = b.Port;
            b.Dispose();
            using var c = DedicatedPortReservation.Claim(freed, freed, IPAddress.Loopback);
            Assert.That(c?.Port, Is.EqualTo(freed), "A released port is free again.");
        }
    }

    /// <summary>Verify that a range whose ports are all claimed returns null instead of sharing a port.</summary>
    [Test]
    public void FullRangeReturnsNull()
    {
        const ushort first = 47231, last = 47232;
        using var a = DedicatedPortReservation.Claim(first, last, IPAddress.Loopback);
        using var b = DedicatedPortReservation.Claim(first, last, IPAddress.Loopback);
        Assert.That(new[] { a?.Port, b?.Port }, Is.EquivalentTo(new ushort?[] { first, last }));
        Assert.That(DedicatedPortReservation.Claim(first, last, IPAddress.Loopback), Is.Null, "Every port of the range is taken.");
    }
}
