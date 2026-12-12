using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PickleVerse.LocalMatch;
using PickleVerse.Shop;
using PickleVerse.VFX;
using UnityEngine;

namespace PickleVerse.Tests.VFX
{
    public sealed class PaddleSkinVfxTests
    {
        GameObject ball;
        Material standard, gem;
        PaddleSkinVfxProfile profile;
        PaddleSkinVfxLibrary library;

        /// <summary>Prepare the scene objects and state for the paddle skin VFX test fixture.</summary>
        [SetUp]
        public void SetUp()
        {
            ball = new GameObject("Ball");
            standard = new Material(Shader.Find("Sprites/Default"));
            gem = new Material(Shader.Find("Sprites/Default"));
            profile = ScriptableObject.CreateInstance<PaddleSkinVfxProfile>();
            profile.skinId = "paddle.gemstone";
            profile.trailMaterial = gem;
            profile.trailTime = .4f;
            profile.trailWidth = .085f;
            library = ScriptableObject.CreateInstance<PaddleSkinVfxLibrary>();
            library.profiles = new[] { profile };
        }

        /// <summary>Release the scene objects and state created by the paddle skin VFX test fixture.</summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(standard);
            Object.DestroyImmediate(gem);
            Object.DestroyImmediate(profile);
            Object.DestroyImmediate(library);
        }

        /// <summary>Verify behavior for library finds only the skins with an effect in the paddle skin VFX.</summary>
        [Test]
        public void LibraryFindsOnlyTheSkinsWithAnEffect()
        {
            Assert.That(library.Find("paddle.gemstone"), Is.SameAs(profile));
            Assert.That(library.Find(ShopCatalog.DefaultPaddleId), Is.Null);
            Assert.That(library.Find(null), Is.Null);
            Assert.That(library.Find(""), Is.Null);
        }

        /// <summary>Verify that a hitter without a paddle skin counts as the standard paddle.</summary>
        [Test]
        public void AHitterWithoutAPaddleSkinCountsAsTheStandardPaddle()
        {
            Assert.That(BallSkinVfx.SkinOf(null), Is.EqualTo(ShopCatalog.DefaultPaddleId));
            var actor = new GameObject("Actor").AddComponent<MatchActor>();
            try { Assert.That(BallSkinVfx.SkinOf(actor), Is.EqualTo(ShopCatalog.DefaultPaddleId)); }
            finally { Object.DestroyImmediate(actor.gameObject); }
        }

        /// <summary>Verify that skin trail is used after its hit and the standard trail comes back.</summary>
        [Test]
        public void SkinTrailIsUsedAfterItsHitAndTheStandardTrailComesBack()
        {
            var trail = ball.AddComponent<TrailRenderer>();
            trail.sharedMaterial = standard;
            trail.time = .2f;
            trail.widthMultiplier = .05f;
            var fx = BallSkinVfx.Attach(ball, trail);

            fx.Apply(profile);
            Assert.That(fx.ActiveSkin, Is.EqualTo("paddle.gemstone"));
            Assert.That(trail.sharedMaterial, Is.SameAs(gem));
            Assert.That(trail.time, Is.EqualTo(.4f).Within(1e-5f));
            Assert.That(trail.widthMultiplier, Is.EqualTo(.085f).Within(1e-5f));

            fx.Apply(null); // the opponent hits it with a normal paddle
            Assert.That(fx.ActiveSkin, Is.Null);
            Assert.That(trail.sharedMaterial, Is.SameAs(standard));
            Assert.That(trail.time, Is.EqualTo(.2f).Within(1e-5f));
            Assert.That(trail.widthMultiplier, Is.EqualTo(.05f).Within(1e-5f));
            Assert.That(BallSkinVfx.Attach(ball, trail), Is.SameAs(fx), "registering again reuses the same effect");
        }

        /// <summary>Create the ball effect prefab for paddle skin VFX test fixture.</summary>
        GameObject BallEffectPrefab()
        {
            var root = new GameObject("Effect");
            var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shell.name = "Glitter Shell";
            shell.transform.SetParent(root.transform, false);
            new GameObject("Glints").AddComponent<ParticleSystem>().transform.SetParent(root.transform, false);
            return root;
        }

        /// <summary>
        /// Verify behavior for ball sparkle goes out when the opponent hits with a standard paddle in the paddle
        /// skin VFX.
        /// </summary>
        [Test]
        public void BallSparkleGoesOutWhenTheOpponentHitsWithAStandardPaddle()
        {
            var prefab = BallEffectPrefab();
            try
            {
                profile.ballEffect = prefab;
                var fx = BallSkinVfx.Attach(ball, ball.AddComponent<TrailRenderer>());
                fx.Apply(profile);
                fx.Advance(1, true);
                var shell = ball.transform.Find("Effect/Glitter Shell").GetComponent<Renderer>();
                var emission = ball.GetComponentInChildren<ParticleSystem>().emission;
                Assert.That(shell.enabled, Is.True);
                Assert.That(emission.enabled, Is.True);

                fx.Apply(null);
                fx.Advance(1, true);
                Assert.That(shell.enabled, Is.False, "the glitter shell must not stay on a ball hit by a standard paddle");
                Assert.That(emission.enabled, Is.False);

                fx.Apply(profile);
                fx.Advance(1, true);
                Assert.That(shell.enabled, Is.True, "and it comes back with the next Gemstone hit");
                Assert.That(ball.transform.childCount, Is.EqualTo(1), "the same instance is reused");
            }
            finally { Object.DestroyImmediate(prefab); }
        }

        /// <summary>Verify that a pause keeps the effect but the next point starts standard.</summary>
        [Test]
        public void APauseKeepsTheEffectButTheNextPointStartsStandard()
        {
            var fx = BallSkinVfx.Attach(ball, ball.AddComponent<TrailRenderer>());
            fx.Apply(profile);
            fx.Advance(.1f, true);
            fx.Advance(5, false); // paused in mid-air: the ball does not move
            Assert.That(fx.ActiveSkin, Is.EqualTo("paddle.gemstone"));
            ball.transform.position += Vector3.right * 3; // carried to the next server
            fx.Advance(.1f, false);
            Assert.That(fx.ActiveSkin, Is.Null);
        }

        /// <summary>Verify that shipped library gives the dragon ruby paddle its dragon.</summary>
        [Test]
        public void ShippedLibraryGivesTheDragonRubyPaddleItsDragon()
        {
            var shipped = Resources.Load<PaddleSkinVfxLibrary>(PaddleSkinVfxLibrary.ResourcePath);
            var dragon = shipped.Find("paddle.dragonruby");
            Assert.IsNotNull(dragon);
            Assert.IsNotNull(dragon.trailMaterial);
            Assert.IsNotNull(dragon.impactEffect);
            var motion = dragon.ballEffect.GetComponent<DragonBallMotion>();
            Assert.IsNotNull(motion, "the dragon follows the ball by itself");
            Assert.That(motion.renderers.Length, Is.EqualTo(3), "dragon, sine ribbon, counter ribbon");
            foreach (var r in motion.renderers)
            {
                Assert.IsNotNull(r.sharedMaterial);
                Assert.IsFalse(r.enabled, "hidden until this paddle hits the ball");
                Assert.IsNotNull(r.GetComponent<MeshFilter>().sharedMesh);
            }
            foreach (var material in dragon.ballEffect.GetComponentsInChildren<Renderer>(true))
                Assert.IsFalse(material.sharedMaterial.shader.name.StartsWith("Hidden/"), material.name);
        }

        /// <summary>Verify that shipped library gives the blue phoenix paddle its phoenix.</summary>
        [Test]
        public void ShippedLibraryGivesTheBluePhoenixPaddleItsPhoenix()
        {
            var shipped = Resources.Load<PaddleSkinVfxLibrary>(PaddleSkinVfxLibrary.ResourcePath);
            var phoenix = shipped.Find("paddle.bluephoenix");
            Assert.IsNotNull(phoenix);
            Assert.IsNotNull(phoenix.trailMaterial);
            Assert.IsNotNull(phoenix.impactEffect);
            var motion = phoenix.ballEffect.GetComponent<PhoenixBallMotion>();
            Assert.IsNotNull(motion, "the phoenix follows the ball by itself");
            Assert.That(motion.renderers.Length, Is.EqualTo(3), "phoenix, blue fire ribbon, black smoke ribbon");
            Assert.That(motion.renderers[0].sharedMaterial.shader.name, Is.EqualTo("PickleVerse/VFX/Phoenix Spirit"));
            foreach (var r in motion.renderers)
            {
                Assert.IsNotNull(r.sharedMaterial);
                Assert.IsFalse(r.enabled, "hidden until this paddle hits the ball");
            }
            var ash = phoenix.ballEffect.GetComponentsInChildren<ParticleSystemRenderer>(true).Where(p => p.sharedMaterial.shader.name == "PickleVerse/VFX/Black Ash").ToArray();
            Assert.That(ash.Length, Is.GreaterThanOrEqualTo(3), "black ash and black flames along the wings and tail");
            Assert.That(motion.riders.Length, Is.EqualTo(motion.riderDistances.Length));
            foreach (var ps in phoenix.ballEffect.GetComponentsInChildren<ParticleSystem>(true).Concat(phoenix.impactEffect.GetComponentsInChildren<ParticleSystem>(true)))
                Assert.That(ps.main.maxParticles, Is.LessThanOrEqualTo(150), ps.name);
            foreach (var r in phoenix.ballEffect.GetComponentsInChildren<Renderer>(true).Concat(phoenix.impactEffect.GetComponentsInChildren<Renderer>(true)))
                Assert.IsFalse(r.sharedMaterial.shader.name.StartsWith("Hidden/"), r.name + " uses a shader that did not compile or was not found");
        }

        /// <summary>The Sakura's ball sheds tumbling cherry petals, sparkles and a pink glow that carries a pink light; a petal puff at contact.</summary>
        [Test]
        public void ShippedLibraryGivesTheSakuraPaddleItsPetals()
        {
            var shipped = Resources.Load<PaddleSkinVfxLibrary>(PaddleSkinVfxLibrary.ResourcePath);
            var sakura = shipped.Find("paddle.sakura");
            Assert.IsNotNull(sakura);
            Assert.That(sakura.trailMaterial.shader.name, Is.EqualTo("PickleVerse/VFX/Skin Trail"));
            Assert.IsNotNull(sakura.ballEffect);
            Assert.IsNotNull(sakura.impactEffect);
            var systems = sakura.ballEffect.GetComponentsInChildren<ParticleSystem>(true);
            var petals = systems.Single(p => p.name == "Petals");
            Assert.That(petals.main.simulationSpace, Is.EqualTo(ParticleSystemSimulationSpace.World), "petals stay where the ball shed them");
            Assert.That(petals.emission.rateOverDistance.constant, Is.GreaterThan(5), "shed along the flight");
            Assert.IsTrue(petals.main.startRotation3D && petals.rotationOverLifetime.enabled, "they tumble in 3D");
            Assert.That(petals.main.gravityModifier.constant, Is.InRange(.1f, .3f), "a soft fall");
            var petalRenderer = petals.GetComponent<ParticleSystemRenderer>();
            Assert.That(petalRenderer.renderMode, Is.EqualTo(ParticleSystemRenderMode.Mesh));
            Assert.That(petalRenderer.sharedMaterial.shader.name, Is.EqualTo("PickleVerse/VFX/Sakura Petal Particle"));
            Assert.IsNotNull(petalRenderer.sharedMaterial.GetTexture("_BaseMap"), "the petal sheet");
            var glow = systems.Single(p => p.name == "Pink Glow");
            Assert.IsTrue(glow.lights.enabled && glow.lights.light, "the glow carries a pink light");
            Assert.That(glow.lights.maxLights, Is.EqualTo(1));
            Assert.IsFalse(glow.lights.light.enabled, "the light is only a template for the light module");
            Assert.That(sakura.impactEffect.GetComponentsInChildren<ParticleSystem>(true).Length, Is.EqualTo(3), "petal puff, flash, sparkles");
            foreach (var ps in systems.Concat(sakura.impactEffect.GetComponentsInChildren<ParticleSystem>(true)))
                Assert.That(ps.main.maxParticles, Is.LessThanOrEqualTo(180), ps.name);
            foreach (var r in sakura.ballEffect.GetComponentsInChildren<Renderer>(true).Concat(sakura.impactEffect.GetComponentsInChildren<Renderer>(true)))
                Assert.IsFalse(r.sharedMaterial.shader.name.StartsWith("Hidden/"), r.name + " uses a shader that did not compile or was not found");
        }

        /// <summary>The K18's ball weaves three ribbons in the FPT colours that break into sparks at their ends; a white flash and three-colour sparks at contact.</summary>
        [Test]
        public void ShippedLibraryGivesTheK18PaddleItsThreeRibbons()
        {
            var shipped = Resources.Load<PaddleSkinVfxLibrary>(PaddleSkinVfxLibrary.ResourcePath);
            var k18 = shipped.Find("paddle.k18");
            Assert.IsNotNull(k18);
            Assert.That(k18.trailMaterial.shader.name, Is.EqualTo("PickleVerse/VFX/Skin Trail"));
            Assert.IsNotNull(k18.ballEffect);
            Assert.IsNotNull(k18.impactEffect);
            var ribbons = k18.ballEffect.GetComponent<K18BallRibbons>();
            Assert.IsNotNull(ribbons, "the ribbons follow the ball's own path");
            Assert.IsNotNull(ribbons.meshFilter);
            Assert.IsNotNull(ribbons.sparks);
            Assert.IsNotNull(ribbons.dust);
            var materials = ribbons.meshFilter.GetComponent<MeshRenderer>().sharedMaterials;
            Assert.That(materials.Length, Is.EqualTo(2), "ribbons and glows");
            Assert.That(materials[0].shader.name, Is.EqualTo("PickleVerse/VFX/K18 Ribbon"));
            Assert.That(K18BallRibbons.Colors, Is.EqualTo(new[] { new Color(1f, .1779f, .0086f), new Color(.0561f, .6724f, .0273f), new Color(.0080f, .2582f, 1f) }),
                "#FF7518, #43D62C, #168BFF");
            Assert.That(ribbons.sparks.main.simulationSpace, Is.EqualTo(ParticleSystemSimulationSpace.World), "the sparks stay where the ribbons shed them");
            Assert.That(k18.impactEffect.GetComponentsInChildren<ParticleSystem>(true).Length, Is.EqualTo(3), "flash, ring, spark burst");
            foreach (var ps in k18.ballEffect.GetComponentsInChildren<ParticleSystem>(true).Concat(k18.impactEffect.GetComponentsInChildren<ParticleSystem>(true)))
                Assert.That(ps.main.maxParticles, Is.LessThanOrEqualTo(400), ps.name);
            foreach (var r in k18.ballEffect.GetComponentsInChildren<Renderer>(true).Concat(k18.impactEffect.GetComponentsInChildren<Renderer>(true)))
                foreach (var m in r.sharedMaterials)
                    Assert.IsFalse(m.shader.name.StartsWith("Hidden/"), r.name + " uses a shader that did not compile or was not found");
        }

        /// <summary>The ribbons trail the ball, open into waves with age, end in sparks, fade when hidden, and allocate nothing per frame.</summary>
        [Test]
        public void TheK18RibbonsFollowTheBallAndFade()
        {
            var shipped = Resources.Load<PaddleSkinVfxLibrary>(PaddleSkinVfxLibrary.ResourcePath);
            var fx = Object.Instantiate(shipped.Find("paddle.k18").ballEffect);
            try
            {
                var ribbons = fx.GetComponent<K18BallRibbons>();
                var renderer = ribbons.meshFilter.GetComponent<Renderer>();
                var eye = new Vector3(0, 2, -8);
                ribbons.Restart(Vector3.zero);
                ribbons.SetShown(true);
                Vector3 Ball(float t) => new Vector3(t * 12, 1 + 4 * t - 4.9f * t * t, t * 2);
                for (int i = 1; i <= 30; i++)
                    ribbons.Step(1 / 60f, Ball(i / 60f), eye);
                Assert.That(ribbons.Fade, Is.EqualTo(1), "shown at once");
                Assert.That(ribbons.Count, Is.InRange(20, K18BallRibbons.History));
                Assert.IsTrue(renderer.enabled);
                var mesh = ribbons.meshFilter.sharedMesh;
                Assert.That(mesh.subMeshCount, Is.EqualTo(2));
                Assert.That(mesh.GetIndexCount(0) / 6, Is.EqualTo(K18BallRibbons.Ribbons * 2 * (K18BallRibbons.Points - 1)), "three ribbons and three hairlines");
                // the waves open with age: tight at the ball, wide a third of a second behind it
                Assert.That(K18BallRibbons.Weave(0, .5f, .5f).magnitude, Is.GreaterThan(K18BallRibbons.Weave(0, .5f, 0).magnitude * 3));
                Assert.That(K18BallRibbons.Weave(0, .3f, .4f), Is.Not.EqualTo(K18BallRibbons.Weave(1, .3f, .4f)), "the three ribbons weave apart");
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 31; i <= 90; i++)
                    ribbons.Step(1 / 60f, Ball(i / 60f), eye);
                Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1024), "nothing is allocated per frame");
                Assert.That(ribbons.SparksEmitted, Is.GreaterThan(100), "once the ribbons are long, sparks break off their ends");
                Assert.That(ribbons.DustEmitted, Is.GreaterThan(100), "fine dust along them");
                ribbons.SetShown(false);
                for (int i = 0; i < 30; i++)
                    ribbons.Step(1 / 60f, Ball(1.5f), eye);
                Assert.That(ribbons.Fade, Is.EqualTo(0), "gone after a quarter second once the opponent hits");
                Assert.IsFalse(renderer.enabled);
            }
            finally
            {
                Object.DestroyImmediate(fx);
            }
        }

        /// <summary>Verify that the phoenix mesh keeps its spine layout.</summary>
        [Test]
        public void ThePhoenixMeshKeepsItsSpineLayout()
        {
            var shipped = Resources.Load<PaddleSkinVfxLibrary>(PaddleSkinVfxLibrary.ResourcePath);
            var mesh = shipped.Find("paddle.bluephoenix").ballEffect.transform.Find("Phoenix").GetComponent<MeshFilter>().sharedMesh;
            var b = mesh.bounds;
            // x: beak at the front, tail tips 1.9 m behind; y: spread wings; z: the back, thin
            Assert.That(b.min.x, Is.InRange(-.08f, 0f), "beak");
            Assert.That(b.max.x, Is.InRange(1.6f, 2.0f), "tail");
            Assert.That(b.size.y, Is.InRange(1.2f, 1.7f), "wing span");
            Assert.That(b.size.z, Is.LessThan(.4f), "flat across the back");
            var attr = new List<Vector2>();
            mesh.GetUVs(1, attr);
            Assert.That(attr.Count, Is.EqualTo(mesh.vertexCount), "flap and ash weights");
            Assert.IsTrue(attr.Any(a => a.x > .9f) && attr.Any(a => a.x == 0), "wing tips flap, body and tail do not");
            Assert.IsTrue(attr.Any(a => a.y > .95f), "feather tips burn to ash");
            Assert.That(mesh.colors.Length + mesh.colors32.Length, Is.GreaterThan(0), "glow colour per vertex");
        }

        /// <summary>Verify that shipped library gives the gemstone paddle its effect.</summary>
        [Test]
        public void ShippedLibraryGivesTheGemstonePaddleItsEffect()
        {
            var shipped = Resources.Load<PaddleSkinVfxLibrary>(PaddleSkinVfxLibrary.ResourcePath);
            Assert.That(shipped, Is.Not.Null, "Resources/VFX/PaddleSkinVfxLibrary is missing");
            var gemstone = shipped.Find("paddle.gemstone");
            Assert.That(gemstone, Is.Not.Null);
            Assert.That(gemstone.trailMaterial, Is.Not.Null);
            Assert.That(gemstone.ballEffect, Is.Not.Null);
            Assert.That(gemstone.impactEffect, Is.Not.Null);
            Assert.That(gemstone.ballEffect.transform.Find("Glitter Shell"), Is.Not.Null);
            Assert.That(shipped.Find(ShopCatalog.DefaultPaddleId), Is.Null, "the standard paddle keeps the standard trail");
        }
    }
}
