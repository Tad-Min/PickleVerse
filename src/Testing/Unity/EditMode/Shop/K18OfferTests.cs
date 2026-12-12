// Mục đích tệp: kiểm thử mục cửa hàng của vợt K18 (lời tri ân khóa K18, model, kích thước, mô tả hiệu ứng, thứ tự trong cửa hàng).
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Linq;
using NUnit.Framework;
using PickleVerse.Shop;
using UnityEditor;
using UnityEngine;

namespace PickleVerse.Tests
{
    public sealed class K18OfferTests
    {
        const string Id = "paddle.k18";
        static ShopCatalog Catalog => AssetDatabase.LoadAssetAtPath<ShopCatalog>("Assets/Resources/Shop/Shop Catalog.asset");
        static PaddleOffer Offer => Catalog.Find(Id);

        /// <summary>The K18 is a premium skin sold for Elite Token only, and the newest one: it leads the shop.</summary>
        [Test]
        public void IsThePremiumNewestSkin()
        {
            Assert.IsNotNull(Offer);
            Assert.That(Offer.title, Is.EqualTo("K18"));
            Assert.IsTrue(Offer.gemstone);
            Assert.That(Offer.Price(ShopCurrency.Tokenpad), Is.EqualTo(0));
            Assert.That(Offer.Price(ShopCurrency.Elite), Is.EqualTo(900));
            Assert.That(Catalog.paddles[Catalog.NewestFirst()[0]].id, Is.EqualTo(Id), "the newest skin leads the shop");
        }

        /// <summary>The description says what the paddle is for: a tribute to the four university years of the K18 class at FPT University.</summary>
        [Test]
        public void TheDescriptionIsATributeToTheK18Class()
        {
            Assert.That(Offer.description, Does.StartWith("Tri ân bốn năm đại học của khóa K18 tại Trường Đại học FPT."));
            Assert.That(Offer.description, Does.Contain("cóc FPT").And.Contain("logo FPT"));
        }

        /// <summary>Shop, match and replay models: head and grip on the K18 shader, every map, cosmetic only, in budget.</summary>
        [Test]
        public void HasEveryModelTheGameNeeds()
        {
            Assert.IsNotNull(Offer.previewPrefab);
            Assert.IsNotNull(Offer.gameplayPrefab);
            Assert.IsNotNull(Offer.thumbnail);
            var replay = Resources.Load<GameObject>("ReplayEquipment/" + Id);
            Assert.IsNotNull(replay);
            foreach (var prefab in new[] { Offer.previewPrefab, Offer.gameplayPrefab, replay })
            {
                var renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
                Assert.That(renderers.Length, Is.EqualTo(2), prefab.name + ": head and grip");
                Assert.IsTrue(renderers.All(r => r.sharedMaterial && r.sharedMaterial.shader.name == "PickleVerse/Paddle/K18"), prefab.name);
                Assert.IsTrue(renderers.All(r => r.sharedMaterial.GetTexture("_BaseMap") && r.sharedMaterial.GetTexture("_BumpMap") && r.sharedMaterial.GetTexture("_MaskMap")
                    && r.sharedMaterial.GetTexture("_RevealMap")), prefab.name + ": colour, relief, mask and reveal maps");
                Assert.IsEmpty(prefab.GetComponentsInChildren<Collider>(true), prefab.name + ": cosmetic only");
                int triangles = prefab.GetComponentsInChildren<MeshFilter>(true).Sum(f => (int)(f.sharedMesh.GetIndexCount(0) / 3));
                Assert.That(triangles, Is.InRange(15000, 32000), prefab.name);
                var head = prefab.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name.Contains("Head"));
                Assert.IsTrue(head.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), prefab.name + ": the face flattens for the black paddle");
            }
            Assert.IsFalse(ShaderUtil.ShaderHasError(Shader.Find("PickleVerse/Paddle/K18")));
        }

        /// <summary>Outside the reveal the paddle shows every part: the material defaults reveal all and leave nothing black.</summary>
        [Test]
        public void TheMaterialShowsTheFinishedPaddle()
        {
            foreach (var r in Offer.previewPrefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.sharedMaterial;
                Assert.That(m.GetVector("_K18RevA"), Is.EqualTo(new Vector4(1.5f, 1.5f, 1.5f, 1.5f)), m.name + ": carbon, circuits, toad, K18");
                Assert.That(m.GetVector("_K18RevB"), Is.EqualTo(new Vector4(1.5f, 1.5f, 1.5f, 1.5f)), m.name + ": rim, grip, F, P");
                var c = m.GetVector("_K18RevC");
                Assert.That(c.x, Is.EqualTo(1.5f), m.name + ": T");
                Assert.That(c.y, Is.EqualTo(0), m.name + ": not black");
                Assert.That(m.GetFloat("_Flatten"), Is.EqualTo(r.name.Contains("Head") ? 1 : 0), m.name + ": only the face (it alone has the second UV set) may lie flat");
            }
        }

        /// <summary>The K18 fills the same volume as the other shop paddles.</summary>
        [Test]
        public void FillsTheSameVolumeAsTheOtherShopPaddles()
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (var f in Offer.previewPrefab.GetComponentsInChildren<MeshFilter>())
            {
                var m = f.transform.localToWorldMatrix;
                var b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                    else bounds.Encapsulate(p);
                }
            }
            Assert.That(bounds.size.y, Is.EqualTo(2).Within(.06f), "two units tall");
            Assert.That(bounds.size.x, Is.InRange(.85f, 1.05f));
            Assert.That(bounds.size.z, Is.InRange(.10f, .25f), "a paddle, not a slab");
            Assert.That(bounds.center.y, Is.EqualTo(0).Within(.05f));
        }

        /// <summary>The face is a real relief on both sides (carved toad, K18, circuits).</summary>
        [Test]
        public void TheFaceIsARealReliefOnBothSides()
        {
            var head = Offer.previewPrefab.GetComponentsInChildren<MeshFilter>().Single(f => f.name.Contains("Head"));
            Assert.That(head.sharedMesh.GetIndexCount(0) / 3, Is.GreaterThan(9000), "frame plus a displaced front and back");
        }

        /// <summary>The shop details describe the ball effect and the reveal.</summary>
        [Test]
        public void ShopDetailsDescribeTheEffect()
        {
            Assert.IsTrue(Offer.HasEffect);
            Assert.That(Offer.effectTitle, Is.EqualTo("BA NGUỒN NĂNG LƯỢNG FPT"));
            Assert.That(Offer.effectDetails, Does.Contain("cam, xanh lá, xanh dương").And.Contain("18 ngọn đuốc").And.Contain("người cầm vợt này"));
            var bullets = ShopEffectPanel.Bullets(Offer.effectDetails).Split('\n');
            Assert.That(bullets.Length, Is.EqualTo(Offer.effectDetails.Split('\n').Length));
        }
    }
}
