// Mục đích tệp: kiểm thử quả trứng của màn trình diễn Blue Phoenix, được dựng bằng mã khi mở xem vợt.
// Nhóm chức năng: kiểm thử tự động EditMode. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Linq;
using NUnit.Framework;
using PickleVerse.VFX;
using UnityEngine;

namespace PickleVerse.Tests.VFX
{
    /// <summary>The Blue Phoenix egg, made in code for the reveal: small, shaped like the demo's, its shards fly as staged.</summary>
    public sealed class BluePhoenixEggTests
    {
        [Test]
        public void TheEggIsMadeInCodeAndStaysInBudget()
        {
            var data = SkinReveal.Load("paddle.bluephoenix");
            Assert.That(data, Is.Not.Null, "Resources/VFX/Reveals/paddle.bluephoenix is missing (PickleVerse/VFX/Build skin reveals).");
            var mesh = BluePhoenixReveal.EggMesh(data.eggHeight, data.eggRadius, out var seeds, out var centres, out var velocities, out var spins, out var origin);
            try
            {
                Assert.That(mesh.vertexCount, Is.InRange(3000, 8000));
                Assert.That((long)mesh.GetIndexCount(0) / 3, Is.LessThan(8000));
                Assert.That(mesh.bounds.min.y, Is.EqualTo(0).Within(1e-3f));
                Assert.That(mesh.bounds.max.y, Is.EqualTo(data.eggHeight).Within(1e-3f));
                Assert.That(mesh.bounds.extents.x, Is.EqualTo(data.eggRadius).Within(.01f));
                // the shader holds 40 shards; some stay on the floor, the rest fly up and out
                Assert.That(seeds, Has.Length.EqualTo(40));
                int stays = centres.Count(c => c.w > .5f);
                Assert.That(stays, Is.InRange(1, 12));
                for (int k = 0; k < 34; k++)
                    if (centres[k].y > data.eggHeight * .5f)
                        Assert.That(velocities[k].y, Is.GreaterThan(.5f), "shard " + k + " of the upper half flies up");
                Assert.That(spins.Take(34).All(w => w.magnitude > 5), "every shard spins");
                Assert.That(origin.y, Is.InRange(data.eggHeight * .5f, data.eggHeight), "the first crack is high on the shell");
                Assert.That(origin.z, Is.LessThan(0), "on the side that faces the camera");
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
