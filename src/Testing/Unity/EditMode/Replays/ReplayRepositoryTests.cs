using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PickleVerse.Replays;
using PickleVerse.Progression;
using UnityEngine;
namespace PickleVerse.Tests
{
    public sealed class ReplayRepositoryTests
    {
        string dir;LocalReplayRepository repo;ReplayMetadata meta;
        /// <summary>Prepare the scene objects and state for the replay repository test fixture.</summary>
        [SetUp]public void Setup(){dir=Path.Combine(Path.GetTempPath(),"Replay"+Guid.NewGuid().ToString("N"));repo=new LocalReplayRepository(dir);meta=new ReplayMetadata{playerId="Alpha",matchId="Match1"};repo.Save(meta);}
        /// <summary>Release the scene objects and state created by the replay repository test fixture.</summary>
        [TearDown]public void Cleanup(){if(Directory.Exists(dir))Directory.Delete(dir,true);}
        /// <summary>Calculate the chunk from the supplied state.</summary>
        ReplayChunk Chunk(int count=2,double start=0)=>new ReplayChunk{frames=Enumerable.Range(0,count).Select(i=>new ReplayFrame{time=start+i/30d,ball=new float[]{1,2,3},scoreA=i,actors=new[]{new ReplayActorPose{root=new float[10],bones=new float[20],paddleVisible=true},new ReplayActorPose{root=new float[10],bones=new float[20]}}}).ToList(),events=new System.Collections.Generic.List<ReplayEvent>{new ReplayEvent{kind="Serve",time=start}}};
        /// <summary>Verify that compressed round trip preserves snapshots and events.</summary>
        [Test]public void CompressedRoundTripPreservesSnapshotsAndEvents(){repo.WriteChunk(meta,Chunk());meta.complete=true;repo.Save(meta);var m=repo.Read("Alpha","Match1");var c=repo.ReadChunk(m,m.chunks[0]);Assert.That(m.complete,Is.True);Assert.That(c.frames[1].scoreA,Is.EqualTo(1));Assert.That(c.frames[1].ball,Is.EqualTo(new float[]{1,2,3}));Assert.That(c.events[0].kind,Is.EqualTo("Serve"));}
        /// <summary>Verify that partial record is readable.</summary>
        [Test]public void PartialRecordIsReadable(){repo.WriteChunk(meta,Chunk());Assert.That(repo.Read("Alpha","Match1").complete,Is.False);}
        /// <summary>Verify behavior for manifest revision exposes committed gzip for live upload in the replay repository.</summary>
        [Test]
        public void ManifestRevisionExposesCommittedGzipForLiveUpload()
        {
            long initialRevision = repo.Revision;
            repo.WriteChunk(meta, Chunk());
            Assert.That(repo.Revision, Is.GreaterThan(initialRevision));
            var snapshot = repo.Read("Alpha", "Match1");
            var firstChunk = snapshot.chunks.Single();
            var firstPayload = repo.ReadCompressedChunk(snapshot, firstChunk);
            var persisted = File.ReadAllBytes(Path.Combine(dir, "Alpha", "Match1", firstChunk.file));
            Assert.That(firstPayload, Is.EqualTo(persisted));

            repo.WriteChunk(meta, Chunk(start: 2));
            meta.complete = true;
            repo.Save(meta);
            var finished = repo.Read("Alpha", "Match1");
            Assert.That(finished.complete, Is.True);
            Assert.That(finished.chunks.Count, Is.EqualTo(2));
            Assert.That(repo.ReadCompressedChunk(finished, finished.chunks[0]), Is.EqualTo(firstPayload));
            Assert.Throws<InvalidDataException>(() => repo.ReadCompressedChunk(finished, new ReplayChunkInfo { file = "../escape.json.gz" }));
        }
        /// <summary>Verify behavior for recover chunk committed before metadata in the replay repository.</summary>
        [Test]public void RecoverChunkCommittedBeforeMetadata(){string initial=File.ReadAllText(Path.Combine(dir,"Alpha","Match1","metadata.json"));repo.WriteChunk(meta,Chunk());File.WriteAllText(Path.Combine(dir,"Alpha","Match1","metadata.json"),initial);repo.RecoverAndPrune("Alpha",new[]{"Match1"});Assert.That(repo.Read("Alpha","Match1").chunks.Count,Is.EqualTo(1));}
        /// <summary>Verify that missing metadata does not create history.</summary>
        [Test]public void MissingMetadataDoesNotCreateHistory(){Assert.That(repo.Read("Alpha","Legacy"),Is.Null);}
        /// <summary>Verify that unsupported version is explicit.</summary>
        [Test]public void UnsupportedVersionIsExplicit(){meta.version=42;repo.Save(meta);Assert.Throws<NotSupportedException>(()=>repo.Read("Alpha","Match1"));}
        /// <summary>Verify that corrupt chunk does not mutate profile.</summary>
        [Test]public void CorruptChunkDoesNotMutateProfile(){var p=new PlayerProfile{id="Alpha"};p.history.Add(new MatchResult{id="Match1"});string before=JsonUtility.ToJson(p);repo.WriteChunk(meta,Chunk());File.WriteAllText(Path.Combine(dir,"Alpha","Match1",meta.chunks[0].file),"broken");Assert.Catch<IOException>(()=>repo.ReadChunk(meta,meta.chunks[0]));Assert.That(JsonUtility.ToJson(p),Is.EqualTo(before));}
        /// <summary>Verify that missing chunk has clear failure.</summary>
        [Test]public void MissingChunkHasClearFailure(){repo.WriteChunk(meta,Chunk());File.Delete(Path.Combine(dir,"Alpha","Match1",meta.chunks[0].file));Assert.Throws<FileNotFoundException>(()=>repo.ReadChunk(meta,meta.chunks[0]));}
        /// <summary>Verify behavior for metadata backup recovers corrupt main in the replay repository.</summary>
        [Test]public void MetadataBackupRecoversCorruptMain(){repo.WriteChunk(meta,Chunk());meta.complete=true;repo.Save(meta);File.WriteAllText(Path.Combine(dir,"Alpha","Match1","metadata.json"),"broken");Assert.That(repo.Read("Alpha","Match1").chunks.Count,Is.EqualTo(1));}
        /// <summary>Verify that recovery keeps valid chunk when later chunk is broken.</summary>
        [Test]public void RecoveryKeepsValidChunkWhenLaterChunkIsBroken(){string initial=File.ReadAllText(Path.Combine(dir,"Alpha","Match1","metadata.json"));repo.WriteChunk(meta,Chunk());File.WriteAllText(Path.Combine(dir,"Alpha","Match1","000001.json.gz"),"broken");File.WriteAllText(Path.Combine(dir,"Alpha","Match1","metadata.json"),initial);repo.RecoverAndPrune("Alpha",new[]{"Match1"});Assert.That(repo.Read("Alpha","Match1").chunks.Count,Is.EqualTo(1));}
        /// <summary>Verify that recorder preserves ball rotation and scale.</summary>
        [Test]public void RecorderPreservesBallRotationAndScale(){var go=new GameObject("Ball pose");try{go.transform.rotation=Quaternion.Euler(30,60,90);go.transform.localScale=Vector3.one*.07f;var recorder=go.AddComponent<ReplayRecorder>();recorder.Begin(meta,new[]{new ReplayActorSource{root=go.transform}},()=>go.transform.position,()=>new ReplayFrame(),repo,go.transform);recorder.Capture();recorder.Finish(true);var saved=repo.ReadChunk(meta,meta.chunks[0]).frames[0];Assert.That(saved.ballRotation.Length,Is.EqualTo(4));Assert.That(saved.ballScale[0],Is.EqualTo(.07f).Within(.00001f));}finally{UnityEngine.Object.DestroyImmediate(go);}}
        /// <summary>Verify behavior for background writer drains before finishing in the replay repository.</summary>
        [Test]public void BackgroundWriterDrainsBeforeFinishing(){var go=new GameObject("Async recorder fixture");try{var recorder=go.AddComponent<ReplayRecorder>();recorder.Begin(meta,new[]{new ReplayActorSource{root=go.transform}},()=>Vector3.zero,()=>new ReplayFrame(),repo);for(int i=0;i<64;i++)recorder.Capture();recorder.Finish(true);var m=repo.Read("Alpha","Match1");Assert.That(m.complete,Is.True);Assert.That(m.chunks.Count,Is.EqualTo(2));Assert.That(m.chunks.Sum(c=>repo.ReadChunk(m,c).frames.Count),Is.EqualTo(65));}finally{UnityEngine.Object.DestroyImmediate(go);}}
        /// <summary>Verify that cleanup retains twenty history and pending and other profile.</summary>
        [Test]public void CleanupRetainsTwentyHistoryAndPendingAndOtherProfile(){for(int i=0;i<22;i++)repo.Save(new ReplayMetadata{playerId="Alpha",matchId="M"+i});repo.Save(new ReplayMetadata{playerId="Beta",matchId="M0"});var keep=Enumerable.Range(1,20).Select(i=>"M"+i).Concat(new[]{"M21"});repo.RecoverAndPrune("Alpha",keep);Assert.That(repo.Read("Alpha","M0"),Is.Null);Assert.That(repo.Read("Alpha","M21"),Is.Not.Null);Assert.That(repo.Read("Beta","M0"),Is.Not.Null);}
        /// <summary>Verify that paths cannot escape storage.</summary>
        [Test]public void PathsCannotEscapeStorage(){Assert.Throws<InvalidDataException>(()=>repo.Read("../Other","Match1"));Assert.Throws<InvalidDataException>(()=>repo.Read("Alpha","../Other"));Assert.Throws<InvalidDataException>(()=>repo.ReadChunk(meta,new ReplayChunkInfo{file="../escape.json.gz"}));}
        /// <summary>Verify behavior for recorder captures all players and bounds buffer in the replay repository.</summary>
        [TestCase(2)][TestCase(4)]public void RecorderCapturesAllPlayersAndBoundsBuffer(int actors)
        {
            var go=new GameObject("Recorder fixture");var sources=Enumerable.Range(0,actors).Select(i=>{var root=new GameObject("Actor"+i).transform;root.SetParent(go.transform);var paddle=new GameObject("Paddle / fixture").transform;paddle.SetParent(root);return new ReplayActorSource{root=root,paddle=paddle,id="P"+i,visualId="Male"};}).ToArray();
            try{var recorder=go.AddComponent<ReplayRecorder>();recorder.BackgroundWrites=false;recorder.Begin(meta,sources,()=>Vector3.one,()=>new ReplayFrame{scoreA=9},repo);for(int i=0;i<130;i++)recorder.Capture();Assert.That(recorder.BufferedFrames,Is.LessThan(64));recorder.Event("EndChange");recorder.Finish(false);var saved=repo.Read("Alpha","Match1");Assert.That(saved.actors.Count,Is.EqualTo(actors));Assert.That(repo.ReadChunk(saved,saved.chunks.Last()).frames.Last().actors.Length,Is.EqualTo(actors));Assert.That(repo.ReadChunk(saved,saved.chunks.Last()).frames.Last().discontinuity,Is.True);}
            finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        /// <summary>Verify that bone path handles names with slash.</summary>
        [Test]public void BonePathHandlesNamesWithSlash(){var root=new GameObject("Root").transform;try{var child=new GameObject("Equipped Paddle / skin").transform;child.SetParent(root);Assert.That(ReplayRecorder.Find(root,ReplayRecorder.Path(root,child)),Is.SameAs(child));}finally{UnityEngine.Object.DestroyImmediate(root.gameObject);}}
    }
}
