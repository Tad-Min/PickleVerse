using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using PickleVerse.Progression;
using UnityEngine;

namespace PickleVerse.Tests
{
    public sealed class OfflineTrainingStoreTests
    {
        string directory, owner;
        OfflineTrainingStore store;
        /// <summary>Prepare the scene objects and state for the offline training store test fixture.</summary>
        [SetUp] public void Setup()
        {
            owner=Guid.NewGuid().ToString("N"); directory=Path.Combine(Application.temporaryCachePath,"functional-offline-tests",Guid.NewGuid().ToString("N"));
            store=new OfflineTrainingStore(directory,owner); store.Confirm(Snapshot());
        }
        /// <summary>Release the scene objects and state created by the offline training store test fixture.</summary>
        [TearDown] public void Cleanup()
        {
            store?.Dispose();
            string parent=Path.GetFullPath(Path.Combine(Application.temporaryCachePath,"functional-offline-tests"));
            if (Directory.Exists(directory) && Path.GetDirectoryName(Path.GetFullPath(directory))==parent) Directory.Delete(directory,true);
        }
        /// <summary>Create the online game snapshot for offline training store test fixture.</summary>
        OnlineGameSnapshot Snapshot(long revision=1,long epoch=0) => new OnlineGameSnapshot {
            revision=revision,learningEpoch=epoch,experienceChoice="EXPERIENCED",player=new PlayerProfile { id=owner,playerName="Test",level=1,elo=2000 },
            inventory=new OnlineInventory { owned=new List<string>{"paddle.default"},equippedPaddle="paddle.default" },tutorial=new OnlineTutorialState(),
            catalog=new OnlineGameCatalog { contentSchemaVersion=2,version="cached-v1",lessons=OfflineTrainingStore.Copy(TrainingCurriculum.Lessons),
                definitions=new List<ProgressDefinition>(),cosmetics=new OnlineCosmeticOffer[0] } };
        /// <summary>Return the completed for offline training store test fixture.</summary>
        TrainingAttempt Completed()
        {
            var state=store.Start("serve",false);var a=state.player.training.active;
            a.trials=a.successes=a.contacts=TrainingCurriculum.Find("serve").trials;a.seconds=30;a.timingTotal=a.contacts*.1;
            store.Save(a,true);return a;
        }
        /// <summary>Verify that restart restores the latest checkpoint.</summary>
        [Test] public void RestartRestoresTheLatestCheckpoint()
        {
            var active=store.Start("serve",false).player.training.active;active.trials=active.successes=active.contacts=3;active.seconds=9;
            store.Save(active,false);store.Dispose();store=new OfflineTrainingStore(directory,owner);
            var restored=store.Project().player.training.active;
            Assert.AreEqual(active.id,restored.id);Assert.AreEqual(3,restored.trials);Assert.AreEqual(9,restored.seconds);
        }
        /// <summary>Verify that provisional completion does not create spendable money.</summary>
        [Test] public void ProvisionalCompletionDoesNotCreateSpendableMoney()
        {
            var attempt=Completed();var projected=store.Project();
            Assert.AreEqual(0,projected.player.coins);Assert.AreEqual(5,projected.player.levelXp);Assert.AreEqual(3,projected.player.training.active.stars);
            store.Save(attempt,true);Assert.AreEqual(5,store.Project().player.levelXp);Assert.AreEqual(1,store.CompletedCount);
        }
        /// <summary>
        /// Verify behavior for cached account carries existing XP through the new thresholds in the offline
        /// training store.
        /// </summary>
        [Test]
        public void CachedAccountCarriesExistingXpThroughTheNewThresholds()
        {
            var confirmed = Snapshot(2);
            confirmed.player.level = 2;
            confirmed.player.levelXp = 197;
            confirmed.player.totalXp = 397;
            store.Confirm(confirmed);
            var before = store.Project().player;
            Completed();
            store.Dispose();
            store = new OfflineTrainingStore(directory, owner);
            var projected = store.Project().player;

            Assert.That(before.level, Is.EqualTo(6));
            Assert.That(before.levelXp, Is.EqualTo(57));
            Assert.That(before.totalXp, Is.EqualTo(207L));
            Assert.That(projected.level, Is.EqualTo(7));
            Assert.That(projected.levelXp, Is.EqualTo(2));
            Assert.That(projected.NextLevelXp, Is.EqualTo(70L));
            Assert.That(projected.totalXp, Is.EqualTo(212L));
        }
        /// <summary>Verify that corrupt primary falls back to the last valid backup.</summary>
        [Test] public void CorruptPrimaryFallsBackToTheLastValidBackup()
        {
            store.Start("serve",false);store.Dispose();File.WriteAllText(Path.Combine(directory,owner+".json"),"{broken");
            store=new OfflineTrainingStore(directory,owner);Assert.IsTrue(store.HasConfirmed);Assert.IsNotEmpty(store.RecoveryNotice);Assert.AreEqual(owner,store.Project().player.id);
        }
        /// <summary>Verify that owner mismatch cannot remove queued progress.</summary>
        [Test] public void OwnerMismatchCannotRemoveQueuedProgress()
        {
            var attempt=Completed();var other=Snapshot(2);other.player.id=Guid.NewGuid().ToString("N");
            Assert.Throws<InvalidOperationException>(()=>store.Accept(new OnlineTrainingSyncResult { snapshot=other,receipts=new List<OnlineTrainingSyncReceipt>{
                new OnlineTrainingSyncReceipt { attemptId=attempt.id,status=TrainingSyncStatus.Applied } } }));
            Assert.AreEqual(1,store.CompletedCount);
        }
        /// <summary>Verify behavior for accepted or duplicate receipts remove the outbox once in the offline training store.</summary>
        [Test] public void AcceptedOrDuplicateReceiptsRemoveTheOutboxOnce()
        {
            var attempt=Completed();var confirmed=Snapshot(2);confirmed.player.coins=150;
            var response=new OnlineTrainingSyncResult { snapshot=confirmed,receipts=new List<OnlineTrainingSyncReceipt>{new OnlineTrainingSyncReceipt { attemptId=attempt.id,status=TrainingSyncStatus.Duplicate }} };
            store.Accept(response);store.Accept(response);Assert.AreEqual(0,store.CompletedCount);Assert.AreEqual(150,store.Project().player.coins);
        }
        /// <summary>Verify that retryable prerequisite failures keep the attempt.</summary>
        [Test] public void RetryablePrerequisiteFailuresKeepTheAttempt()
        {
            var attempt=Completed();store.Accept(new OnlineTrainingSyncResult { snapshot=Snapshot(2),receipts=new List<OnlineTrainingSyncReceipt>{new OnlineTrainingSyncReceipt {
                attemptId=attempt.id,status=TrainingSyncStatus.Rejected,retryable=true,message="Chờ bài điều kiện" }} });
            Assert.AreEqual(1,store.CompletedCount);Assert.AreEqual(0,store.Rejected.Count);
        }
        /// <summary>Verify that terminal rejection keeps evidence and reason.</summary>
        [Test] public void TerminalRejectionKeepsEvidenceAndReason()
        {
            var attempt=Completed();store.Accept(new OnlineTrainingSyncResult { snapshot=Snapshot(2),receipts=new List<OnlineTrainingSyncReceipt>{new OnlineTrainingSyncReceipt {
                attemptId=attempt.id,status=TrainingSyncStatus.Rejected,message="Tiến trình đã được đặt lại" }} });
            Assert.AreEqual(0,store.CompletedCount);Assert.AreEqual(attempt.id,store.Rejected[0].attempt.id);Assert.IsNotEmpty(store.Rejected[0].message);
        }
        /// <summary>Verify that a new reset epoch does not overlay old progress.</summary>
        [Test] public void ANewResetEpochDoesNotOverlayOldProgress()
        {
            Completed();store.Confirm(Snapshot(10,1));var view=store.Project();
            Assert.AreEqual(0,view.player.levelXp);Assert.IsNull(view.player.training.active);Assert.AreEqual(1,store.UploadBatch().Count);
        }
        /// <summary>Verify that delayed sync response cannot overwrite a newer snapshot.</summary>
        [Test] public void DelayedSyncResponseCannotOverwriteANewerSnapshot()
        {
            var attempt=Completed();var newer=Snapshot(20);newer.player.coins=900;store.Confirm(newer);
            store.Accept(new OnlineTrainingSyncResult { snapshot=Snapshot(2),receipts=new List<OnlineTrainingSyncReceipt>{new OnlineTrainingSyncReceipt {attemptId=attempt.id,status=TrainingSyncStatus.Applied}} });
            Assert.AreEqual(20,store.Project().revision);Assert.AreEqual(900,store.Project().player.coins);
        }
        /// <summary>Verify that active attempt retains its own definition after catalog changes.</summary>
        [Test] public void ActiveAttemptRetainsItsOwnDefinitionAfterCatalogChanges()
        {
            var attempt=store.Start("serve",false).player.training.active;var updated=Snapshot(2);
            updated.catalog.version="cached-v2";Array.Find(updated.catalog.lessons,d=>d.id=="serve").trials=3;store.Confirm(updated);
            attempt.trials=attempt.successes=attempt.contacts=8;attempt.seconds=30;attempt.timingTotal=.8;
            var view=store.Save(attempt,true);Assert.IsTrue(view.player.training.active.passed);Assert.AreEqual(8,Array.Find(view.catalog.lessons,d=>d.id=="serve").trials);
        }
        /// <summary>Verify that two writers cannot corrupt one account file.</summary>
        [Test] public void TwoWritersCannotCorruptOneAccountFile()
        {
            Assert.Throws<IOException>(()=>new OfflineTrainingStore(directory,owner));
        }
        /// <summary>Verify that tutorial and onboarding changes survive restart.</summary>
        [Test] public void TutorialAndOnboardingChangesSurviveRestart()
        {
            store.Queue(OfflineCommandKind.OnboardingNew,Guid.NewGuid().ToString("N"));store.Queue(OfflineCommandKind.TutorialCompleted,Guid.NewGuid().ToString("N"));
            store.Dispose();store=new OfflineTrainingStore(directory,owner);Assert.AreEqual("NEW",store.Project().experienceChoice);
            Assert.IsTrue(store.Project().tutorial.completed);Assert.AreEqual(2,store.CommandCount);
        }
        /// <summary>Verify that receipt enum uses canonical server codes.</summary>
        [Test] public void ReceiptEnumUsesCanonicalServerCodes()
        {
            var receipt=JsonConvert.DeserializeObject<OnlineTrainingSyncReceipt>("{\"attemptId\":\"a\",\"status\":\"APPLIED\",\"retryable\":false}");
            Assert.AreEqual(TrainingSyncStatus.Applied,receipt.status);StringAssert.Contains("APPLIED",JsonConvert.SerializeObject(receipt));
        }
        /// <summary>Verify that tutorial checkpoint survives restart and never moves backwards.</summary>
        [Test] public void TutorialCheckpointSurvivesRestartAndNeverMovesBackwards()
        {
            store.Queue(OfflineCommandKind.TutorialCheckpoint,Guid.NewGuid().ToString("N"),7);
            store.Queue(OfflineCommandKind.TutorialCheckpoint,Guid.NewGuid().ToString("N"),3);
            store.Dispose();store=new OfflineTrainingStore(directory,owner);Assert.AreEqual(7,store.Project().tutorial.checkpoint);
        }
        /// <summary>Verify that receipt rejects invalid enum codes.</summary>
        [TestCase("0")][TestCase("999")][TestCase("\"invalid\"")]
        public void ReceiptRejectsInvalidEnumCodes(string code)
        { Assert.Throws<JsonSerializationException>(()=>JsonConvert.DeserializeObject<OnlineTrainingSyncReceipt>("{\"status\":"+code+"}")); }
    }
}
