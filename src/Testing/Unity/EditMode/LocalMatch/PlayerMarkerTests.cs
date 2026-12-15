// Mục đích tệp: kiểm thử phần giúp người chơi nhận ra mình: vòng sáng dưới chân, tên trên đầu lúc đầu trận và dấu "+" ở tâm ngắm chuột.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Collections.Generic;
using NUnit.Framework;
using PickleVerse.LocalMatch;
using UnityEditor;
using UnityEngine;

namespace PickleVerse.Tests
{
    /// <summary>The ring under the player's own character, the name above the head when a match starts, and the green "+" of the mouse aim.</summary>
    public sealed class PlayerMarkerTests
    {
        readonly List<Object> made = new List<Object>();

        T Keep<T>(T o) where T : Object
        {
            made.Add(o);
            return o;
        }

        [TearDown]
        public void Clean()
        {
            foreach (var o in made)
                if (o)
                    Object.DestroyImmediate(o);
            made.Clear();
        }

        MatchActor Actor(Vector3 position)
        {
            var actor = Keep(new GameObject("Actor")).AddComponent<MatchActor>();
            actor.transform.position = position;
            return actor;
        }

        PlayerMarker Marker()
        {
            var marker = PlayerMarker.Create(default);
            Assert.IsNotNull(marker, "Resources/" + PlayerMarker.ResourcePath);
            Keep(marker.gameObject);
            return marker;
        }

        [Test]
        public void TheMarkerIsAuthoredAndLight()
        {
            var prefab = Resources.Load<PlayerMarker>(PlayerMarker.ResourcePath);
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.ring);
            Assert.IsNotNull(prefab.label);
            Assert.AreEqual("PickleVerse/Match/Player Ring", prefab.ring.sharedMaterial.shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(prefab.ring.sharedMaterial.shader));
            Assert.AreEqual(2, prefab.ring.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3, "one quad");
            Assert.IsEmpty(prefab.GetComponentsInChildren<Collider>(true), "never touches the ball or the players");
            Assert.IsEmpty(prefab.GetComponentsInChildren<Canvas>(true), "world objects, no canvas to rebuild");
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, r.shadowCastingMode, r.name);
            Assert.AreEqual(TMPro.AtlasPopulationMode.Dynamic, prefab.label.font.atlasPopulationMode, "any Vietnamese name can be written");
            Assert.IsNotNull(prefab.label.font.sourceFontFile);
        }

        [Test]
        public void TheRingStaysUnderThePlayersFeet()
        {
            var actor = Actor(new Vector3(1.2f, 0, -5));
            var marker = Marker();
            Assert.IsFalse(marker.RingVisible, "nobody to follow yet");
            marker.Follow(actor, true);
            marker.Step(.02f);
            Assert.IsTrue(marker.RingVisible);
            foreach (var p in new[] { new Vector3(-2, 0, -6.5f), new Vector3(.4f, .3f, -1.2f) })
            {
                actor.transform.position = p;
                marker.Step(.02f);
                Assert.That(marker.ring.transform.position, Is.EqualTo(new Vector3(p.x, PlayerMarker.RingHeight, p.z)).Using(new Near()), "on the court, also when the actor leaves it");
            }
            Assert.That(Vector3.Dot(marker.ring.transform.forward, Vector3.down), Is.GreaterThan(.999f), "flat on the court");
            marker.SetShown(false);
            Assert.IsFalse(marker.RingVisible, "hidden in cinematics and after the match");
            marker.SetShown(true);
            Assert.IsTrue(marker.RingVisible);
            actor.gameObject.SetActive(false);
            marker.Step(.02f);
            Assert.IsFalse(marker.RingVisible, "gone with the character");
        }

        [Test]
        public void YouShowsAboveTheHeadForASecondAndAHalf()
        {
            var actor = Actor(new Vector3(1, 0, -5));
            var marker = Marker();
            marker.Follow(actor, true);
            marker.Step(.02f);
            Assert.IsFalse(marker.NameVisible, "no name before the match starts");
            marker.ShowName(PlayerMarker.You, PlayerMarker.YouColor);
            float seconds = 0;
            while (seconds < 5 && marker.NameVisible)
            {
                marker.Step(.02f);
                seconds += .02f;
                if (marker.NameVisible)
                    Assert.That(marker.label.transform.position.y, Is.GreaterThan(1.7f), "above the head");
            }
            Assert.AreEqual("You", marker.Caption);
            Assert.That(seconds, Is.EqualTo(1.5f).Within(.05f));
            Assert.IsTrue(marker.RingVisible, "the ring stays");
            Assert.AreEqual(0, PlayerMarker.NameAlpha(0));
            Assert.AreEqual(1, PlayerMarker.NameAlpha(.7f));
            Assert.AreEqual(0, PlayerMarker.NameAlpha(PlayerMarker.NameSeconds));
        }

        [Test]
        public void ATeammateCarriesANameAndNoRing()
        {
            var marker = Marker();
            marker.Follow(Actor(new Vector3(-1, 0, -4)), false);
            marker.ShowName("<size=900>Nguyễn Gia Huy", PlayerMarker.TeammateColor);
            marker.Step(.2f);
            Assert.IsFalse(marker.RingVisible, "only the player's own character is highlighted");
            Assert.IsTrue(marker.NameVisible);
            Assert.IsFalse(marker.label.richText, "a name is never read as markup");
            Assert.AreEqual("Trần Minh", PlayerMarker.Trim("  Trần\nMinh "));
            Assert.AreEqual("", PlayerMarker.Trim(null));
            string cut = PlayerMarker.Trim("Một cái tên dài hơn mười tám ký tự");
            Assert.That(cut.Length, Is.LessThanOrEqualTo(PlayerMarker.MaxName));
            Assert.That(cut, Does.EndWith("…"));
        }

        [Test]
        public void FollowingAllocatesNothing()
        {
            var actor = Actor(new Vector3(1, 0, -5));
            var marker = Marker();
            marker.Follow(actor, true);
            marker.Step(.02f);
            marker.Step(.02f);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++)
            {
                actor.transform.position = new Vector3(Mathf.Sin(i * .1f), 0, -5);
                marker.Step(.016f);
            }
            Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(512));
        }

        [Test]
        public void TheMouseAimHasAGreenCrossAtItsCentre()
        {
            var disc = Keep(GameObject.CreatePrimitive(PrimitiveType.Cylinder));
            disc.transform.localScale = new Vector3(.3f, .004f, .3f);
            var view = new AimMarkerView(disc.transform);
            Assert.IsFalse(view.CrossVisible, "the keyboard's landing disc has none");
            var target = new Vector3(-1.4f, 0, 4.6f);
            foreach (float radius in new[] { .18f, 1.1f })
            {
                view.Show(target, radius, MouseAimControl.HardColor);
                Assert.IsTrue(view.CrossVisible);
                var cross = disc.transform.Find("AimCross");
                Assert.IsNotNull(cross);
                Assert.That(new Vector2(cross.position.x - target.x, cross.position.z - target.z).magnitude, Is.LessThan(1e-4f), "at the centre of the aim");
                var material = cross.GetComponent<Renderer>().sharedMaterial;
                Assert.AreEqual("PickleVerse/Match/Aim Cross", material.shader.name);
                Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader));
                var green = material.GetColor("_Color");
                Assert.That(green.g, Is.GreaterThan(green.r * 2).And.GreaterThan(green.b * 2), "highlight green, whatever button is held");
            }
            Assert.AreEqual(1, disc.transform.childCount, "one cross, reused");
            view.Hide();
            Assert.IsFalse(view.CrossVisible);
            view.Show(target, .18f, MouseAimControl.IdleColor);
            Assert.IsTrue(view.CrossVisible);
            view.Restore();
            Assert.IsFalse(view.CrossVisible, "back to the keyboard controls: the authored disc only");
        }

        sealed class Near : IEqualityComparer<Vector3>
        {
            public bool Equals(Vector3 a, Vector3 b) => Vector3.Distance(a, b) < 1e-4f;
            public int GetHashCode(Vector3 v) => 0;
        }
    }
}
