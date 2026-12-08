// Mục đích tệp: kiểm thử phòng lưới trắng và chế độ trình diễn của khung xem vợt.
// Nhóm chức năng: kiểm thử tự động EditMode. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using NUnit.Framework;
using PickleVerse.Shop;
using UnityEngine;
using UnityEngine.Rendering;

namespace PickleVerse.Tests
{
    /// <summary>The white grid room of the detail view and the preview hand-over used by skin reveals.</summary>
    public sealed class PaddlePreviewRoomTests
    {
        GameObject studio;

        [TearDown]
        public void Clean()
        {
            if (studio)
                Object.DestroyImmediate(studio);
        }

        [Test]
        public void TheRoomIsAFloorAndFourWallsWithoutCeiling()
        {
            var mesh = PaddlePreviewRoom.BuildMesh();
            Assert.That(mesh.vertexCount, Is.EqualTo(20));
            Assert.That(mesh.bounds.size.x, Is.EqualTo(2 * PaddlePreviewRoom.HalfSize).Within(1e-4f));
            Assert.That(mesh.bounds.size.y, Is.EqualTo(PaddlePreviewRoom.Height).Within(1e-4f));
            Assert.That(mesh.bounds.min.y, Is.EqualTo(0).Within(1e-4f));
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void TheDefaultCameraLooksAtThePaddleFromTheFrontRight()
        {
            PaddlePreviewRoom.CameraPose(4.5f, out var position, out var rotation);
            Assert.That(position.magnitude, Is.EqualTo(4.5f).Within(1e-3f));
            Assert.That(position.x, Is.GreaterThan(0), "from the right, so the room corner shows on the left");
            Assert.That(position.z, Is.LessThan(-4), "in front of the paddle");
            Assert.That(Vector3.Dot(rotation * Vector3.forward, -position.normalized), Is.GreaterThan(.9999f));
        }

        [Test]
        public void TheRoomIsBuiltOnceOnThePreviewLayerAndRestoresTheStudio()
        {
            studio = new GameObject("Preview Studio");
            var key = new GameObject("Key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 4;
            key.transform.SetParent(studio.transform, false);
            var ambient = RenderSettings.ambientProbe;
            var room = PaddlePreviewRoom.Ensure(studio.transform);
            Assert.That(PaddlePreviewRoom.Ensure(studio.transform), Is.SameAs(room));
            Assert.That(room.gameObject.layer, Is.EqualTo(30));
            var renderer = room.GetComponent<MeshRenderer>();
            Assert.That(renderer.sharedMaterial, Is.Not.Null, "Resources/Shop/GridRoom");
            Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("PickleVerse/Shop/Grid Room"));
            Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            // the floor sits under the paddle centre, the paddle (2 units tall) in the middle of the room
            Assert.That(room.transform.localPosition.y, Is.EqualTo(-PaddlePreviewRoom.FloorBelowCentre * PaddlePreviewRoom.PaddleScale).Within(1e-3f));

            room.SetLighting(.02f);
            Assert.That(key.intensity, Is.LessThan(1.2f), "the key keeps a quarter, like a spotlight");
            room.ResetLighting();
            Assert.That(key.intensity, Is.EqualTo(4));
            Assert.That(RenderSettings.ambientProbe, Is.EqualTo(ambient));
        }

        [Test]
        public void ADirectedPreviewAsksToSkipAndIsReleasedWhereTheRevealEnded()
        {
            studio = new GameObject("Preview Studio");
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(studio.transform, false);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(studio.transform, false);
            camera.transform.localPosition = new Vector3(0, 0, -4.5f);
            var preview = new GameObject("Preview").AddComponent<PaddlePreview>();
            preview.transform.SetParent(studio.transform, false);
            preview.pivot = pivot;
            preview.models = new GameObject[0];
            preview.UseCamera(camera);
            int presented = 0, withdrawn = 0, skips = 0;
            System.Action<PaddlePreview> onPresented = p => presented++, onWithdrawn = p => withdrawn++;
            PaddlePreview.Presented += onPresented;
            PaddlePreview.Withdrawn += onWithdrawn;
            try
            {
                preview.Present();
                Assert.That(preview.Presenting && presented == 1);
                preview.Directed = true;
                preview.SkipRequested += () => skips++;
                preview.ZoomBy(.2f);
                preview.ToggleRotation();
                Assert.That(skips, Is.EqualTo(2));
                Assert.That(preview.zoom, Is.EqualTo(1));
                pivot.localRotation = Quaternion.Euler(0, 40, 0);
                camera.transform.localRotation = Quaternion.Euler(10, 20, 0);
                preview.ResetView();
                Assert.That(pivot.localEulerAngles.y, Is.EqualTo(40).Within(.01f), "a directed preview keeps the reveal's pose");
                preview.Release(123, -8);
                Assert.That(preview.Directed, Is.False);
                Assert.That(preview.yaw, Is.EqualTo(123));
                Assert.That(preview.pitch, Is.EqualTo(-8));
                Assert.That(camera.transform.localRotation, Is.EqualTo(Quaternion.identity), "the camera looks at the paddle again");
                Assert.That(camera.transform.localPosition, Is.EqualTo(new Vector3(0, 0, -4.5f)));
                preview.Withdraw();
                preview.Withdraw();
                Assert.That(withdrawn, Is.EqualTo(1));
            }
            finally
            {
                PaddlePreview.Presented -= onPresented;
                PaddlePreview.Withdrawn -= onWithdrawn;
            }
        }
    }
}
