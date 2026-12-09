// Mục đích tệp: màn trình diễn Sakura khi mở xem vợt (cây anh đào trên mỏm đá rụng hoa, lốc xoáy cánh hoa, vợt hiện ra, về phòng lưới).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;

namespace PickleVerse.VFX
{
    /// <summary>
    /// "Hoa Anh Đào Lốc Xoáy": a cherry tree in full bloom grips a rock outcrop, grass bends in the wind, mountains and a low sun behind.
    /// From the first frame the tree sheds petals; the wind rises and they gather into a whirlwind that fills the screen; a pink light grows
    /// in its eye and the Sakura paddle appears; the whirlwind bursts, the petals drift down, a last gust sweeps across the lens and the
    /// white grid room of the shop is back. Nine shots, wide and close, as in the approved Blender demo (ArtSource/VFX/Sakura/Reveal).
    /// The land is drawn by its own shaders under uniforms set here; the petals are simulated on the CPU at the demo's 60 Hz.
    /// </summary>
    public sealed class SakuraReveal : SkinReveal
    {
        public const int PetalCapacity = 8000;          // the demo peaks at about 7,600 petals
        const float Step60 = 1 / 60f;
        static readonly int SunId = Shader.PropertyToID("_SakuraSun"), SunColorId = Shader.PropertyToID("_SakuraSunColor"),
            FillDirId = Shader.PropertyToID("_SakuraFill"), FillColorId = Shader.PropertyToID("_SakuraFillColor"), SkyUpId = Shader.PropertyToID("_SakuraSkyUp"),
            SkyDownId = Shader.PropertyToID("_SakuraSkyDown"), CameraId = Shader.PropertyToID("_SakuraCamera"), WindId = Shader.PropertyToID("_SakuraWind"),
            MistId = Shader.PropertyToID("_SakuraMistColor"), SunDirectionId = Shader.PropertyToID("_SunDirection"),
            CoreId = Shader.PropertyToID("_SakuraCore"), CoreColorId = Shader.PropertyToID("_SakuraCoreColor");
        // the demo's lights: the low sun behind the tree (W/m2 over pi), the pink sky fill from the front left, the sky as ambient
        static readonly Vector3 FillFrom = new Vector3(-3, 4.3f, -6);
        static readonly Color SunColor = new Color(1, .80f, .66f), FillColor = new Color(1, .80f, .90f), SkyUp = new Color(.62f, .52f, .64f),
            SkyDown = new Color(.18f, .15f, .12f), MistColor = new Color(1, .78f, .82f), CoreColor = new Color(1, .45f, .70f);
        const float SunPower = 1.0f, FillPower = .55f;

        enum C { Breeze, Wind, Vortex, Spin, Radius, Release, Wall, Curtain, Rain, Sweep, Ribbons, Grow, Glow, Flash, Sunlight }
        /// <summary>Timeline channels read from the data, in the order of <see cref="C"/> (the demo's cues).</summary>
        public static readonly string[] Channels = { "breeze", "wind", "vortex", "spin", "radius", "release", "wall", "curtain", "rain", "sweep",
            "ribbons", "grow", "glow", "flash", "sunlight" };
        protected override string[] ChannelNames => Channels;

        SakuraStage stage;
        AnimationCurve[] cue;
        Transform land, halo, burstFlash;
        Material haloMaterial, flashMaterial, skyMaterial;
        Renderer roomRenderer, ribbonRenderer;
        SakuraPetals petals;
        Mesh ribbons;
        Vector3[] ribbonPositions;
        Color32[] ribbonColors;
        Light coreLight;
        System.Random petalRandom;
        float simClock, savedNear, savedFar;
        bool burstDone, swapped;

        /// <summary>The petals (tests and profiling).</summary>
        public SakuraPetals Petals => petals;
        /// <summary>True once the land has given way to the grid room.</summary>
        public bool Swapped => swapped;

        float V(C c) => Ch((int)c);
        float At(C c, float time) => cue[(int)c] != null ? cue[(int)c].Evaluate(time) : 0;

        protected override void BuildActor()
        {
            stage = data.sakura;
            cue = new AnimationCurve[Channels.Length];
            for (int i = 0; i < Channels.Length; i++)
                cue[i] = data.Curve(Channels[i]);

            land = Child("Land").transform;
            skyMaterial = Own(new Material(stage.skyMaterial));
            var sunDir = stage.sun.normalized;
            skyMaterial.SetVector(SunDirectionId, new Vector4(sunDir.x, sunDir.y, sunDir.z, stage.sunRadius / Mathf.Max(stage.sun.magnitude, 1)));
            Part("Sky", Keep(SakuraLand.Dome(420)), skyMaterial);
            Part("Meadow", Keep(SakuraLand.Meadow()), stage.meadowMaterial);
            foreach (var mountain in stage.mountainMeshes)
                Part(mountain.name, mountain, stage.mountainMaterial);
            Part("Rock", stage.rockMesh, stage.rockMaterial);
            Part("Wood", stage.woodMesh, stage.woodMaterial);
            Part("Flowers", stage.flowerMesh, stage.flowerMaterial);
            Part("Hero Blossoms", stage.heroMesh, stage.blossomMaterial);
            Part("Blossom Masses", stage.massMesh, stage.blossomMaterial);
            Part("Grass", Keep(SakuraLand.Grass(stage.grassAroundRock, stage.grassInFront, stage.rock)), stage.grassMaterial);

            petals = new SakuraPetals(PetalCapacity);
            Keep(petals.Mesh);
            var go = Child("Petals");
            go.AddComponent<MeshFilter>().sharedMesh = petals.Mesh;
            Quiet(go.AddComponent<MeshRenderer>(), stage.petalMaterial);
            ribbons = Keep(SakuraLand.Ribbons(out ribbonPositions, out ribbonColors));
            go = Child("Wind Ribbons");
            go.AddComponent<MeshFilter>().sharedMesh = ribbons;
            ribbonRenderer = Quiet(go.AddComponent<MeshRenderer>(), stage.ribbonMaterial);

            halo = GlowQuad("Halo", out haloMaterial, new Color(1, .52f, .74f));
            burstFlash = GlowQuad("Burst Flash", out flashMaterial, new Color(1, .80f, .90f));
            coreLight = PointLight("Core Light");
        }

        Renderer Part(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(land, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            return Quiet(go.AddComponent<MeshRenderer>(), material);
        }

        Transform GlowQuad(string name, out Material material, Color color)
        {
            material = Own(new Material(data.glow));
            material.SetColor(ColorId, color);
            var go = Child(name);
            go.AddComponent<MeshFilter>().sharedMesh = QuadMesh;
            Quiet(go.AddComponent<MeshRenderer>(), material);
            go.SetActive(false);
            return go.transform;
        }

        protected override void BeginActor()
        {
            roomRenderer = room ? room.GetComponent<Renderer>() : null;
            var cam = preview.previewCamera;
            savedNear = cam.nearClipPlane;
            savedFar = cam.farClipPlane;
            cam.nearClipPlane = .04f * scale;          // petals pass close to the lens
            cam.farClipPlane = 480 * scale;            // the sky dome and the far ranges
            petals.Clear();
            petalRandom = new System.Random(11);
            simClock = 0;
            burstDone = false;
            swapped = true;
            SetSwapped(false);
            Shader.SetGlobalColor(SunColorId, SunColor);
            Shader.SetGlobalColor(FillColorId, FillColor);
            Shader.SetGlobalColor(SkyUpId, SkyUp);
            Shader.SetGlobalColor(SkyDownId, SkyDown);
            Shader.SetGlobalColor(MistId, MistColor);
            Shader.SetGlobalColor(CoreColorId, CoreColor);
            Shader.SetGlobalVector(CoreId, Vector4.zero);
        }

        protected override void EndActor()
        {
            if (roomRenderer)
                roomRenderer.enabled = true;
            if (preview && preview.previewCamera)
            {
                preview.previewCamera.nearClipPlane = savedNear;
                preview.previewCamera.farClipPlane = savedFar;
            }
            petals?.Clear();
            if (coreLight)
                coreLight.enabled = false;
        }

        void SetSwapped(bool value)
        {
            if (swapped == value)
                return;
            swapped = value;
            land.gameObject.SetActive(!value);
            if (roomRenderer)
                roomRenderer.enabled = value;
        }

        protected override float ShakeAmount() => .005f * V(C.Vortex);

        protected override Gradient EmberColors => Pink(new Color(1, .75f, .88f), new Color(1, .45f, .70f));
        protected override Gradient PuffColors => Pink(new Color(1, .82f, .90f), new Color(1, .65f, .80f));

        static Gradient Pink(Color a, Color b)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            return g;
        }

        /// <summary>Paddle turn: toward the camera, a slow sway, and the spin it arrives with as it grows out of the light.</summary>
        protected override float BlenderYaw(float time)
        {
            float g = At(C.Grow, time);
            return stage.yaw + (1 - g) * (1 - g) * 540 * Mathf.Deg2Rad + 2 * Mathf.Deg2Rad * Mathf.Sin(time * 1.1f);
        }

        /// <summary>The shot playing at a time: eye and target ease from - to with a little drift from the first frame.</summary>
        protected override void CameraAt(float time, out Vector3 eye, out Vector3 look, out float lens)
        {
            var shots = stage.shots;
            for (int i = 0; i < shots.Length; i++)
            {
                var s = shots[i];
                bool last = i == shots.Length - 1;
                if (!(time >= s.start && time < s.end) && !(last && time >= s.end))
                    continue;
                float x = Mathf.Min(time, s.end), span = Mathf.Max(s.end - s.start, 1e-4f);
                float u = .25f * (x - s.start) / span + .75f * Ease(s.start, s.end, x);
                eye = Vector3.Lerp(s.eyeFrom, s.eyeTo, u);
                look = Vector3.Lerp(s.targetFrom, s.targetTo, u);
                lens = last ? Mathf.Lerp(34, stage.endLens, u) : s.lens;
                return;
            }
            var first = shots.Length > 0 ? shots[0] : default;
            eye = first.eyeFrom;
            look = first.targetFrom;
            lens = shots.Length > 0 ? first.lens : 40;
        }

        protected override void StepActor(float dt)
        {
            // the petals run at the demo's 60 Hz whatever the frame rate; after a long hitch they skip ahead instead of catching up
            int steps = 0;
            while (simClock <= t + 1e-4f && steps < 8)
            {
                Simulate(simClock);
                simClock += Step60;
                steps++;
            }
            if (simClock <= t)
                simClock = t + Step60;

            SetSwapped(t >= stage.swapTime);
            // this frame's shot (the base moves the camera after the actors)
            CameraAt(t, out var eye, out var look, out _);
            var camRotation = root.rotation * Quaternion.LookRotation((look - eye).normalized, Vector3.up);
            Vector3 sunDir = stage.sun.normalized, fillDir = (FillFrom - new Vector3(0, .7f, 0)).normalized;
            Shader.SetGlobalVector(SunId, new Vector4(sunDir.x, sunDir.y, sunDir.z, SunPower * V(C.Sunlight)));
            Shader.SetGlobalVector(FillDirId, new Vector4(fillDir.x, fillDir.y, fillDir.z, FillPower));
            Shader.SetGlobalVector(CameraId, eye);
            Shader.SetGlobalVector(WindId, new Vector4(V(C.Wind), t, V(C.Breeze), 0));

            // the paddle grows out of the light spinning, then floats; it bobs until the room is back
            float g = V(C.Grow);
            // the first frame draws the paddle, the ribbons and the glows almost nothing in size or strength, so their shaders are ready
            // before they appear (the clock only starts after that frame)
            bool warm = t <= 0;
            paddleVisible = g > 0 || warm;
            paddleScale = g > 0 ? .02f + .98f * g : warm ? 1e-3f : 1;
            paddleLift = .012f * Mathf.Sin(t * 1.4f) * (1 - Ease(stage.swapTime, data.length, t));

            // glow behind the paddle, the burst flash in front, the pink light on the face
            float glow = V(C.Glow), flash = V(C.Flash);
            halo.gameObject.SetActive(glow > .01f || warm);
            halo.localPosition = new Vector3(0, data.paddleCentre, .08f);
            halo.rotation = camRotation;
            halo.localScale = Vector3.one * .65f;                    // the demo's glow quad: (1 - r)^2 over .65 m, emission 3
            haloMaterial.SetVector(GlowId, new Vector4(.55f * glow, 0, 1, 3));
            burstFlash.gameObject.SetActive(flash > .01f || warm);
            burstFlash.localPosition = new Vector3(0, data.paddleCentre + .004f, -.05f);
            burstFlash.rotation = camRotation;
            burstFlash.localScale = Vector3.one * (.525f * (.4f + flash));
            flashMaterial.SetVector(GlowId, new Vector4(flash, 0, 1, 6));
            float watts = 60 * glow + 250 * flash;
            var corePosition = new Vector3(0, .52f, -.22f);
            SetLight(coreLight, corePosition, CoreColor, watts * .35f);   // on the paddle only a part, or its face burns white
            Shader.SetGlobalVector(CoreId, new Vector4(corePosition.x, corePosition.y, corePosition.z, watts / (4 * Mathf.PI * Mathf.PI)));
            // the face takes the pink light of the storm's eye
            revealSweep = glow > .01f ? 1 : -1;
            revealGlow = .12f * glow;

            float strength = V(C.Ribbons);
            ribbonRenderer.enabled = (strength > .01f || warm) && !swapped;
            if (ribbonRenderer.enabled)
                SakuraLand.WriteRibbons(ribbons, ribbonPositions, ribbonColors, t, strength, V(C.Spin), V(C.Radius));

            petals.Upload(eye);
        }

        /// <summary>One 60 Hz step of the demo: emit (the tree, the funnel, the storm, the rain, the gust), then move.</summary>
        void Simulate(float time)
        {
            const float dt = Step60;
            float vortex = At(C.Vortex, time), spin = At(C.Spin, time), radius = At(C.Radius, time);
            var r = petalRandom;
            float U(float a, float b) => a + (b - a) * (float)r.NextDouble();
            int Count(float rate) => PoissonOf(rate * dt, r);

            int m = Count(At(C.Release, time));                         // off the tree, from the first frame
            var sources = stage.petalSources;
            for (int i = 0; i < m && sources.Length > 0; i++)
            {
                var src = sources[r.Next(sources.Length)] + Gauss3(r) * .02f;
                petals.Add(r, src, Gauss3(r) * .2f, U(5, 8), U(.030f, .046f), vortex > .05f ? SakuraPetals.Held : SakuraPetals.Free);
            }
            m = Count(At(C.Wall, time));                                // thickening the whirlwind round its eye
            for (int i = 0; i < m; i++)
            {
                float th = U(0, 6.2831853f), y = U(-.1f, 2.6f);
                float rr = radius * (.75f + .28f * Mathf.Clamp(y, 0, 3)) * U(.8f, 1.3f);
                var p = new Vector3(rr * Mathf.Cos(th), y, rr * Mathf.Sin(th));
                var v = new Vector3(-Mathf.Sin(th), 0, Mathf.Cos(th)) * (spin * rr);
                petals.Add(r, p, v, U(2.5f, 4.5f), U(.028f, .046f), SakuraPetals.Held);
            }
            m = Count(At(C.Curtain, time));                             // the storm sweeps past the lens and covers the screen
            if (m > 0)
            {
                CameraAt(time, out var eye, out _, out _);
                float thc = Mathf.Atan2(eye.z, eye.x), reach = new Vector2(eye.x, eye.z).magnitude;
                for (int i = 0; i < m; i++)
                {
                    float th = thc + U(-.9f, .9f), y = U(-.1f, 1.5f), rr = reach - U(.25f, .75f);
                    var p = new Vector3(rr * Mathf.Cos(th), y, rr * Mathf.Sin(th));
                    var v = new Vector3(-Mathf.Sin(th), 0, Mathf.Cos(th)) * (spin * rr);
                    petals.Add(r, p, v, U(.8f, 1.4f), U(.040f, .070f), SakuraPetals.Held);
                }
            }
            m = Count(At(C.Rain, time));                                // afterwards: a gentle rain of petals
            for (int i = 0; i < m; i++)
                petals.Add(r, new Vector3(U(-2.2f, 2.2f), U(1.6f, 2.4f), U(-1.2f, 2.5f)), Gauss3(r) * .1f, U(4, 6), U(.028f, .040f), SakuraPetals.Free);
            m = Count(At(C.Sweep, time));                               // the closing gust: a wall of petals crossing the lens, left to right
            if (m > 0)
            {
                CameraAt(time, out var eye, out var look, out float lens);
                var fwd = (look - eye).normalized;
                var right = Vector3.Cross(Vector3.up, fwd).normalized;
                var up = Vector3.Cross(fwd, right);
                for (int i = 0; i < m; i++)
                {
                    float depth = U(.18f, .65f), halfWidth = depth * 18 / lens * 1.25f;
                    var p = eye + fwd * depth - right * (halfWidth * U(1, 1.6f)) + up * (depth * U(-.7f, .7f));
                    var v = right * U(4.5f, 6.5f) + up * ((float)Gauss(r) * .3f);
                    petals.Add(r, p, v, U(.6f, .9f), U(.026f, .042f), SakuraPetals.Swept);
                }
            }
            bool burst = !burstDone && time >= stage.burstTime;
            burstDone |= burst;
            petals.Step(dt, time, At(C.Breeze, time), vortex, spin, radius, burst, r);
        }

        static double Gauss(System.Random r) => System.Math.Sqrt(-2 * System.Math.Log(System.Math.Max(r.NextDouble(), 1e-9))) * System.Math.Cos(6.283185307 * r.NextDouble());
        static Vector3 Gauss3(System.Random r) => new Vector3((float)Gauss(r), (float)Gauss(r), (float)Gauss(r));

        static int PoissonOf(float lambda, System.Random r)
        {
            if (lambda <= 0)
                return 0;
            if (lambda > 30)
                return Mathf.Max(0, Mathf.RoundToInt(lambda + Mathf.Sqrt(lambda) * (float)Gauss(r)));
            float l = Mathf.Exp(-lambda), p = 1;
            int k = 0;
            do
            {
                k++;
                p *= (float)r.NextDouble();
            } while (p > l);
            return k - 1;
        }
    }
}
