// Mục đích tệp: cánh hoa anh đào rơi và xoáy trong màn trình diễn Sakura (mô phỏng và lưới động).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace PickleVerse.VFX
{
    /// <summary>
    /// The petals of the Sakura reveal, ported from the Blender demo's Petals class (stage space, metres, y up). Each petal is free
    /// (breeze, gravity, flutter), held by the whirlwind (it turns round the stage axis at the given spin and settles on the funnel's
    /// radius) or swept straight across the lens by the closing gust. Fixed arrays and one dynamic mesh of six vertices a petal: nothing is
    /// allocated while the reveal plays.
    /// </summary>
    public sealed class SakuraPetals
    {
        public const byte Free = 0, Held = 1, Swept = 2;

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 position;
            public ushort nx, ny, nz, nw;
            public Color32 color;
            public ushort u, v;
        }

        readonly int capacity;
        readonly Vector3[] p, vel, rot, spinAxis;
        readonly float[] age, life, size, seed, tint;
        readonly byte[] cap, cell;
        readonly Vertex[] vertices;
        int count;

        /// <summary>The mesh the petals are drawn with (stage space).</summary>
        public Mesh Mesh { get; }
        public int Count => count;
        public int Capacity => capacity;

        public SakuraPetals(int capacity)
        {
            this.capacity = capacity;
            p = new Vector3[capacity];
            vel = new Vector3[capacity];
            rot = new Vector3[capacity];
            spinAxis = new Vector3[capacity];
            age = new float[capacity];
            life = new float[capacity];
            size = new float[capacity];
            seed = new float[capacity];
            tint = new float[capacity];
            cap = new byte[capacity];
            cell = new byte[capacity];
            vertices = new Vertex[capacity * 6];
            Mesh = new Mesh { name = "Sakura Petals" };
            Mesh.MarkDynamic();
            Mesh.SetVertexBufferParams(capacity * 6,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float16, 4),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2));
            var indices = new ushort[capacity * 12];
            for (int i = 0; i < capacity; i++)
            {
                int b = i * 6, k = i * 12;
                // root row 0 1 2, tip row 3 4 5: folded along the middle
                indices[k] = (ushort)b; indices[k + 1] = (ushort)(b + 4); indices[k + 2] = (ushort)(b + 1);
                indices[k + 3] = (ushort)b; indices[k + 4] = (ushort)(b + 3); indices[k + 5] = (ushort)(b + 4);
                indices[k + 6] = (ushort)(b + 1); indices[k + 7] = (ushort)(b + 5); indices[k + 8] = (ushort)(b + 2);
                indices[k + 9] = (ushort)(b + 1); indices[k + 10] = (ushort)(b + 4); indices[k + 11] = (ushort)(b + 5);
            }
            Mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
            Mesh.SetIndexBufferData(indices, 0, 0, indices.Length, MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds);
            Mesh.subMeshCount = 1;
            Mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            Mesh.bounds = new Bounds(new Vector3(0, 10, 0), new Vector3(90, 30, 90));
        }

        public void Clear()
        {
            count = 0;
            Mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        }

        /// <summary>A new petal; ignored when the mesh is full.</summary>
        public void Add(System.Random random, Vector3 position, Vector3 velocity, float lifetime, float petalSize, byte kind)
        {
            if (count >= capacity)
                return;
            int i = count++;
            p[i] = position;
            vel[i] = velocity;
            rot[i] = new Vector3(Gauss(random), Gauss(random), Gauss(random)) * 2;
            spinAxis[i] = new Vector3(Gauss(random), Gauss(random), Gauss(random)) * 4;
            age[i] = 0;
            life[i] = lifetime;
            size[i] = petalSize;
            seed[i] = (float)random.NextDouble() * 50;
            tint[i] = (float)random.NextDouble();
            cap[i] = kind;
            cell[i] = (byte)random.Next(4);
        }

        /// <summary>
        /// One step of the demo's simulation. breeze, vortex (0..1), spin (rad/s) and radius (m) are the timeline channels; burst blows
        /// every petal out of the whirlwind once.
        /// </summary>
        public void Step(float dt, float t, float breeze, float vortex, float spin, float radius, bool burst, System.Random random)
        {
            float relax = 1 - Mathf.Exp(-dt * 2), turn = 1 + 2 * vortex;
            var wind = new Vector3(1.3f, .15f, -.35f) * (breeze * 2.5f);
            for (int i = 0; i < count; i++)
            {
                age[i] += dt;
                var q = p[i];
                if (age[i] >= life[i] || Mathf.Abs(q.x) > 40 || Mathf.Abs(q.y) > 40 || Mathf.Abs(q.z) > 40 || float.IsNaN(q.x))
                {
                    Remove(i--);
                    continue;
                }
                float s = seed[i];
                var sway = new Vector3(Mathf.Sin(2.3f * t + s) * .8f, 0, Mathf.Cos(1.9f * t + 1.7f * s) * .5f);
                Vector3 next;
                if (cap[i] == Swept)
                    next = q + (vel[i] + sway * .3f) * dt;
                else
                {
                    var vFree = vel[i] + (sway + wind + new Vector3(0, -1.3f, 0) - 3 * vel[i]) * dt;
                    var free = q + vFree * dt;
                    float w = vortex * (cap[i] == Held ? 1 : vortex);
                    if (w > 0)
                    {
                        float r = Mathf.Sqrt(q.x * q.x + q.z * q.z) + 1e-6f, th = Mathf.Atan2(q.z, q.x);
                        float target = radius * (.75f + .28f * Mathf.Clamp(q.y, 0, 3)) * (1 + .10f * Mathf.Sin(s * 3));
                        float rNew = r + (target - r) * relax;
                        float thNew = th + spin * (1 + .25f * Mathf.Sin(s)) * dt;
                        float yNew = q.y + (.45f * Tanh(1.5f - q.y) + .35f * Mathf.Sin(s + 2.5f * t)) * dt;
                        var held = new Vector3(rNew * Mathf.Cos(thNew), yNew, rNew * Mathf.Sin(thNew));
                        next = free * (1 - w) + held * w;
                    }
                    else
                        next = free;
                    vel[i] = (next - q) / dt;
                }
                if (burst && cap[i] != Swept)
                {
                    float th = Mathf.Atan2(q.z, q.x);
                    float kick = 2.5f + 2.5f * (float)random.NextDouble();
                    vel[i] = vel[i] * .3f + new Vector3(Mathf.Cos(th) * kick, 1, Mathf.Sin(th) * kick);
                    if (cap[i] == Held)
                        cap[i] = Free;
                }
                rot[i] += spinAxis[i] * (dt * turn);
                if (next.y < .01f)
                {
                    next.y = .01f;
                    vel[i] *= .1f;
                    spinAxis[i] *= .1f;
                    life[i] = Mathf.Min(life[i], age[i] + .8f);
                }
                p[i] = next;
            }
        }

        void Remove(int i)
        {
            int last = --count;
            if (i == last)
                return;
            p[i] = p[last]; vel[i] = vel[last]; rot[i] = rot[last]; spinAxis[i] = spinAxis[last];
            age[i] = age[last]; life[i] = life[last]; size[i] = size[last]; seed[i] = seed[last]; tint[i] = tint[last];
            cap[i] = cap[last]; cell[i] = cell[last];
        }

        /// <summary>Writes the petals into the mesh: grown in and shrunk out over their life, faded near the lens.</summary>
        public void Upload(Vector3 eye)
        {
            // template in petal units: length along x, width along y, the sides and the tip cupped up along z (texture cell = square)
            const float h = .568f, cupSide = .12f, cupTip = .068f;
            var light = new Color(1, .72f, .84f);
            for (int i = 0; i < count; i++)
            {
                float a = age[i] / life[i];
                float k = size[i] * Smooth(0, .08f, a) * (1 - Smooth(.85f, 1, a)) * Smooth(.10f, .30f, Vector3.Distance(p[i], eye));
                Rotation(rot[i], out var ax, out var ay, out var az);
                var n = az;
                ushort nx = Mathf.FloatToHalf(n.x), ny = Mathf.FloatToHalf(n.y), nz = Mathf.FloatToHalf(n.z), nw = Mathf.FloatToHalf(0);
                float tt = tint[i];
                var c = new Color32((byte)(255 * (1 - .05f * tt)), (byte)(255 * (1 - .417f * tt)), (byte)(255 * (1 - .238f * tt)), 13);
                int b = i * 6;
                int cu = cell[i] & 1, cv = cell[i] >> 1;
                for (int row = 0; row < 2; row++)
                    for (int col = 0; col < 3; col++)
                    {
                        float x = row == 0 ? -h : h, y = (col - 1) * h, z = (col == 1 ? 0 : cupSide) + (row == 1 ? cupTip : 0);
                        ref var vtx = ref vertices[b + row * 3 + col];
                        vtx.position = p[i] + (ax * x + ay * y + az * z) * k;
                        vtx.nx = nx; vtx.ny = ny; vtx.nz = nz; vtx.nw = nw;
                        vtx.color = c;
                        // the sheet's petals point up (+v) with the root at the bottom of the cell
                        vtx.u = (ushort)((cu * .5f + col * .25f) * 65535);
                        vtx.v = (ushort)((cv * .5f + row * .5f) * 65535);
                    }
            }
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            if (count > 0)
                Mesh.SetVertexBufferData(vertices, 0, 0, count * 6, 0, quiet);
            Mesh.SetSubMesh(0, new SubMeshDescriptor(0, count * 12) { vertexCount = count * 6 }, quiet);
        }

        /// <summary>The axes of a rotation vector (axis times angle), as the demo's rot_matrices.</summary>
        static void Rotation(Vector3 rv, out Vector3 x, out Vector3 y, out Vector3 z)
        {
            float th = rv.magnitude + 1e-9f;
            var k = rv / th;
            float s = Mathf.Sin(th), c = 1 - Mathf.Cos(th);
            // R = I + s K + c K^2, columns are the images of the unit axes
            x = new Vector3(1 - c * (k.y * k.y + k.z * k.z), s * k.z + c * k.x * k.y, -s * k.y + c * k.x * k.z);
            y = new Vector3(-s * k.z + c * k.x * k.y, 1 - c * (k.x * k.x + k.z * k.z), s * k.x + c * k.y * k.z);
            z = new Vector3(s * k.y + c * k.x * k.z, -s * k.x + c * k.y * k.z, 1 - c * (k.x * k.x + k.y * k.y));
        }

        static float Smooth(float a, float b, float x)
        {
            float u = Mathf.Clamp01((x - a) / (b - a));
            return u * u * (3 - 2 * u);
        }

        static float Tanh(float x)
        {
            float e = Mathf.Exp(2 * Mathf.Clamp(x, -10, 10));
            return (e - 1) / (e + 1);
        }

        static float Gauss(System.Random r) =>
            Mathf.Sqrt(-2 * Mathf.Log(Mathf.Max((float)r.NextDouble(), 1e-6f))) * Mathf.Cos(6.2831853f * (float)r.NextDouble());

        public void Dispose()
        {
            if (Application.isPlaying)
                Object.Destroy(Mesh);
            else
                Object.DestroyImmediate(Mesh);
        }
    }
}
