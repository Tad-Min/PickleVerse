// Mục đích tệp: dựng bằng mã các phần nhẹ của cảnh Sakura (cỏ, bầu trời, đồng cỏ, dải gió) khi mở màn trình diễn.
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace PickleVerse.VFX
{
    /// <summary>
    /// The light parts of the Sakura reveal's land, made in code instead of shipped: the grass blades (bent on the GPU by
    /// SakuraGrass.shader), the sky dome, the meadow and the wind ribbons. Stage space (metres, y up, z away from the camera).
    /// </summary>
    public static class SakuraLand
    {
        public const int GrassSegments = 3, RibbonCount = 6, RibbonPoints = 60;
        static readonly Vector3 RockCentre2D = new Vector3(-3.6f, 0, 6.2f);

        [StructLayout(LayoutKind.Sequential)]
        struct GrassVertex                    // attributes in Unity's stream order: position, colour, uv0, uv1, uv2
        {
            public Vector3 root;
            public Color32 tip;
            public ushort s, side;
            public ushort h, w, dir, lean;
            public ushort phase, unused;
        }

        /// <summary>
        /// Blades round the outcrop (thinning out with distance) and in the meadow in front of the camera and round the paddle, as in the
        /// demo: 7 to 22 cm tall (some longer), leaning every way, the tips green or straw.
        /// </summary>
        public static Mesh Grass(int aroundRock, int inFront, Vector3 rock, int seed = 11)
        {
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();
            int n = aroundRock + inFront, perBlade = (GrassSegments + 1) * 2;
            var vertices = new GrassVertex[n * perBlade];
            var indices = new int[n * GrassSegments * 6];
            for (int i = 0; i < n; i++)
            {
                Vector3 root;
                if (i < aroundRock)
                {
                    float r = 1.55f + 3.0f * Mathf.Pow(R(), 1.6f), a = R() * 6.2831853f;
                    root = new Vector3(rock.x + r * Mathf.Cos(a), 0, rock.z + r * Mathf.Sin(a));
                }
                else
                    root = new Vector3(Mathf.Lerp(-3.2f, 3.2f, R()), 0, Mathf.Lerp(-3.4f, 4.5f, R()));
                float h = Mathf.Lerp(.07f, .22f, R()) * (R() < .15f ? 1.5f : 1);
                float w = Mathf.Lerp(.0035f, .0065f, R()), dir = R() * 6.2831853f, lean = Mathf.Lerp(.05f, .45f, R()), phase = R() * 6.2831853f;
                Color tip = R() < .12f ? new Color(.62f, .58f, .28f) : new Color(.40f, .55f, .16f) * Mathf.Lerp(.8f, 1.15f, R());
                var tip32 = (Color32)tip;
                ushort hh = Half(h), ww = Half(w), dd = Half(dir), ll = Half(lean), pp = Half(phase);
                int b = i * perBlade;
                for (int k = 0; k <= GrassSegments; k++)
                    for (int e = 0; e < 2; e++)
                    {
                        ref var v = ref vertices[b + k * 2 + e];
                        v.root = root;
                        v.s = Half(k / (float)GrassSegments);
                        v.side = Half(e == 0 ? -1 : 1);
                        v.h = hh; v.w = ww; v.dir = dd; v.lean = ll; v.phase = pp;
                        v.tip = tip32;
                    }
                int t = i * GrassSegments * 6;
                for (int k = 0; k < GrassSegments; k++, t += 6)
                {
                    int a0 = b + 2 * k;
                    indices[t] = a0; indices[t + 1] = a0 + 1; indices[t + 2] = a0 + 3;
                    indices[t + 3] = a0; indices[t + 4] = a0 + 3; indices[t + 5] = a0 + 2;
                }
            }
            var mesh = new Mesh { name = "Sakura Grass", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertexBufferParams(vertices.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float16, 2));
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, quiet);
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length, quiet);
            mesh.subMeshCount = 1;
            var bounds = new Bounds(new Vector3(-.5f, .2f, 3.5f), new Vector3(15, .8f, 17));
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices.Length) { bounds = bounds, vertexCount = vertices.Length }, quiet);
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>A sphere seen from inside, centred on the stage.</summary>
        public static Mesh Dome(float radius, int rings = 24, int segments = 48)
        {
            var v = new Vector3[(rings + 1) * (segments + 1)];
            var tris = new int[rings * segments * 6];
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= segments; s++)
                {
                    float th = Mathf.PI * r / rings, ph = 2 * Mathf.PI * s / segments;
                    v[r * (segments + 1) + s] = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * radius;
                }
            int t = 0;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    int a = r * (segments + 1) + s, b = a + segments + 1;
                    tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                    tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
                }
            var mesh = new Mesh { name = "Sakura Sky", vertices = v, triangles = tris };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * radius * 2);
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>The meadow of the demo: 120 by 65 m, from 20 m behind the paddle to 45 m in front of it.</summary>
        public static Mesh Meadow()
        {
            var mesh = new Mesh { name = "Sakura Meadow" };
            mesh.vertices = new[] { new Vector3(-60, 0, -20), new Vector3(-60, 0, 45), new Vector3(60, 0, 45), new Vector3(60, 0, -20) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>The six wind ribbons, rewritten each frame by <see cref="WriteRibbons"/>.</summary>
        public static Mesh Ribbons(out Vector3[] positions, out Color32[] colors)
        {
            int n = RibbonCount * RibbonPoints * 2;
            positions = new Vector3[n];
            colors = new Color32[n];
            var uv = new Vector2[n];
            var tris = new int[RibbonCount * (RibbonPoints - 1) * 6];
            int t = 0;
            for (int k = 0; k < RibbonCount; k++)
                for (int i = 0; i < RibbonPoints; i++)
                {
                    int b = (k * RibbonPoints + i) * 2;
                    uv[b] = new Vector2(i / (RibbonPoints - 1f), -1);
                    uv[b + 1] = new Vector2(i / (RibbonPoints - 1f), 1);
                    if (i == RibbonPoints - 1)
                        continue;
                    tris[t++] = b; tris[t++] = b + 1; tris[t++] = b + 3;
                    tris[t++] = b; tris[t++] = b + 3; tris[t++] = b + 2;
                }
            var mesh = new Mesh { name = "Sakura Wind Ribbons" };
            mesh.MarkDynamic();
            mesh.vertices = positions;
            mesh.colors32 = colors;
            mesh.uv = uv;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(new Vector3(0, 1.2f, 0), new Vector3(8, 3, 8));
            return mesh;
        }

        /// <summary>Ribbons spiralling up the whirlwind's funnel (the demo's ribbons_mesh); alpha is their strength.</summary>
        public static void WriteRibbons(Mesh mesh, Vector3[] positions, Color32[] colors, float t, float strength, float spin, float radius)
        {
            for (int k = 0; k < RibbonCount; k++)
            {
                float th0 = 2 * Mathf.PI * k / RibbonCount + spin * t * 1.15f, z0 = .05f + .35f * (k % 3);
                for (int i = 0; i < RibbonPoints; i++)
                {
                    float u = i / (RibbonPoints - 1f), y = z0 + u * 1.9f;
                    float r = radius * (.75f + .28f * y) * 1.04f, th = th0 + u * 4.2f;
                    var p = new Vector3(r * Mathf.Cos(th), y, r * Mathf.Sin(th));
                    float w = .022f + .02f * Mathf.Sin(Mathf.PI * u);
                    float fade = Mathf.Pow(Mathf.Sin(Mathf.PI * u), 1.5f) * strength * .65f;
                    var c = new Color32(255, 158, 204, (byte)(Mathf.Clamp01(fade) * 255));
                    int b = (k * RibbonPoints + i) * 2;
                    positions[b] = p - Vector3.up * w;
                    positions[b + 1] = p + Vector3.up * w;
                    colors[b] = colors[b + 1] = c;
                }
            }
            mesh.vertices = positions;
            mesh.colors32 = colors;
        }

        static ushort Half(float x) => Mathf.FloatToHalf(x);
    }
}
