using NUnit.Framework;
using UnityEngine;
using PickleVerse.Multiplayer;
using LocalIntent = PickleVerse.LocalMatch.ShotIntent;
using LocalKind = PickleVerse.LocalMatch.ShotKind;
using ShotFamily = PickleVerse.LocalMatch.ShotFamily;

/// <summary>Mouse shots online: the aim of a release survives the mapping between the local and the network intent.</summary>
public sealed class MouseAimNetworkTests
{
    /// <summary>Verify that an aimed shot keeps its kind, including the lob, its target, charge and button.</summary>
    [TestCase(LocalKind.Lob, ShotFamily.Soft, .4f)]
    [TestCase(LocalKind.Volley, ShotFamily.Hard, .8f)]
    [TestCase(LocalKind.Reset, ShotFamily.Soft, 0f)]
    [TestCase(LocalKind.Smash, ShotFamily.Hard, 1f)]
    public void AimedShotSurvivesTheNetworkMapping(LocalKind kind, ShotFamily family, float charge)
    {
        var local = new LocalIntent(kind, family == ShotFamily.Hard && charge >= .6f)
        {
            aimed = true,
            target = new Vector3(-1.3f, .037f, 5.2f),
            charge = charge,
            overhold = .25f,
            family = family
        };
        var network = BotMatchGameplayService.FromLocal(local);
        Assert.IsTrue(network.aimed);
        var back = BotMatchGameplayService.ToLocal(network);
        Assert.AreEqual(kind, back.kind);
        Assert.IsTrue(back.aimed);
        Assert.AreEqual(local.target, back.target);
        Assert.AreEqual(charge, back.charge, 1e-6f);
        Assert.AreEqual(.25f, back.overhold, 1e-6f);
        Assert.AreEqual(family, back.family);
        Assert.AreEqual(local.power, back.power);
    }

    /// <summary>Verify that an aimed serve stays a serve after the authority marks the request as the serve.</summary>
    [Test]
    public void AimedServeMapsToTheServeKind()
    {
        var local = new LocalIntent(LocalKind.Serve) { aimed = true, family = ShotFamily.Soft, charge = .5f, target = new Vector3(-1.5f, .037f, 4.6f) };
        var network = BotMatchGameplayService.FromLocal(local);
        Assert.AreEqual(ShotKind.Groundstroke, network.kind, "A serve request travels as a groundstroke, as with the keys.");
        network.kind = ShotKind.Serve;
        Assert.AreEqual(LocalKind.Serve, BotMatchGameplayService.ToLocal(network).kind);
    }

    /// <summary>Verify that a key shot is unchanged by the aim fields.</summary>
    [Test]
    public void KeyShotIsNotAimed()
    {
        var network = BotMatchGameplayService.FromLocal(new LocalIntent(LocalKind.Drop, false, true));
        Assert.IsFalse(network.aimed);
        var back = BotMatchGameplayService.ToLocal(network);
        Assert.AreEqual(LocalKind.Drop, back.kind);
        Assert.IsFalse(back.aimed);
        Assert.IsTrue(back.cross);
    }
}
