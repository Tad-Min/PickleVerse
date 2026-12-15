using System.Net;
using NUnit.Framework;
using PickleVerse.Multiplayer;

public sealed class DedicatedPublicAddressTests
{
    /// <summary>Verify that a host, a host with a port and an IPv4 with a port are accepted.</summary>
    [TestCase("tad-min.io.vn", "tad-min.io.vn", 3669)]
    [TestCase(" tad-min.io.vn:4000 ", "tad-min.io.vn", 4000)]
    [TestCase("203.0.113.5:3669", "203.0.113.5", 3669)]
    public void HostAndOptionalPortAreAccepted(string value, string host, int port)
    {
        Assert.That(DedicatedPublicAddress.TryParse(value, 3669, out string parsedHost, out ushort parsedPort), Is.True);
        Assert.That(parsedHost, Is.EqualTo(host));
        Assert.That(parsedPort, Is.EqualTo(port));
    }

    /// <summary>Verify that empty, malformed and IPv6 values keep Fusion's own address discovery.</summary>
    [TestCase(null)] [TestCase("")] [TestCase("   ")] [TestCase("host:0")] [TestCase("host:70000")]
    [TestCase("host:abc")] [TestCase(":3669")] [TestCase("::1")] [TestCase("a b")]
    public void MalformedValuesAreRejected(string value)
    {
        Assert.That(DedicatedPublicAddress.TryParse(value, 3669, out _, out _), Is.False);
        Assert.That(DedicatedPublicAddress.ResolveAsync(value, 3669).GetAwaiter().GetResult(), Is.Null);
    }

    /// <summary>Verify that a public IPv4 literal is announced with the published port, and loopback never is.</summary>
    [Test]
    public void Ipv4LiteralResolvesWithoutDns()
    {
        Assert.That(DedicatedPublicAddress.ResolveAsync("203.0.113.5:4000", 3669).GetAwaiter().GetResult(),
            Is.EqualTo(((string, ushort)?)("203.0.113.5", (ushort)4000)));
        Assert.That(DedicatedPublicAddress.ResolveAsync("127.0.0.1", 3669).GetAwaiter().GetResult(), Is.Null);
    }

    /// <summary>Verify that the first public IPv4 of a resolved host is chosen.</summary>
    [Test]
    public void FirstPublicIpv4IsChosen()
    {
        var picked = DedicatedPublicAddress.PickIPv4(new[]
        {
            IPAddress.Parse("2001:db8::1"), IPAddress.Loopback, IPAddress.Parse("198.51.100.7"), IPAddress.Parse("203.0.113.9")
        });
        Assert.That(picked, Is.EqualTo(IPAddress.Parse("198.51.100.7")));
        Assert.That(DedicatedPublicAddress.PickIPv4(new[] { IPAddress.IPv6Loopback }), Is.Null);
        Assert.That(DedicatedPublicAddress.PickIPv4(null), Is.Null);
    }
}
