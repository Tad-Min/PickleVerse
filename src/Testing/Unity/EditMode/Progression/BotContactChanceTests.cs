using System;
using NUnit.Framework;
using PickleVerse.Progression;

public sealed class BotContactChanceTests
{
    sealed class CountingRandom : Random
    {
        public int calls;
        readonly double value;
        /// <summary>Create the counting random with its initial state.</summary>
        public CountingRandom(double value) { this.value=value; }
        /// <summary>Return the next double for counting random.</summary>
        public override double NextDouble() { calls++; return value; }
    }

    /// <summary>Verify that seeded contact distribution uses bot Elo.</summary>
    [TestCase(0,25)] [TestCase(100,25)] [TestCase(220,26)]
    [TestCase(9000,99)] [TestCase(9100,100)] [TestCase(100000,100)]
    public void SeededContactDistributionUsesBotElo(int elo,int percent)
    {
        var random=new Random(20261013); var chance=new BotContactChance(); int hits=0;
        for(int stroke=0;stroke<10000;stroke++) if(chance.Resolve(random,elo,stroke)) hits++;
        Assert.That(hits,Is.InRange(percent*100-130,Math.Min(10000,percent*100+130)));
        if(percent==100) Assert.That(hits,Is.EqualTo(10000));
    }

    /// <summary>Verify that contact threshold is strict.</summary>
    [TestCase(.259999,true)] [TestCase(.26,false)]
    public void ContactThresholdIsStrict(double value,bool hit)
    { Assert.That(new BotContactChance().Resolve(new CountingRandom(value),220,0),Is.EqualTo(hit)); }

    /// <summary>Verify that same ball cannot reroll across ticks or repeated swings.</summary>
    [TestCase(.1,true)] [TestCase(.8,false)]
    public void SameBallCannotRerollAcrossTicksOrRepeatedSwings(double value,bool hit)
    {
        var random=new CountingRandom(value); var chance=new BotContactChance();
        for(int tick=0;tick<1200;tick++) Assert.That(chance.Resolve(random,220,3),Is.EqualTo(hit));
        Assert.That(random.calls,Is.EqualTo(1)); Assert.That(chance.Missed(3),Is.EqualTo(!hit));
        Assert.That(chance.Missed(4),Is.False);
        chance.Resolve(random,220,4); Assert.That(random.calls,Is.EqualTo(2));
    }

    /// <summary>Verify that new rally can resolve reused stroke number.</summary>
    [Test] public void NewRallyCanResolveReusedStrokeNumber()
    {
        var random=new CountingRandom(.8); var chance=new BotContactChance();
        chance.Resolve(random,220,0); chance.Reset();
        Assert.That(chance.HasDecision(0),Is.False); Assert.That(chance.Missed(0),Is.False);
        chance.Resolve(random,9100,0); Assert.That(random.calls,Is.EqualTo(2)); Assert.That(chance.Missed(0),Is.False);
    }

    /// <summary>Verify behavior for serves never whiff at any rating in the bot contact chance.</summary>
    [TestCase(0)] [TestCase(100)] [TestCase(500)] [TestCase(2000)] [TestCase(9100)]
    public void ServesNeverWhiffAtAnyRating(int elo)
    {
        var random=new CountingRandom(.999999); var chance=new BotContactChance();
        for(int rally=0;rally<1000;rally++)
        {
            chance.Reset();
            for(int tick=0;tick<5;tick++)
                Assert.That(chance.Resolve(random,elo,0,isServe:true),Is.True);
            Assert.That(chance.Missed(0),Is.False);
        }
        Assert.That(random.calls,Is.Zero);
    }

    /// <summary>Verify return after serve still uses rating and one decision per stroke for the bot contact chance.</summary>
    [Test] public void ReturnAfterServeStillUsesRatingAndOneDecisionPerStroke()
    {
        var random=new CountingRandom(.99); var chance=new BotContactChance();
        Assert.That(chance.Resolve(random,100,0,isServe:true),Is.True);
        for(int tick=0;tick<1200;tick++)
            Assert.That(chance.Resolve(random,100,1),Is.False);
        Assert.That(random.calls,Is.EqualTo(1));
        Assert.That(chance.Missed(1),Is.True);
    }

    /// <summary>Verify that serve cannot reuse a cached miss.</summary>
    [Test] public void ServeCannotReuseACachedMiss()
    {
        var random=new CountingRandom(.99); var chance=new BotContactChance();
        Assert.That(chance.Resolve(random,100,0),Is.False);
        Assert.That(chance.Resolve(random,100,0,isServe:true),Is.True);
        Assert.That(chance.Missed(0),Is.False);
        Assert.That(random.calls,Is.EqualTo(1));
    }
}
