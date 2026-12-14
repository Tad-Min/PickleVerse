using Fusion;
using NUnit.Framework;
using PickleVerse.Multiplayer;

public sealed class DedicatedTickRateTests
{
    /// <summary>Verify that dedicated matches tick and send at 64 Hz in both directions.</summary>
    [Test]
    public void DedicatedMatchesSendAt64Hz()
    {
        var resolved = TickRate.Resolve(PhotonSession.DedicatedTickRate);
        Assert.That((resolved.Client, resolved.ClientSend, resolved.Server, resolved.ServerSend), Is.EqualTo((64, 64, 64, 64)));
    }

    /// <summary>Verify that only dedicated sessions get the faster rates; shared rooms keep the project setting.</summary>
    [Test]
    public void OnlyDedicatedSessionsChangeTheRate()
    {
        var dedicated = TickRate.Resolve(PhotonSession.ConfigForSession(true).Simulation.TickRateSelection);
        Assert.That(dedicated.ServerSend, Is.EqualTo(64));
        var shared = PhotonSession.ConfigForSession(false).Simulation.TickRateSelection;
        var project = NetworkProjectConfig.Global.Simulation.TickRateSelection;
        Assert.That((shared.Client, shared.ClientSendInterval, shared.ServerSendInterval),
            Is.EqualTo((project.Client, project.ClientSendInterval, project.ServerSendInterval)));
    }
}
