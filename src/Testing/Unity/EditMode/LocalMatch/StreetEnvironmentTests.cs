// Mục đích tệp: kiểm thử khu phố quanh sân (Sân phố): đúng chỗ, đủ nhẹ và không đụng tới phần thi đấu.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Linq;
using NUnit.Framework;
using PickleVerse.LocalMatch;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PickleVerse.Tests
{
    /// <summary>The street is decoration with baked light: it must stay cheap, silent to physics and clear of the court.</summary>
    [TestFixture("Professional")]
    [TestFixture("LowPoly")]
    public sealed class StreetEnvironmentTests
    {
        const int TriangleBudget = 540000, RendererBudget = 60;
        readonly string venue;
        GameObject court, crowd;
        StadiumEnvironment stadium;
        Transform street;

        public StreetEnvironmentTests(string venue) => this.venue = venue;

        [SetUp]
        public void SetUp()
        {
            court = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Courts/" + venue + ".prefab"));
            crowd = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Audience/" + venue + ".prefab"));
            stadium = court.GetComponent<StadiumEnvironment>();
            street = court.transform.Find("San Pho");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(court);
            Object.DestroyImmediate(crowd);
            StadiumEnvironment.PublishEnvironmentGlobals(null, 0);
        }

        MeshRenderer[] Parts => street.GetComponentsInChildren<MeshRenderer>();

        [Test]
        public void CourtStandsInTheStreet()
        {
            Assert.That(street, Is.Not.Null);
            Assert.That(court.transform.Find("Sunset District"), Is.Null, "the old district must be gone");
            Assert.That(stadium.HasStreet && stadium.streetPanoDay && stadium.streetPanoNight && stadium.sunShadowMask, Is.True);
            foreach (var r in Parts)
                Assert.That(r.sharedMaterial && r.sharedMaterial.shader.name.StartsWith("PickleVerse/Environment/Street "), Is.True, r.name);
        }

        [Test]
        public void StreetStaysWithinTheRenderBudget()
        {
            long triangles = Parts.Sum(r => (long)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3);
            Assert.That(triangles, Is.LessThan(TriangleBudget));
            Assert.That(Parts.Length, Is.LessThan(RendererBudget));
            foreach (var r in Parts)
            {
                Assert.That(r.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off), r.name + " would be drawn again into the shadow map");
                Assert.That(r.GetComponent<MeshFilter>().sharedMesh.isReadable, Is.False, r.name + " keeps a second copy in memory");
            }
            Assert.That(street.GetComponentsInChildren<Light>(true), Is.Empty, "street light is baked");
        }

        [Test]
        public void StreetNeverTouchesPhysicsOrPlay()
        {
            Assert.That(street.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(street.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
            Assert.That(stadium.poleLights.Count(l => l), Is.EqualTo(4));
            Assert.That(new[] { stadium.nearEntrance, stadium.farEntrance, stadium.nearResult, stadium.farResult }.All(t => t), Is.True);
            float surface = stadium.competitionSurface.GetComponent<Renderer>().bounds.max.y;
            Assert.That(surface, Is.EqualTo(0).Within(.002f), "the rules plane is y = 0");
        }

        [Test]
        public void DayAndNightUseTheSameSkyAndWeight()
        {
            stadium.ApplyNight(1, true);
            Assert.That(Shader.GetGlobalFloat("_PV_NightGlow"), Is.EqualTo(1));
            Assert.That(Shader.GetGlobalTexture("_PV_StreetPanoNight"), Is.SameAs(stadium.streetPanoNight));
            Assert.That(Shader.GetGlobalVector("_PV_StreetGrade").y, Is.EqualTo(stadium.streetExposure.y).Within(1e-4));
            stadium.ApplyNight(0, true);
            Assert.That(Shader.GetGlobalFloat("_PV_NightGlow"), Is.Zero);
        }

        [Test]
        public void SpectatorsSitOnTheStands()
        {
            var fans = crowd.GetComponentsInChildren<AudienceSpectator>(true);
            Assert.That(fans.Length, Is.GreaterThanOrEqualTo(16));
            foreach (var fan in fans)
            {
                var p = fan.transform.position;
                Assert.That(Mathf.Abs(p.x), Is.InRange(10.2f, 13.4f), fan.name);
                Assert.That(Mathf.Abs(p.z), Is.LessThan(8.6f), fan.name);
                Assert.That(Vector3.Dot(fan.transform.forward, new Vector3(-Mathf.Sign(p.x), 0, 0)), Is.GreaterThan(.8f), fan.name + " looks away from the court");
            }
            for (int i = 0; i < fans.Length; i++)
                for (int k = i + 1; k < fans.Length; k++)
                    Assert.That(Vector3.Distance(fans[i].transform.position, fans[k].transform.position), Is.GreaterThan(.45f), fans[i].name + " and " + fans[k].name + " share a seat");
        }
    }

    /// <summary>Import rules that keep the street sharp on a PC and small on a phone.</summary>
    public sealed class StreetTextureTests
    {
        static string[] Paths() => AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/EnvironmentContent/SanPho/Textures" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();

        [Test]
        public void TexturesAreCompressedAndBoundedPerPlatform()
        {
            Assert.That(Paths().Length, Is.GreaterThan(20));
            foreach (string path in Paths())
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.isReadable, Is.False, path);
                Assert.That(importer.GetPlatformTextureSettings("Android").maxTextureSize, Is.LessThanOrEqualTo(2048), path);
                var pc = importer.GetPlatformTextureSettings("Standalone");
                bool table = path.Contains("SP_Sky_");
                var allowed = table ? new[] { TextureImporterFormat.RGBAHalf } : new[] { TextureImporterFormat.BC4, TextureImporterFormat.BC5, TextureImporterFormat.BC6H, TextureImporterFormat.BC7 };
                Assert.That(allowed, Has.Member(pc.format), path);
            }
        }

        [Test]
        public void SurfacesHaveMipmapsSoTheyDoNotShimmer()
        {
            foreach (string path in Paths().Where(p => p.Contains("SP_Colour") || p.Contains("SP_Light") || p.Contains("SP_Tile") || p.Contains("SP_Ground") || p.Contains("SP_Leaves")))
                Assert.That(((TextureImporter)AssetImporter.GetAtPath(path)).mipmapEnabled, Is.True, path);
        }
    }
}
