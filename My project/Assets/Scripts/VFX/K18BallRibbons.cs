// Mục đích tệp: hiệu ứng bóng của vợt K18 (ba dải sáng màu FPT bện quanh đường bay, cuối dải vỡ thành tia sáng).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.Rendering;

namespace PickleVerse.VFX
{
    /// <summary>
    /// "Ba nguồn năng lượng FPT" (ArtSource/VFX/K18/ball_demo.py): three ribbons of light in #FF7518, #43D62C and #168BFF weave round the
    /// path the ball draws, tight at the ball and opening into wide waves behind it; the crossings stay where the ball drew them. At the
    /// tail the ribbons fray and break into sparks of light that drift and go out. Presentation only: it reads the ball's rendered
    /// position, never physics, rules or the network. The ribbons are rebuilt each frame in one small mesh; nothing is allocated per frame.
    /// </summary>
    public sealed class K18BallRibbons : BallSkinMotion
    {
        public const int Ribbons = 3, Points = 40, History = 256;
        /// <summary>Seconds of flight the ribbons keep behind the ball.</summary>
        public const float Trail = .72f;
        public static readonly Color[] Colors =
        {
            new Color(1f, .1779f, .0086f),      // #FF7518, linear
            new Color(.0561f, .6724f, .0273f),  // #43D62C
            new Color(.0080f, .2582f, 1f),      // #168BFF
        };

        [Tooltip("The ribbons (streak material) and the glows round the ball (glow material).")]
        public MeshFilter meshFilter;
        [Tooltip("Sparks born at the tail of each ribbon (world simulation, emitted from here).")]
        public ParticleSystem sparks;
        [Tooltip("Fine dust shed along the ribbons.")]
        public ParticleSystem dust;
        [Min(0)] public float sparksPerSecond = 420, dustPerSecond = 220;

        readonly Vector3[] path = new Vector3[History];
        readonly float[] stamp = new float[History];
        readonly Vector3[] vertices = new Vector3[Ribbons * 2 * Points * 2 + 4 * 4];
        readonly Color[] colors = new Color[Ribbons * 2 * Points * 2 + 4 * 4];
        readonly Vector2[] uvs = new Vector2[Ribbons * 2 * Points * 2 + 4 * 4];
        readonly Vector3[] points = new Vector3[Points], frameAcross = new Vector3[Points];
        int[] ribbonTriangles, glowTriangles;
        Mesh mesh;
        int count, newest;
        float clock, fade, sparkDebt, dustDebt;
        bool shown;
        System.Random random = new System.Random(77);

        /// <summary>Seconds since the contact.</summary>
        public float Clock => clock;
        /// <summary>0 hidden, 1 shown.</summary>
        public float Fade => fade;
        /// <summary>Points of the ball's path kept.</summary>
        public int Count => count;
        /// <summary>Sparks and dust emitted since the contact (tests).</summary>
        internal int SparksEmitted { get; private set; }
        internal int DustEmitted { get; private set; }

        public override void Restart(Vector3 contact)
        {
            count = 0;
            newest = -1;
            clock = 0;
            fade = 0;
            sparkDebt = dustDebt = 0;
            SparksEmitted = DustEmitted = 0;
            Record(contact);
        }

        public override void SetShown(bool value) => shown = value;

        void Awake() => EnsureMesh();

        void EnsureMesh()
        {
            if (mesh)
                return;
            mesh = new Mesh { name = "K18 Ribbons" };
            mesh.MarkDynamic();
            int quads = Ribbons * 2 * (Points - 1);
            ribbonTriangles = new int[quads * 6];
            for (int r = 0, t = 0; r < Ribbons * 2; r++)
                for (int i = 0; i < Points - 1; i++)
                {
                    int v = (r * Points + i) * 2;
                    ribbonTriangles[t++] = v; ribbonTriangles[t++] = v + 1; ribbonTriangles[t++] = v + 3;
                    ribbonTriangles[t++] = v; ribbonTriangles[t++] = v + 3; ribbonTriangles[t++] = v + 2;
                }
            glowTriangles = new int[4 * 6];
            int g0 = Ribbons * 2 * Points * 2;
            for (int q = 0; q < 4; q++)
            {
                int v = g0 + q * 4, t = q * 6;
                glowTriangles[t] = v; glowTriangles[t + 1] = v + 1; glowTriangles[t + 2] = v + 2;
                glowTriangles[t + 3] = v; glowTriangles[t + 4] = v + 2; glowTriangles[t + 5] = v + 3;
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.uv = uvs;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(ribbonTriangles, 0, false);
            mesh.SetTriangles(glowTriangles, 1, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            if (meshFilter)
                meshFilter.sharedMesh = mesh;
        }

        void OnDestroy()
        {
            if (mesh)
                Destroy(mesh);
        }

        void Record(Vector3 p)
        {
            newest = (newest + 1) % History;
            path[newest] = p;
            stamp[newest] = clock;
            count = Mathf.Min(count + 1, History);
        }

        void LateUpdate() => Step(Time.deltaTime, transform.position, Camera.main ? Camera.main.transform.position : transform.position - Vector3.forward * 5);

        /// <summary>One frame: the ball at <paramref name="ball"/>, seen from <paramref name="eye"/> (tests call it directly).</summary>
        internal void Step(float dt, Vector3 ball, Vector3 eye)
        {
            EnsureMesh();
            if (count == 0)
            {
                if (meshFilter)
                    meshFilter.GetComponent<Renderer>().enabled = false;
                return;
            }
            clock += dt;
            fade = Mathf.MoveTowards(fade, shown ? 1 : 0, dt / (shown ? .08f : .25f));
            if (shown && ((ball - path[newest]).sqrMagnitude > 1e-6f || clock - stamp[newest] > .05f))
                Record(ball);
            var r = meshFilter ? meshFilter.GetComponent<Renderer>() : null;
            bool visible = fade > .002f && clock - stamp[newest] < Trail + .6f;
            if (r)
                r.enabled = visible;
            if (!visible)
                return;
            float head = stamp[newest], lo = Mathf.Max(head - Trail, stamp[Oldest()]);
            var toLocal = meshFilter ? meshFilter.transform.worldToLocalMatrix : Matrix4x4.identity;
            for (int k = 0; k < Ribbons; k++)
            {
                BuildRibbon(k, false, head, lo, eye, toLocal);
                BuildRibbon(k, true, head, lo, eye, toLocal);
            }
            BuildGlows(path[newest], eye, toLocal);
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.uv = uvs;
            if (shown)
                Emit(dt, head, lo);
        }

        int Oldest() => (newest - count + 1 + History) % History;

        /// <summary>Ball position at a time since the contact, from the recorded path.</summary>
        Vector3 PathAt(float time)
        {
            int i = newest;
            for (int n = 0; n < count - 1; n++)
            {
                int j = (i - 1 + History) % History;
                if (stamp[j] <= time)
                {
                    float span = Mathf.Max(stamp[i] - stamp[j], 1e-5f);
                    return Vector3.Lerp(path[j], path[i], Mathf.Clamp01((time - stamp[j]) / span));
                }
                i = j;
            }
            return path[i];
        }

        /// <summary>Offset of ribbon k from the path (across, up): tight at the ball, opening into waves with age; fixed in the air.</summary>
        public static Vector2 Weave(int k, float u, float age)
        {
            float open = Smooth(0, .34f, age);
            float amp = .016f + .150f * open;
            float ph = 2 * Mathf.PI * k / 3;
            const float w = 2 * Mathf.PI * 2.15f;
            float across = Mathf.Sin(w * u + ph) + .34f * Mathf.Sin(2.3f * w * u + 1.7f * ph + 3.3f * age);
            float up = .62f * Mathf.Sin(w * u * .5f + ph * 1.3f + .6f) + .30f * Mathf.Cos(1.6f * w * u + ph);
            float drift = .10f * Mathf.Sin(age * 5 + ph + u * 3) * age;
            return new Vector2(amp * across + drift, amp * up * .75f + .05f * age);
        }

        void Frame(float u, out Vector3 p, out Vector3 tangent, out Vector3 across, out Vector3 up)
        {
            p = PathAt(u);
            var q = PathAt(u + .01f) - PathAt(u - .01f);
            tangent = q.sqrMagnitude > 1e-8f ? q.normalized : Vector3.forward;
            across = Vector3.Cross(tangent, Vector3.up);
            across = across.sqrMagnitude > 1e-6f ? across.normalized : Vector3.right;
            up = Vector3.Cross(across, tangent);
        }

        void BuildRibbon(int k, bool hair, float head, float lo, Vector3 eye, Matrix4x4 toLocal)
        {
            int ribbon = hair ? Ribbons + k : k;
            var color = hair ? Color.Lerp(Colors[k], Color.white, .65f) : Colors[k];
            for (int i = 0; i < Points; i++)
            {
                float u = Mathf.Lerp(head, lo, i / (Points - 1f));
                Frame(u, out var p0, out _, out var across, out var up);
                var off = Weave(k, u, head - u);
                points[i] = p0 + across * off.x + up * off.y;
                frameAcross[i] = across;
            }
            for (int i = 0; i < Points; i++)
            {
                float u = Mathf.Lerp(head, lo, i / (Points - 1f));
                float age = head - u, a = age / Trail;
                var p = points[i];
                var tangent = points[Mathf.Max(i - 1, 0)] - points[Mathf.Min(i + 1, Points - 1)];
                tangent = tangent.sqrMagnitude > 1e-10f ? tangent.normalized : Vector3.forward;
                var side = Vector3.Cross(tangent, eye - p);
                side = side.sqrMagnitude > 1e-10f ? side.normalized : frameAcross[i];
                float twist = .55f + .45f * Mathf.Cos(u * 11 + k * 2.1f + age * 4);
                float width = (.010f + .038f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(a), .62f)), .9f)) * (.45f + .55f * twist);
                width = width * (1 - Smooth(.72f, 1, a)) * (.1f + .9f * Smooth(0, .13f, u - lo)) + .001f;
                float strength = 1.7f * fade * (1 - .55f * a) * (1 - Smooth(.8f, 1, a));
                float fray = .5f + .5f * Mathf.Sin(u * 95 + k * 4) * Mathf.Sin(u * 41 + k);
                strength *= 1 - Smooth(.55f, 1, a) * (fray > .45f ? .75f : 0);
                if (hair)
                {
                    width *= .10f;
                    strength *= .5f * (1 - a);
                }
                int v = (ribbon * Points + i) * 2;
                vertices[v] = toLocal.MultiplyPoint3x4(p - side * width);
                vertices[v + 1] = toLocal.MultiplyPoint3x4(p + side * width);
                colors[v] = colors[v + 1] = new Color(color.r, color.g, color.b, strength);
                float along = u * 2.1f - clock * 1.1f + k * .31f;
                uvs[v] = new Vector2(along, .01f);
                uvs[v + 1] = new Vector2(along, .99f);
            }
        }

        void BuildGlows(Vector3 ball, Vector3 eye, Matrix4x4 toLocal)
        {
            var forward = (ball - eye).normalized;
            var right = Vector3.Cross(Vector3.up, forward).normalized;
            var up = Vector3.Cross(forward, right);
            int g0 = Ribbons * 2 * Points * 2;
            for (int q = 0; q < 4; q++)
            {
                Vector3 at = ball;
                float size = .17f;
                Color c = new Color(1, .93f, .80f, .40f * fade);
                if (q > 0)
                {
                    float th = clock * 16 + (q - 1) * 2.094f;
                    at = ball + (right * Mathf.Cos(th) + up * Mathf.Sin(th)) * .045f;
                    size = .10f;
                    var k = Colors[q - 1];
                    c = new Color(k.r, k.g, k.b, .75f * fade);
                }
                for (int j = 0; j < 4; j++)
                {
                    float x = j == 0 || j == 3 ? -1 : 1, y = j < 2 ? -1 : 1;
                    vertices[g0 + q * 4 + j] = toLocal.MultiplyPoint3x4(at + (right * x + up * y) * size);
                    colors[g0 + q * 4 + j] = new Color(c.r * c.a, c.g * c.a, c.b * c.a, 1);
                    uvs[g0 + q * 4 + j] = new Vector2(x * .5f + .5f, y * .5f + .5f);
                }
            }
        }

        void Emit(float dt, float head, float lo)
        {
            if (head - lo < Trail * .55f)
                return;
            sparkDebt += sparksPerSecond * dt;
            dustDebt += dustPerSecond * dt;
            while (sparkDebt >= 1 && sparks)
            {
                sparkDebt -= 1;
                int k = random.Next(Ribbons);
                float u = head - Trail * (.62f + .38f * (float)random.NextDouble());
                if (u < lo)
                    continue;
                Frame(u, out var p, out var tangent, out var across, out var up);
                var off = Weave(k, u, Trail);
                var e = new ParticleSystem.EmitParams
                {
                    position = p + across * off.x + up * off.y,
                    velocity = RandomDirection() * .28f + tangent * .55f,
                    startLifetime = .28f + .47f * (float)random.NextDouble(),
                    startSize = .016f + .034f * (float)random.NextDouble(),
                    startColor = Color.Lerp(Colors[k], Color.white, .45f),
                    rotation = (float)random.NextDouble() * 35,
                    applyShapeToPosition = false,
                };
                sparks.Emit(e, 1);
                SparksEmitted++;
            }
            while (dustDebt >= 1 && dust)
            {
                dustDebt -= 1;
                int k = random.Next(Ribbons);
                float u = head - (.05f + .25f * (float)random.NextDouble());
                Frame(u, out var p, out _, out _, out _);
                var e = new ParticleSystem.EmitParams
                {
                    position = p + RandomDirection() * .07f,
                    velocity = RandomDirection() * .05f,
                    startLifetime = .5f,
                    startSize = .02f,
                    startColor = Color.Lerp(Colors[k], Color.white, .4f),
                    applyShapeToPosition = false,
                };
                dust.Emit(e, 1);
                DustEmitted++;
            }
        }

        Vector3 RandomDirection()
        {
            var d = new Vector3((float)random.NextDouble() - .5f, (float)random.NextDouble() - .5f, (float)random.NextDouble() - .5f);
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.up;
        }

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3 - 2 * t);
        }
    }
}
