using NUnit.Framework;
using PickleVerse.Rules;
using PickleVerse.LocalMatch;
using UnityEngine;

namespace PickleVerse.Tests
{
    public class SinglesMatchTests
    {
        /// <summary>Create the court point for singles match test fixture.</summary>
        static CourtPoint P(float x, float z, float y = .7f) => new CourtPoint(x,y,z);
        /// <summary>Return the served for singles match test fixture.</summary>
        static SinglesRules Served()
        {
            var r = new SinglesRules(); r.PrepareServe(-1);
            Assert.AreEqual(Fault.None,r.Serve(0,P(1.2f,-7.2f),P(1.5f,-7.2f),P(1.4f,-6.9f),1)); return r;
        }
        /// <summary>Record an out fault, commit the rally, and prepare the next serve in the fixture.</summary>
        static void Lose(SinglesRules r,int loser) { r.Fail(loser,Fault.Out); r.CommitRally(); r.PrepareServe(-1); }
        /// <summary>Verify that serve kitchen line is fault.</summary>
        [Test] public void ServeKitchenLineIsFault() { var r=Served(); Assert.AreEqual(Fault.ServeShort,r.Bounce(P(-1,Court.Kitchen))); }
        /// <summary>Verify that baseline and sideline are in.</summary>
        [Test] public void BaselineAndSidelineAreIn() { var r=Served(); Assert.AreEqual(Fault.None,r.Bounce(P(-Court.HalfWidth,Court.HalfLength))); }
        /// <summary>Verify that wrong diagonal is fault.</summary>
        [Test] public void WrongDiagonalIsFault() { var r=Served(); Assert.AreEqual(Fault.ServeWrongCourt,r.Bounce(P(1,4))); }
        /// <summary>Verify that serve on baseline is foot fault.</summary>
        [Test] public void ServeOnBaselineIsFootFault() { var r=new SinglesRules();r.PrepareServe(-1); Assert.AreEqual(Fault.ServeFoot,r.Serve(0,P(1,-Court.HalfLength),P(1.4f,-7),P(1,-7),1)); }
        /// <summary>Verify that serve at ten seconds is allowed but after ten is not.</summary>
        [Test] public void ServeAtTenSecondsIsAllowedButAfterTenIsNot() { var r=new SinglesRules();r.PrepareServe(-1); Assert.AreEqual(Fault.ServeTimeout,r.Serve(0,P(1,-7.2f),P(1.4f,-7.2f),P(1,-7),10.001f)); }
        /// <summary>Verify that high serve contact is illegal.</summary>
        [Test] public void HighServeContactIsIllegal() { var r=new SinglesRules();r.PrepareServe(-1); Assert.AreEqual(Fault.ServeMotion,r.Serve(0,P(1,-7.2f),P(1.4f,-7.2f),P(1,-7,1.3f),1)); }
        /// <summary>Verify return cannot volley for the singles match.</summary>
        [Test] public void ReturnCannotVolley() { var r=Served();Assert.AreEqual(Fault.TwoBounce,r.Hit(1,P(-1,3),false)); }
        /// <summary>Verify that third shot must bounce too.</summary>
        [Test] public void ThirdShotMustBounceToo() { var r=Served();r.Bounce(P(-1,4));r.Hit(1,P(-1,4),false);Assert.AreEqual(Fault.TwoBounce,r.Hit(0,P(1,-4),false)); }
        /// <summary>Open the rally.</summary>
        static SinglesRules OpenRally() { var r=Served();r.Bounce(P(-1,4));r.Hit(1,P(-1,4),false);r.Bounce(P(1,-4));r.Hit(0,P(1,-4),false);return r; }
        /// <summary>Verify that volley kitchen fault but bounced dink is legal.</summary>
        [Test] public void VolleyKitchenFaultButBouncedDinkIsLegal() { var r=OpenRally();Assert.AreEqual(Fault.KitchenVolley,r.Hit(1,P(1,1.7f),true));r=OpenRally();r.Bounce(P(1,1.7f));Assert.AreEqual(Fault.None,r.Hit(1,P(1,1.7f),true)); }
        /// <summary>Verify behavior for kitchen momentum overrides dead ball before score in the singles match.</summary>
        [Test] public void KitchenMomentumOverridesDeadBallBeforeScore() { var r=OpenRally();r.Hit(1,P(-1,3),false);r.Fail(0,Fault.DoubleBounce);r.Fail(1,Fault.KitchenMomentum,true);r.CommitRally();Assert.AreEqual(1,r.Points[0]); }
        /// <summary>Verify that receiver winning only changes serve.</summary>
        [Test] public void ReceiverWinningOnlyChangesServe() { var r=Served();r.Fail(0,Fault.Out);r.CommitRally();Assert.AreEqual(1,r.Server);Assert.AreEqual(0,r.Points[1]); }
        /// <summary>Verify that missed serve loses serve without creating a stroke.</summary>
        [Test] public void MissedServeLosesServeWithoutCreatingAStroke()
        {
            var r=new SinglesRules(); r.PrepareServe(-1); r.Fail(0,Fault.ServeMiss); r.CommitRally();
            Assert.That(r.Stroke,Is.Zero); Assert.That(r.LastHitter,Is.EqualTo(-1));
            Assert.That(r.Server,Is.EqualTo(1)); Assert.That(r.Points[0]+r.Points[1],Is.Zero);
        }
        /// <summary>Verify that server winning scores and stays server.</summary>
        [Test] public void ServerWinningScoresAndStaysServer() { var r=Served();r.Fail(1,Fault.Out);r.CommitRally();Assert.AreEqual(0,r.Server);Assert.AreEqual(1,r.Points[0]); }
        /// <summary>Verify behavior for second bounce outside still faults receiver in the singles match.</summary>
        [Test] public void SecondBounceOutsideStillFaultsReceiver() { var r=Served();r.Bounce(P(-1,5));Assert.AreEqual(Fault.DoubleBounce,r.Bounce(P(-9,12)));Assert.AreEqual(1,r.FaultPlayer); }
        /// <summary>Verify that eleven ten does not win and twelve ten does.</summary>
        [Test] public void ElevenTenDoesNotWinAndTwelveTenDoes() { var r=new SinglesRules();r.PrepareServe(-1);for(int i=0;i<10;i++)Lose(r,1);Lose(r,0);for(int i=0;i<10;i++)Lose(r,0);Lose(r,1);Lose(r,1);Assert.IsFalse(r.GameFinished);Lose(r,1);Assert.IsTrue(r.GameFinished);Assert.AreEqual(12,r.Points[0]); }
        /// <summary>Verify that match requires two game wins.</summary>
        [Test] public void MatchRequiresTwoGameWins() { var r=new SinglesRules();r.PrepareServe(-1);for(int i=0;i<11;i++)Lose(r,1);Assert.AreEqual(-1,r.Winner);r.NextGame();Lose(r,1);for(int i=0;i<11;i++)Lose(r,1);Assert.AreEqual(0,r.Winner); }
        /// <summary>Verify that deciding game changes ends at six only once.</summary>
        [Test] public void DecidingGameChangesEndsAtSixOnlyOnce() { var r=new SinglesRules();r.PrepareServe(-1);for(int i=0;i<11;i++)Lose(r,1);r.NextGame();for(int i=0;i<11;i++)Lose(r,0);r.NextGame();for(int i=0;i<5;i++)Lose(r,1);r.Fail(1,Fault.Out);r.CommitRally();Assert.IsTrue(r.EndChangeDue);r.PrepareServe(-1);r.Fail(1,Fault.Out);r.CommitRally();Assert.IsFalse(r.EndChangeDue); }
        /// <summary>Verify behavior for base and combo commit on release in the singles match.</summary>
        [TestCase(1,ShotKind.Drive)] [TestCase(2,ShotKind.Dink)] [TestCase(4,ShotKind.Volley)] [TestCase(3,ShotKind.Drop)] [TestCase(5,ShotKind.Smash)] [TestCase(6,ShotKind.Reset)]
        public void BaseAndComboCommitOnRelease(int bits,ShotKind kind) { var input=new ShotInput();Assert.IsFalse(input.Tick(bits,false,false,out _));Assert.IsTrue(input.Tick(0,false,false,out var shot));Assert.AreEqual(kind,shot.kind);Assert.IsFalse(input.Tick(0,false,false,out _)); }
        /// <summary>Verify that releasing one combo key only commits once.</summary>
        [Test] public void ReleasingOneComboKeyOnlyCommitsOnce() { var input=new ShotInput();input.Tick(1,false,false,out _);input.Tick(3,false,false,out _);Assert.IsTrue(input.Tick(2,false,false,out var shot));Assert.AreEqual(ShotKind.Drop,shot.kind);Assert.IsFalse(input.Tick(0,false,false,out _)); }
        /// <summary>Verify that modifier must still be held at commit.</summary>
        [Test] public void ModifierMustStillBeHeldAtCommit() { var input=new ShotInput();input.Tick(9,false,false,out _);Assert.IsTrue(input.Tick(8,false,false,out var shot));Assert.IsTrue(shot.power);input.Tick(0,false,false,out _);input.Tick(9,false,false,out _);input.Tick(1,false,false,out _);Assert.IsTrue(input.Tick(0,false,false,out shot));Assert.IsFalse(shot.power); }
        /// <summary>Verify behavior for three keys cancel without any swing in the singles match.</summary>
        [Test] public void ThreeKeysCancelWithoutAnySwing() { var input=new ShotInput();input.Tick(11,false,false,out _);Assert.IsFalse(input.Tick(0,false,false,out _)); }
        /// <summary>Verify that backspace or lost focus cannot fire on release.</summary>
        [Test] public void BackspaceOrLostFocusCannotFireOnRelease() { var input=new ShotInput();input.Tick(1,false,false,out _);input.Cancel();Assert.IsFalse(input.Tick(0,false,false,out _)); }
        /// <summary>Verify that serve does not accept drop combo.</summary>
        [Test] public void ServeDoesNotAcceptDropCombo() { var input=new ShotInput();input.Tick(3,false,true,out _);Assert.IsFalse(input.Tick(0,false,true,out _)); }
        /// <summary>Verify that press during swing cannot commit after recovery.</summary>
        [TestCase(1, false)] [TestCase(3, false)] [TestCase(9, false)] [TestCase(17, false)]
        [TestCase(1, true)] [TestCase(9, true)] [TestCase(17, true)]
        public void PressDuringSwingCannotCommitAfterRecovery(int mask, bool serve)
        {
            var input = new ShotInput();
            Assert.IsFalse(input.Tick(mask, false, serve, out _, blocked: true));
            Assert.That(input.SelectionMask, Is.Zero);
            Assert.IsFalse(input.Tick(mask, false, serve, out _));
            Assert.IsFalse(input.Tick(mask & 24, false, serve, out _));
            Assert.IsFalse(input.Tick(0, false, serve, out _));
            Assert.IsFalse(input.Tick(mask, false, serve, out _));
            Assert.IsTrue(input.Tick(mask & 24, false, serve, out _));
            Assert.That(input.CommittedMask, Is.EqualTo(mask));
        }
        /// <summary>Verify that fresh press immediately after recovery still commits on release.</summary>
        [Test] public void FreshPressImmediatelyAfterRecoveryStillCommitsOnRelease()
        {
            var input = new ShotInput();
            Assert.IsFalse(input.Tick(0, false, false, out _, blocked: true));
            Assert.IsFalse(input.Tick(1, false, false, out _));
            Assert.IsTrue(input.Tick(0, false, false, out var shot));
            Assert.That(shot.kind, Is.EqualTo(ShotKind.Drive));
        }
        /// <summary>Verify behavior for busy release discards an already selected shot in the singles match.</summary>
        [Test] public void BusyReleaseDiscardsAnAlreadySelectedShot()
        {
            var input = new ShotInput();
            input.Tick(1, false, false, out _);
            Assert.IsFalse(input.Tick(0, false, false, out _, blocked: true));
            Assert.IsFalse(input.Tick(0, false, false, out _));
            Assert.That(input.SelectionMask, Is.Zero);
        }
        /// <summary>Verify that ignored combo does not produce invalid input feedback.</summary>
        [Test] public void IgnoredComboDoesNotProduceInvalidInputFeedback()
        {
            var input = new ShotInput();
            Assert.IsFalse(input.Tick(7, false, false, out _, blocked: true));
            Assert.That(input.Feedback, Is.Empty);
            Assert.IsFalse(input.Tick(0, false, false, out _, blocked: true));
            Assert.IsFalse(input.Tick(1, false, false, out _));
            Assert.IsTrue(input.Tick(0, false, false, out _));
        }
        /// <summary>Verify behavior for ballistic shot lands at requested spot in the singles match.</summary>
        [Test] public void BallisticShotLandsAtRequestedSpot() { var from=new Vector3(1,.8f,-5);var target=new Vector3(-1,.037f,4.5f);var p=from;var v=BallFlight.Launch(from,target,2.2f);Vector3 previous=p;for(int i=0;i<1000&&p.y>.037f;i++){previous=p;BallFlight.Integrate(ref p,ref v,.002f);}Assert.Less(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(target.x,target.z)),.025f); }
    }
}
