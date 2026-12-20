// Mục đích tệp: màn trình diễn K18 khi mở xem vợt ("Lăng Cóc Thức Giấc": lăng đá thắp đuốc, tượng cóc thức giấc, vỡ đá, đúc vợt, cận vợt).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PickleVerse.VFX
{
    /// <summary>
    /// "Lăng Cóc Thức Giấc" (ArtSource/VFX/K18/Reveal, 25 s): in the dark, nine pairs of torches light up one after the other down a mossy
    /// stone hall towards the FPT toad, a statue on its throne; the camera flies to its eyes, they glow, it flies back; circuits run over the
    /// stone, three energies spiral into a core and into the statue; it shatters, the living toad gathers its power and forges a black paddle;
    /// the energies enter the paddle and a slow close-up from the crown to the pommel lights its circuits, takes in the toad, writes K18,
    /// winds the grip and stamps F, P, T; the three energies cover the screen as the blades of the FPT mark and part on the white room.
    /// The timeline, the camera and the paddle are baked channels of the approved Blender demo; the hall is drawn by its own shaders under
    /// light arrays set here; the statue's shards fly on the GPU; the toad plays its animation through an Animator; the light effects are
    /// rebuilt every frame in three small meshes. Nothing is allocated per frame.
    /// </summary>
    public sealed class K18Reveal : SkinReveal
    {
        public const int SpriteCapacity = 3600, RibbonCapacity = 9000, FlameCapacity = 40, LightCount = 28;

        enum C
        {
            Dim, Ambient, Key, Warm, Ray, EyeGlow, Prog, Circ, Tri, Crack, Tremble, Tau, Aura, Dissolve, ToadKey, Pad, Shake,
            RevRim, RevCircuit, RevToad, RevK18, RevWrap, RevF, RevP, RevT, RevBlack, RevHot, RevPulse, FlashF, FlashP, FlashT,
            PScale, PYaw, PLift, PBack, CoreX, CoreY, CoreZ, CoreG, CoreScale, CoreLight, EyeX, EyeY, EyeZ, LookX, LookY, LookZ, Lens, Focus, FStop
        }
        /// <summary>Timeline channels read from the data, in the order of <see cref="C"/> (k18_reveal.py channels_at).</summary>
        public static readonly string[] Channels =
        {
            "dim", "ambient", "key", "warm", "ray", "eyeglow", "prog", "circ", "tri", "crack", "tremble", "tau", "aura", "dissolve", "toadkey", "pad", "shake",
            "rev_rim", "rev_circuit", "rev_toad", "rev_k18", "rev_wrap", "rev_F", "rev_P", "rev_T", "rev_black", "rev_hot", "rev_pulse", "flash_F", "flash_P", "flash_T",
            "p_scale", "p_yaw", "p_lift", "p_back", "core_x", "core_y", "core_z", "core_g", "core_scale", "core_light", "eye_x", "eye_y", "eye_z", "look_x", "look_y",
            "look_z", "lens", "focus", "fstop",
        };
        protected override string[] ChannelNames => Channels;

        // FPT colours (linear) and the demo's world: the hall was built eight times the paddle's size around the hero paddle's centre
        static readonly Color Orange = new Color(1, .1779f, .0086f), Green = new Color(.0561f, .6724f, .0273f), Blue = new Color(.0080f, .2582f, 1);
        static readonly Color[] Trio = { Orange, Green, Blue };
        static readonly Vector3 HeroWorld = new Vector3(0, 19.6f, 4.848f);
        /// <summary>The lighter tomb shading of phones (no relief maps, one plane of the triplanar mapping).</summary>
        public const string LiteKeyword = "K18_LITE";
        const float MinimumScale = .7f;
        const float PaddleCentre = .506f, WattsToStage = .00806f, AreaGain = 4, HallExposure = .33f;

        static readonly int LightPosId = Shader.PropertyToID("_K18LightPos"), LightColId = Shader.PropertyToID("_K18LightCol"), LightSpotId = Shader.PropertyToID("_K18LightSpot"),
            LightCountId = Shader.PropertyToID("_K18LightCount"), WorldToStageId = Shader.PropertyToID("_K18WorldToStage"), CameraPosId = Shader.PropertyToID("_K18Camera"), FogId = Shader.PropertyToID("_K18Fog"),
            FogLowId = Shader.PropertyToID("_K18FogLow"), FogHighId = Shader.PropertyToID("_K18FogHigh"), AmbientId = Shader.PropertyToID("_K18Ambient"),
            SeatId = Shader.PropertyToID("_K18Seat"), EyeLId = Shader.PropertyToID("_K18EyeL"), EyeRId = Shader.PropertyToID("_K18EyeR"),
            MotionId = Shader.PropertyToID("_Motion"), EyeGlowId = Shader.PropertyToID("_EyeGlow"), CrackId = Shader.PropertyToID("_Crack"), ProgId = Shader.PropertyToID("_Prog"),
            BoostId = Shader.PropertyToID("_Boost"), ClockId = Shader.PropertyToID("_Clock"), AuraId = Shader.PropertyToID("_Aura"), DissolveId = Shader.PropertyToID("_Dissolve"),
            RevAId = Shader.PropertyToID("_K18RevA"), RevBId = Shader.PropertyToID("_K18RevB"), RevCId = Shader.PropertyToID("_K18RevC"), FlashId = Shader.PropertyToID("_K18Flash");

        K18Stage stage;
        bool lite;
        Transform hall, toadRoot;
        Renderer statue, circuits, roomRenderer;
        SkinnedMeshRenderer toad;
        Material statueMaterial, circuitMaterial;
        readonly Material[] toadMaterials = new Material[4];
        Transform[] bones = System.Array.Empty<Transform>();
        Animator animator;
        PlayableGraph graph;
        AnimationClipPlayable clipPlayable;
        Cards sprites, flames, ribbons, cover;
        readonly Light[] padLights = new Light[5];
        Volume volume;
        DepthOfField depth;
        Bloom bloom;
        ColorAdjustments exposure;
        UniversalAdditionalCameraData cameraData;
        bool savedPost;
        LayerMask savedVolumeMask;
        float savedNear, savedFar;
        bool swapped;
        readonly Vector4[] lightPos = new Vector4[LightCount], lightCol = new Vector4[LightCount], lightSpot = new Vector4[LightCount];
        readonly float[] torchLevel = new float[18];
        // the render budget of the reveal: frame times of the last second and a half, the scale it renders at
        readonly float[] frameMs = new float[90], frameSorted = new float[90];
        int frameCount, frameIndex;
        double nextBudgetCheck;
        float budgetScale = 1;
        // the demo's random numbers, drawn once
        float[] emberA, emberB, dustR, specR, feedR;
        Vector3[] puffDir, feedMid, feedEnd;
        Vector2[] feedBone;
        int[] feedBoneIndex;
        readonly System.Collections.Generic.Dictionary<int, Vector3[]> burstDirs = new System.Collections.Generic.Dictionary<int, Vector3[]>();
        readonly System.Collections.Generic.Dictionary<int, float[]> burstNums = new System.Collections.Generic.Dictionary<int, float[]>();
        Vector3[] eyes, streamFrom, feedFrom;
        static readonly float[] StreamTurns = { -.9f, .9f, 1.1f }, FeedTurns = { -.7f, .7f, .9f }, StampX = { -.0086f, 0, .0087f };
        static readonly float[] CoverX0 = { -1.75f, .22f, -.40f }, CoverX1 = { -.22f, 1.75f, .40f }, CoverUp = { 1, 1, -1 }, CoverDelay = { 0, .16f, .08f };
        static readonly Color[] StampColors = { Blue, Orange, Green }, CoverColors = { Blue, Green, Orange };
        readonly float[] stampTimes = new float[3];

        /// <summary>True once the hall has given way to the grid room.</summary>
        public bool Swapped => swapped;
        /// <summary>The light effects drawn this frame (quads) - tests and profiling.</summary>
        public int SpriteCount => sprites != null ? sprites.Quads : 0;
        /// <summary>Whether all the light geometry of this frame is finite (tests: a NaN would bloom over the screen).</summary>
        internal bool LightsAreFinite => sprites == null || sprites.Finite() && flames.Finite() && ribbons.Finite() && cover.Finite();
        /// <summary>The render scale the reveal draws at: the player's own setting on PC; a phone's budget lowers it when frames run long.</summary>
        public float BudgetScale => budgetScale;
        /// <summary>The cheaper path for phones (fewer lights, no depth of field, fewer specks).</summary>
        public bool Lite => lite;

        float V(C c) => Ch((int)c);

        // ---- space ---------------------------------------------------------------------------------------------------------------
        /// <summary>A point of the demo's world (Blender metres, z up) on the stage.</summary>
        Vector3 W(float x, float y, float z) => new Vector3((x - HeroWorld.x) / stage.pk, (z - HeroWorld.z) / stage.pk + PaddleCentre, (y - HeroWorld.y) / stage.pk);
        Vector3 W(Vector3 b) => W(b.x, b.y, b.z);
        /// <summary>An offset of the demo's world on the stage.</summary>
        Vector3 Wd(float x, float y, float z) => new Vector3(x, z, y) / stage.pk;
        /// <summary>A point of the paddle (Blender paddle metres: x right, y depth, z up from the pommel) on the stage.</summary>
        static Vector3 P(float x, float y, float z) => new Vector3(x, z - .206f + PaddleCentre, y);

        // ---- build ---------------------------------------------------------------------------------------------------------------
        protected override void BuildActor()
        {
            stage = data.k18;
            lite = MobileRenderPolicy.Enabled;
            hall = Child("Hall").transform;
            Part("Floor", stage.floorMesh, stage.floorMaterial);
            Part("Masonry", stage.masonryMesh, stage.masonryMaterial);
            Part("Rock", stage.rockMesh, stage.rockMaterial);
            if (!lite)
                Part("Moss", stage.mossMesh, stage.mossMaterial);
            Part("Vines", stage.leafMesh, stage.leafMaterial);
            Part("Torches", stage.ironMesh, stage.ironMaterial);
            circuitMaterial = Own(new Material(stage.circuitMaterial));
            circuits = Part("Circuits", stage.circuitMesh, circuitMaterial);
            statueMaterial = Own(new Material(stage.statueMaterial));
            statueMaterial.SetVectorArray("_K18ShardC", stage.shardCentre);
            statueMaterial.SetVectorArray("_K18ShardV", stage.shardVelocity);
            statueMaterial.SetVectorArray("_K18ShardA", stage.shardAxis);
            statueMaterial.SetVector("_FloorA", stage.floorA);
            statueMaterial.SetVector("_FloorB", stage.floorB);
            statue = Part("Statue", stage.statueMesh, statueMaterial);
            BuildToad();

            sprites = new Cards(SpriteCapacity * 4, SpriteCapacity * 6);
            flames = new Cards(FlameCapacity * 4, FlameCapacity * 6);
            ribbons = new Cards(RibbonCapacity, RibbonCapacity * 3);
            cover = new Cards(3 * 28 * 60, 3 * 27 * 59 * 6);
            Dynamic("Light Sprites", sprites, stage.spriteMaterial);
            Dynamic("Flames", flames, stage.flameMaterial);
            Dynamic("Energy", ribbons, stage.energyMaterial);
            Dynamic("Cover", cover, stage.coverMaterial);
            for (int i = 0; i < padLights.Length; i++)
                padLights[i] = PointLight("Paddle Light " + i);
            BuildVolume();
            Draws();
            eyes = new[] { stage.eyeLeft, stage.eyeRight };
            streamFrom = new[] { W(-5.6f, 15.5f, 4.2f), W(5.6f, 15.5f, 4.2f), W(0, 25.5f, 11.6f) };
            feedFrom = new[] { W(-6, 17.5f, 6.5f), W(6, 17.5f, 6.5f), W(0, 24, 11) };
            stampTimes[0] = stage.fTime;
            stampTimes[1] = stage.pTime;
            stampTimes[2] = stage.tTime;
        }

        Renderer Part(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(hall, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            return Quiet(go.AddComponent<MeshRenderer>(), material);
        }

        void Dynamic(string name, Cards cards, Material material)
        {
            var go = Child(name);
            go.AddComponent<MeshFilter>().sharedMesh = Keep(cards.mesh);
            cards.renderer = Quiet(go.AddComponent<MeshRenderer>(), material);
        }

        void BuildToad()
        {
            toadRoot = Child("Toad").transform;
            int n = stage.boneNames.Length;
            bones = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                bones[i] = new GameObject(stage.boneNames[i]) { layer = Layer }.transform;
                int p = stage.boneParents[i];
                bones[i].SetParent(p >= 0 ? bones[p] : toadRoot, false);
                bones[i].localPosition = stage.boneRest[i] - (p >= 0 ? stage.boneRest[p] : Vector3.zero);
            }
            var skin = new GameObject("Toad Skin") { layer = Layer };
            skin.transform.SetParent(toadRoot, false);
            toad = skin.AddComponent<SkinnedMeshRenderer>();
            toad.sharedMesh = stage.toadMesh;
            toad.bones = bones;
            toad.rootBone = bones.Length > 0 ? bones[0] : null;
            toad.updateWhenOffscreen = true;
            for (int i = 0; i < toadMaterials.Length; i++)
                toadMaterials[i] = Own(new Material(stage.toadMaterials[i]));
            toad.sharedMaterials = toadMaterials;
            toad.shadowCastingMode = ShadowCastingMode.Off;
            toad.receiveShadows = false;
            toad.lightProbeUsage = LightProbeUsage.Off;
            toad.reflectionProbeUsage = ReflectionProbeUsage.Off;
            toad.skinnedMotionVectors = false;
            animator = toadRoot.gameObject.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (stage.toadClip)
            {
                graph = PlayableGraph.Create("K18 Toad");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                clipPlayable = AnimationClipPlayable.Create(graph, stage.toadClip);
                var output = AnimationPlayableOutput.Create(graph, "Toad", animator);
                output.SetSourcePlayable(clipPlayable);
                graph.Play();
            }
            toadRoot.gameObject.SetActive(false);
        }

        void BuildVolume()
        {
            var go = Child("Post");
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 50;
            volume.weight = 0;
            var profile = Keep(ScriptableObject.CreateInstance<VolumeProfile>());
            bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 1.0f;
            bloom.intensity.value = .55f;
            bloom.scatter.value = .65f;
            // the demo's hall is lit by volumes and bounced light too: the same brightness takes a third of a stop more here
            exposure = profile.Add<ColorAdjustments>(false);
            exposure.postExposure.overrideState = true;
            exposure.postExposure.value = HallExposure;
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = .28f;
            vignette.smoothness.value = .45f;
            if (!lite)
            {
                // Gaussian: the depth of field the project's own profiles use, so player builds keep its shader (Bokeh is stripped
                // there), and far cheaper; it blurs what lies behind the focus, as the demo's close-ups do
                depth = profile.Add<DepthOfField>(true);
                depth.mode.value = DepthOfFieldMode.Gaussian;
                depth.highQualitySampling.value = false;
                depth.gaussianStart.value = 5;
                depth.gaussianEnd.value = 10;
                depth.gaussianMaxRadius.value = 1;
            }
            volume.sharedProfile = profile;
        }

        /// <summary>The demo's random numbers (seeded as in the demo, drawn with .NET's generator).</summary>
        void Draws()
        {
            var r = new System.Random(18);
            float U() => (float)r.NextDouble();
            emberA = new float[18 * 7];
            emberB = new float[18 * 7];
            for (int i = 0; i < emberA.Length; i++) { emberA[i] = U(); emberB[i] = U(); }
            dustR = new float[70 * 3];
            for (int i = 0; i < dustR.Length; i++) dustR[i] = U();
            specR = new float[60 * 3];
            for (int i = 0; i < specR.Length; i++) specR[i] = U();
            puffDir = new Vector3[46];
            for (int i = 0; i < puffDir.Length; i++) { var d = Gauss3(r); d.z = Mathf.Abs(d.z) * .5f; puffDir[i] = d; }
            feedR = new float[320];
            feedMid = new Vector3[320];
            feedEnd = new Vector3[320];
            feedBone = new Vector2[320];
            feedBoneIndex = new int[320];
            for (int i = 0; i < 320; i++)
            {
                feedR[i] = U() * .45f;
                feedMid[i] = new Vector3(U() - .5f, U() - .5f, U() - .5f);
                feedEnd[i] = new Vector3(U() - .5f, U() - .5f, U() - .5f);
                feedBoneIndex[i] = r.Next(Mathf.Max(1, stage.boneNames.Length));
                feedBone[i] = new Vector2(U(), U());
            }
        }

        static Vector3 Gauss3(System.Random r)
        {
            double G() => System.Math.Sqrt(-2 * System.Math.Log(System.Math.Max(r.NextDouble(), 1e-9))) * System.Math.Cos(6.283185307 * r.NextDouble());
            return new Vector3((float)G(), (float)G(), (float)G());
        }

        // ---- begin / end ------------------------------------------------------------------------------------------------------------
        protected override void BeginActor()
        {
            roomRenderer = room ? room.GetComponent<Renderer>() : null;
            var cam = preview.previewCamera;
            savedNear = cam.nearClipPlane;
            savedFar = cam.farClipPlane;
            cam.nearClipPlane = .004f * scale;
            cam.farClipPlane = 60 * scale;
            cameraData = cam.GetUniversalAdditionalCameraData();      // URP adds it on first render; bloom and exposure need it now
            if (cameraData)
            {
                savedPost = cameraData.renderPostProcessing;
                savedVolumeMask = cameraData.volumeLayerMask;
                cameraData.renderPostProcessing = true;
                cameraData.volumeLayerMask = savedVolumeMask | (1 << Layer);
            }
            volume.weight = 1;
            swapped = true;
            SetSwapped(false);
            // the tomb is the heaviest scene of the game: a phone draws it at no more than the screen's own resolution and 2x MSAA, lower if
            // needed; a PC draws it as the player chose
            budgetScale = MobileRenderPolicy.Enabled ? Mathf.Min(1, GameSettings.Current.renderScale) : GameSettings.Current.renderScale;
            frameCount = frameIndex = 0;
            nextBudgetCheck = UnityEngine.Time.realtimeSinceStartupAsDouble + 1;
            SettingsRuntime.SetPresentationScale(this, budgetScale, 2);
            if (lite)
                Shader.EnableKeyword(LiteKeyword);
            else
                Shader.DisableKeyword(LiteKeyword);
            Shader.SetGlobalColor(FogLowId, new Color(.115f, .062f, .030f));
            Shader.SetGlobalColor(FogHighId, new Color(.030f, .045f, .060f));
            Shader.SetGlobalVector(SeatId, new Vector4(stage.seat.x, stage.seat.y, stage.seat.z, stage.toadScale));
            Shader.SetGlobalVector(EyeLId, stage.eyeLeft);
            Shader.SetGlobalVector(EyeRId, stage.eyeRight);
        }

        protected override void EndActor()
        {
            Shader.DisableKeyword(LiteKeyword);
            SettingsRuntime.ReleasePresentationScale(this);
            if (roomRenderer)
                roomRenderer.enabled = true;
            if (preview && preview.previewCamera)
            {
                preview.previewCamera.nearClipPlane = savedNear;
                preview.previewCamera.farClipPlane = savedFar;
            }
            if (cameraData)
            {
                cameraData.renderPostProcessing = savedPost;
                cameraData.volumeLayerMask = savedVolumeMask;
            }
            if (volume)
                volume.weight = 0;
            foreach (var l in padLights)
                if (l)
                    l.enabled = false;
        }

        void OnDisable()
        {
            if (graph.IsValid())
                graph.Destroy();
            SettingsRuntime.ReleasePresentationScale(this);
        }

        /// <summary>
        /// On a phone, once a second: when the slowest frames of the last 1.5 s (95th percentile) miss the frame rate, draw 5 % smaller (down to 70 %);
        /// with room to spare, grow back towards the cap. As the lobby's budget does; nothing allocated.
        /// </summary>
        void Budget()
        {
            if (!MobileRenderPolicy.Enabled)
                return;
            frameMs[frameIndex] = UnityEngine.Time.unscaledDeltaTime * 1000;
            frameIndex = (frameIndex + 1) % frameMs.Length;
            frameCount = Mathf.Min(frameCount + 1, frameMs.Length);
            double now = UnityEngine.Time.realtimeSinceStartupAsDouble;
            if (now < nextBudgetCheck || frameCount < 30)
                return;
            nextBudgetCheck = now + 1;
            System.Array.Copy(frameMs, frameSorted, frameCount);
            System.Array.Sort(frameSorted, 0, frameCount);
            float p95 = frameSorted[Mathf.Min(frameCount - 1, (int)(frameCount * .95f))];
            int rate = MobileRenderPolicy.FrameRate(GameSettings.Current.fps);
            float slow = rate > 0 && rate <= 60 ? 1000f / rate + 1.5f : 16;
            float top = Mathf.Min(1, GameSettings.Current.renderScale), bottom = Mathf.Min(MinimumScale, top);
            float next = p95 > slow ? budgetScale - .05f : p95 < 10.5f ? budgetScale + .025f : budgetScale;
            next = Mathf.Clamp(next, bottom, top);
            if (Mathf.Abs(next - budgetScale) < .001f)
                return;
            budgetScale = next;
            SettingsRuntime.SetPresentationScale(this, budgetScale, 2);
        }

        void SetSwapped(bool value)
        {
            if (swapped == value)
                return;
            swapped = value;
            hall.gameObject.SetActive(!value);
            if (roomRenderer)
                roomRenderer.enabled = value;
        }

        protected override float ShakeAmount() => V(C.Shake) / stage.pk * (t >= stage.closeTime ? .35f : 1);
        protected override Gradient EmberColors => Two(new Color(1, .7f, .4f), new Color(1, .45f, .15f));
        protected override Gradient PuffColors => Two(new Color(.46f, .40f, .32f), new Color(.30f, .27f, .22f));

        static Gradient Two(Color a, Color b)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            return g;
        }

        protected override float BlenderYaw(float time) => data.Curve("p_yaw") is AnimationCurve c ? c.Evaluate(time) : stage.yaw;

        /// <summary>The baked camera: eye and target on the stage, the demo's lens.</summary>
        protected override void CameraAt(float time, out Vector3 eye, out Vector3 look, out float lens)
        {
            if (time == t && v.Length > 0)
            {
                eye = new Vector3(V(C.EyeX), V(C.EyeY), V(C.EyeZ));
                look = new Vector3(V(C.LookX), V(C.LookY), V(C.LookZ));
                lens = V(C.Lens);
                return;
            }
            eye = new Vector3(Eval("eye_x", time), Eval("eye_y", time), Eval("eye_z", time));
            look = new Vector3(Eval("look_x", time), Eval("look_y", time), Eval("look_z", time));
            lens = Eval("lens", time);
        }

        float Eval(string name, float time) => data.Curve(name) is AnimationCurve c ? c.Evaluate(time) : 0;

        protected override void PaddleBlock(MaterialPropertyBlock block)
        {
            block.SetVector(RevAId, new Vector4(1.5f, V(C.RevCircuit), V(C.RevToad), V(C.RevK18)));
            block.SetVector(RevBId, new Vector4(V(C.RevRim), V(C.RevWrap), V(C.RevF), V(C.RevP)));
            block.SetVector(RevCId, new Vector4(V(C.RevT), V(C.RevBlack), V(C.RevHot), V(C.RevPulse)));
            block.SetVector(FlashId, new Vector4(V(C.FlashF), V(C.FlashP), V(C.FlashT), 0));
        }

        // ---- every frame -------------------------------------------------------------------------------------------------------------
        protected override void StepActor(float dt)
        {
            var s = stage;
            if (dt > 0)
                Budget();
            SetSwapped(t >= s.swapTime);
            // the studio's lights barely touch the paddle in the tomb (the hall and the paddle's own lights do); they come back with the room
            if (room)
                room.SetLighting(Ease(s.swapTime, s.swapTime + .5f, t));
            CameraAt(t, out var eye, out var look, out float lens);
            var forward = (look - eye).normalized;
            var right = Vector3.Cross(Vector3.up, forward).normalized;
            var up = Vector3.Cross(forward, right);
            sprites.Begin(right, up, eye);
            flames.Begin(right, up, eye);
            ribbons.Begin(right, up, eye);
            cover.Begin(right, up, eye);

            // the paddle grows out of the core spinning and falls into place; the first frame warms its shader at almost no size
            float g = V(C.PScale);
            bool warm = t <= 0;
            paddleVisible = g > 0 || warm;
            paddleScale = g > 0 ? Mathf.Max(g, 1e-3f) : warm ? 1e-3f : 1;
            paddleLift = V(C.PLift);
            paddleBack = V(C.PBack);

            if (!swapped)
            {
                Torches();
                Lights(eye);
                Statue();
                Toad();
                Effects();
                if (t >= s.closeTime - .05f)
                    CloseUp();
            }
            else
                foreach (var l in padLights)
                    l.enabled = false;
            Cover();
            Post(eye, look, lens);
            sprites.End();
            flames.End();
            ribbons.End();
            cover.End();
        }

        float TorchLevel(int i)
        {
            int k = stage.torchPair[i], side = stage.torchSide[i];
            float t0 = stage.torchTimes[k] + (k == 0 ? .16f : .05f) * (side > 0 ? 1 : 0);
            if (t < t0)
                return 0;
            float d = t - t0, ph = k * 1.7f + side;
            return Ease(0, .10f, d) * (1 + 1.1f * Mathf.Exp(-d / .16f)) * (1 + .09f * Mathf.Sin(13 * t + ph) + .06f * Mathf.Sin(29 * t + 2 * ph));
        }

        void Torches()
        {
            var s = stage;
            for (int i = 0; i < s.torches.Length; i++)
            {
                float v = torchLevel[i] = TorchLevel(i);
                if (v <= 0)
                    continue;
                float b = Mathf.Min(v, 1.25f);
                var p = s.torches[i];
                int k = s.torchPair[i], side = s.torchSide[i];
                int frame = (int)(t * 24 + k * 7 + (side > 0 ? 13 : 0)) % 32;
                flames.Flame(p - Wd(0, 0, .10f), .40f * (.5f + .5f * b) / s.pk, 1.25f * (.45f + .55f * b) / s.pk, 1.25f * Mathf.Min(v, 1.6f), frame);
                sprites.Sprite(p + Wd(0, 0, .42f), .95f * (.6f + .4f * b) / s.pk, new Color(1, .42f, .12f), .60f * v, Cards.Glow);
                sprites.Sprite(p + Wd(0, 0, .40f), 2.6f / s.pk, new Color(1, .35f, .08f), .075f * v, Cards.Glow);
                int embers = lite ? 3 : 7;
                for (int e = 0; e < embers; e++)
                {
                    float a = emberA[i * 7 + e], c = emberB[i * 7 + e];
                    float ph = Mathf.Repeat(t * .42f + a, 1);
                    var at = p + Wd(.18f * Mathf.Sin(ph * 7 + k) + (c - .5f) * .2f, .15f * Mathf.Cos(ph * 5 + k), .3f + ph * 2.4f);
                    float sn = Mathf.Sin(Mathf.PI * ph);
                    sprites.Sprite(at, .022f / s.pk, new Color(1, .45f, .12f), 5 * v * sn * sn, Cards.Glow);
                }
            }
        }

        int AddLight(int n, Vector3 position, Color color, float watts, Vector3 spotDirection = default, float spotCos = -2)
        {
            if (n >= LightCount || watts <= 0)
                return n;
            float k = watts * WattsToStage / (stage.pk * stage.pk);
            lightPos[n] = position;
            lightCol[n] = new Vector4(color.r * k, color.g * k, color.b * k, 0);
            lightSpot[n] = new Vector4(spotDirection.x, spotDirection.y, spotDirection.z, spotCos);
            return n + 1;
        }

        void Lights(Vector3 eye)
        {
            var s = stage;
            float dim = V(C.Dim), lit = 0;
            int n = 0;
            var torch = new Color(1, .52f, .22f);
            if (lite)
                // phones: two neighbouring torches on the same side share one light
                for (int i = 0; i < s.torches.Length; i++)
                {
                    lit += torchLevel[i];
                    int j = i + 2;
                    if ((s.torchPair[i] & 1) == 1)
                        continue;
                    bool pair = j < s.torches.Length && s.torchSide[j] == s.torchSide[i];
                    float a = torchLevel[i], b = pair ? torchLevel[j] : 0;
                    var at = pair ? (s.torchLights[i] + s.torchLights[j]) * .5f : s.torchLights[i];
                    n = AddLight(n, at, torch, 215 * (a + b) * dim);
                }
            else
                for (int i = 0; i < s.torches.Length; i++)
                {
                    lit += torchLevel[i];
                    n = AddLight(n, s.torchLights[i], torch, 215 * torchLevel[i] * dim);
                }
            lit /= Mathf.Max(1, s.torches.Length);
            var keyDir = (s.keyTarget - s.keyLight).normalized;
            n = AddLight(n, s.keyLight, new Color(.70f, .85f, 1), V(C.Key), keyDir, Mathf.Cos(19 * Mathf.Deg2Rad));
            // the warm light and the toad's key are area lights in the demo: facing their subject they shine four times a point light's strength
            n = AddLight(n, s.warmLight, new Color(1, .55f, .25f), V(C.Warm) * AreaGain);
            float eg = V(C.EyeGlow);
            foreach (var p in s.eyeLights)
                n = AddLight(n, p, new Color(.35f, 1, .22f), 26 * eg);
            var core = new Vector3(V(C.CoreX), V(C.CoreY), V(C.CoreZ));
            n = AddLight(n, core + Wd(0, -.3f, 0), Color.white, V(C.CoreLight));
            float tri = V(C.Tri);
            for (int i = 0; i < s.triLights.Length; i++)
            {
                var c = Trio[i];
                float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                n = AddLight(n, s.triLights[i], new Color(Mathf.Max(c.r / m, .05f), Mathf.Max(c.g / m, .05f), Mathf.Max(c.b / m, .05f)), 190 * tri);
            }
            n = AddLight(n, s.toadKeyLight, new Color(1, .93f, .85f), V(C.ToadKey) * AreaGain);
            Shader.SetGlobalVectorArray(LightPosId, lightPos);
            Shader.SetGlobalVectorArray(LightColId, lightCol);
            Shader.SetGlobalVectorArray(LightSpotId, lightSpot);
            Shader.SetGlobalFloat(LightCountId, n);
            Shader.SetGlobalMatrix(WorldToStageId, root.worldToLocalMatrix);
            Shader.SetGlobalVector(CameraPosId, eye);
            float fog = .9f * Mathf.Min(lit, 1.15f) * (.25f + .75f * dim);
            Shader.SetGlobalVector(FogId, new Vector4(.021f * s.pk, fog, W(0, 0, 1).y, W(0, 0, 9).y));
            float amb = V(C.Ambient);
            Shader.SetGlobalColor(AmbientId, new Color(.010f * amb, .014f * amb, .020f * amb));

            // the light rays from the vault and the dust in them
            float ray = V(C.Ray);
            for (int i = 0; i < 3; i++)
            {
                float x = i == 0 ? -.9f : i == 1 ? .2f : 1.2f, w = i == 0 ? 1.1f : i == 1 ? 1.6f : .9f;
                sprites.Sprite(W(x - .5f, 23.2f, 7.2f), 7f / s.pk, new Color(.55f, .78f, 1), ray * (.8f + .2f * Mathf.Sin(t * .7f + i * 2)), Cards.Glow, -.10f, w / 7);
            }
            int dust = lite ? 30 : 70;
            for (int i = 0; i < dust; i++)
            {
                float a = dustR[i * 3], b = dustR[i * 3 + 1], c = dustR[i * 3 + 2];
                float ph = Mathf.Repeat(c + t * .018f * (1 + a), 1);
                var p = W((a - .5f) * 9 + .4f * Mathf.Sin(t * .5f + b * 9), 4 + b * 19, ph * 8);
                sprites.Sprite(p, .018f / s.pk, new Color(1, .8f, .55f), 1.2f * lit * Mathf.Sin(Mathf.PI * ph) * (.5f + .5f * Mathf.Sin(t * 2 + a * 40)), Cards.Glow);
            }
        }

        void Statue()
        {
            var s = stage;
            statue.enabled = t <= s.feedTime + .6f;
            statueMaterial.SetVector(MotionId, new Vector4(V(C.Tau), V(C.Tremble), t, s.gravity));
            statueMaterial.SetFloat(EyeGlowId, V(C.EyeGlow));
            statueMaterial.SetFloat(CrackId, V(C.Crack));
            float prog = V(C.Prog);
            circuits.enabled = prog > 0;
            circuitMaterial.SetFloat(ProgId, prog);
            circuitMaterial.SetFloat(BoostId, V(C.Circ));
            circuitMaterial.SetFloat(ClockId, t);
        }

        void Toad()
        {
            var s = stage;
            bool alive = t >= s.breakTime - .02f && t < s.closeTime + .02f;
            if (toadRoot.gameObject.activeSelf != alive)
                toadRoot.gameObject.SetActive(alive);
            if (!alive)
                return;
            if (graph.IsValid())
            {
                clipPlayable.SetTime(Mathf.Max(0, t - s.toadClipStart));
                graph.Evaluate();
            }
            float aura = V(C.Aura), dissolve = V(C.Dissolve);
            foreach (var m in toadMaterials)
            {
                m.SetFloat(AuraId, aura);
                m.SetFloat(DissolveId, dissolve);
            }
        }

        // ---- the effects of the story (k18_reveal.py apply) -----------------------------------------------------------------------------
        void Effects()
        {
            var s = stage;
            // the eyes light up
            float eg = V(C.EyeGlow);
            if (eg > 0)
                foreach (var e in eyes)
                {
                    var q = e + Wd(-.06f * Mathf.Sign(e.x), -.62f, -.06f);
                    sprites.Sprite(q, .55f * (1 + .1f * Mathf.Sin(t * 9)) / s.pk, new Color(.30f, 1, .16f), .20f * eg, Cards.Glow);
                    sprites.Sprite(q, 1.5f / s.pk, new Color(.30f, 1, .25f), .05f * eg, Cards.Glow);
                    float fl = Mathf.Exp(-Mathf.Pow((t - s.eyesTime - .72f) / .20f, 2));
                    sprites.Sprite(q, 1.1f / s.pk, new Color(.8f, 1, .6f), 1.5f * fl, Cards.Star);
                    sprites.Sprite(q, .30f * (.4f + fl) / s.pk, new Color(.4f, 1, .3f), .55f * fl, Cards.Glow, 0, 7);
                }

            // three energies pour in from the hall and turn into a core that sinks into the statue
            if (t < s.breakTime + .1f)
            {
                var src = streamFrom;
                var turns = StreamTurns;
                for (int i = 0; i < 3; i++)
                {
                    Stream(s.streamTime + .10f * i, 1.35f, src[i], s.core, Trio[i], turns[i], 5, .20f, 5, 10 * i, .65f);
                    float k = Ease(s.streamTime - .6f, s.streamTime, t) * (1 - Ease(s.streamTime + .9f, s.streamTime + 1.6f, t));
                    sprites.Sprite(src[i], 1.1f * (1 + .15f * Mathf.Sin(t * 11 + i)) / s.pk, Trio[i], 1.6f * k, Cards.Glow);
                    sprites.Sprite(src[i], .35f / s.pk, Color.Lerp(Trio[i], Color.white, .6f), 3 * k, Cards.Glow);
                }
                float hit = t >= s.coreInTime + .45f ? Mathf.Exp(-(t - s.coreInTime - .45f) * 4) : 0;
                var c0 = s.chest + Wd(0, -1, 0);
                sprites.Sprite(c0, 3.6f * (.4f + hit) / s.pk, new Color(.9f, 1, .85f), .75f * hit, Cards.Glow);
                if (hit > .18f)
                    sprites.Sprite(c0, (1 + 5 * (1 - hit)) / s.pk, new Color(.6f, 1, .6f), 1.2f * hit, Cards.Ring);
                Burst(s.coreInTime + .45f, s.chest + Wd(0, -.8f, 0), 60, 9, .9f, .10f, 5, -2, 6, Cards.Star);
            }
            var corePos = new Vector3(V(C.CoreX), V(C.CoreY), V(C.CoreZ));
            Core(corePos, V(C.CoreG), V(C.CoreScale));

            // the statue shatters
            if (t >= s.breakTime && t < s.feedTime)
            {
                float d = t - s.breakTime;
                sprites.Sprite(s.chest + Wd(0, -1.5f, .6f), 9 * (1 + d) / s.pk, new Color(.85f, 1, .8f), 2.6f * Mathf.Exp(-d * 9), Cards.Glow);
                sprites.Sprite(s.chest + Wd(0, -1.2f, .4f), (.6f + 9 * Mathf.Pow(d, .6f)) / s.pk, new Color(.7f, 1, .75f), 2.4f * Mathf.Exp(-d * 5), Cards.Ring);
                Burst(s.breakTime, s.chest + Wd(0, -.6f, .4f), lite ? 80 : 170, 15, 1.7f, .10f, 6, -4, 7, Cards.Star);
                float ds = V(C.Tau) * 1.2f;
                var origin = s.chest + Wd(0, -.4f, -1.2f);
                for (int i = 0; i < puffDir.Length; i++)
                {
                    var p = origin + Wd(puffDir[i].x * 2.6f, puffDir[i].y * 1.7f, puffDir[i].z * 2.0f) * (1 - Mathf.Exp(-1.5f * ds));
                    float size = (.8f + 1.6f * ds) * (.6f + .6f * Frac(i * .618f));
                    sprites.Sprite(p, size / s.pk, new Color(.46f, .40f, .32f), .16f * Mathf.Exp(-ds * .9f) * Ease(0, .12f, d), Cards.Puff, i * 2.3f + d * .2f);
                }
            }

            // it gathers its power; the paddle is forged
            if (t > s.breakTime + .8f && t < s.closeTime)
            {
                var waist = s.seat + Wd(0, -1.1f, .5f);
                float k = Ease(s.breakTime + 1.2f, s.breakTime + 1.9f, t) * (1 - Ease(s.forgeTime + .25f, s.forgeTime + .7f, t));
                if (k > 0)
                    for (int i = 0; i < 6; i++)
                    {
                        ribbons.BeginStrip(60);
                        for (int j = 0; j < 60; j++)
                        {
                            float u = j / 59f, a = 2 * Mathf.PI * (u * 1.5f + t * .75f + i / 6f), rr = 2.4f - .9f * u + .25f * Mathf.Sin(u * 9 + t * 4 + i);
                            var p = new Vector3(waist.x + rr * Mathf.Cos(a) / s.pk, W(0, 0, 1.5f + 6.4f * u).y, waist.z + rr * Mathf.Sin(a) * .9f / s.pk);
                            float sn = Mathf.Max(Mathf.Sin(Mathf.PI * u), 0);     // sin(pi) is a hair below zero: no power of a negative
                            ribbons.Point(p, (.13f * sn + .01f) / s.pk, Trio[i % 3], 3.6f * k * Mathf.Pow(sn, .7f) * (.75f + .25f * Mathf.Sin(t * 9 + i)), -t * 1.8f + u * 1.2f);
                        }
                    }
                int specks = lite ? 30 : 60;
                for (int i = 0; i < specks; i++)
                {
                    float ph = Mathf.Repeat(specR[i * 3] + t * .9f, 1), a = specR[i * 3 + 1] * 6.28f, rr = 3.2f * (1 - ph) + .5f;
                    var p = new Vector3(rr * Mathf.Cos(a + ph * 2) / s.pk, W(0, 0, 1.6f + specR[i * 3 + 2] * 4 + ph * 2).y, waist.z + rr * Mathf.Sin(a + ph * 2) * .6f / s.pk);
                    sprites.Sprite(p, .06f / s.pk, Color.Lerp(Trio[i % 3], Color.white, .4f), 3.5f * k * Mathf.Sin(Mathf.PI * ph), Cards.Star);
                }
                var pc = new Vector3(0, PaddleCentre + V(C.PLift), V(C.PBack));
                float fl = t >= s.forgeTime ? Mathf.Exp(-(t - s.forgeTime) * 5) : 0;
                sprites.Sprite(pc + Wd(0, -.6f, 0), 5f / s.pk, new Color(.9f, .95f, 1), 1.2f * fl, Cards.Glow);
                if (fl > .12f)
                    sprites.Sprite(pc + Wd(0, -.6f, 0), (.5f + 7 * Mathf.Pow(t - s.forgeTime, .7f)) / s.pk, new Color(.8f, .9f, 1), 1.1f * fl, Cards.Ring);
                Burst(s.forgeTime, pc, lite ? 60 : 110, 12, 1.3f, .09f, 8, -2, 6, Cards.Star);
                float k2 = Ease(s.forgeTime + .15f, s.forgeTime + .5f, t) * (1 - .4f * Ease(s.closeTime - .4f, s.closeTime, t));
                if (k2 > 0)
                    for (int i = 0; i < 3; i++)
                    {
                        ribbons.BeginStrip(70);
                        for (int j = 0; j < 70; j++)
                        {
                            float u = j / 69f, a = 2 * Mathf.PI * (u * 1.4f + t * .9f + i / 3f), rr = (1.55f + .25f * Mathf.Sin(u * 8 + t * 3 + i)) * (1 - .25f * u);
                            var p = new Vector3(rr * Mathf.Cos(a) / s.pk, W(0, 0, 3.2f - .4f + 4.1f * u).y, rr * Mathf.Sin(a) / s.pk);
                            float sn = Mathf.Sin(Mathf.PI * u);
                            ribbons.Point(p, (.11f * sn + .01f) / s.pk, Trio[i], 3.0f * k2 * sn, -t * 1.5f + u);
                        }
                    }
                for (int i = 0; i < 3; i++)
                    Stream(s.feedTime - .12f + .08f * i, .75f, feedFrom[i], pc + Wd(0, -.2f, 0), Trio[i], FeedTurns[i], 5, .18f, 5, 40 + 10 * i, .7f);
                // the toad turns to light and flows into the paddle
                float qf = (t - s.feedTime - .15f) / .8f;
                if (qf > 0 && bones.Length > 0)
                    for (int i = 0; i < feedR.Length; i += lite ? 2 : 1)
                    {
                        float u = Mathf.Clamp01((qf - feedR[i]) / .55f), e = Mathf.Pow(u, 2.2f);
                        if (u <= 0 || u >= 1)
                            continue;
                        var b = bones[feedBoneIndex[i]];
                        var p0 = root.InverseTransformPoint(b.position) + new Vector3(feedBone[i].x - .5f, feedBone[i].y - .2f, feedBone[i].x * .3f) * (.6f * s.toadScale);
                        var mid = p0 + Wd(feedMid[i].x * 3, feedMid[i].y, feedMid[i].z * 3);
                        var end = pc + Wd(feedEnd[i].x * 1.4f, feedEnd[i].y * .1f, feedEnd[i].z * 2.0f);
                        var p = (1 - e) * (1 - e) * p0 + 2 * e * (1 - e) * mid + e * e * end;
                        sprites.Sprite(p, .07f * (1 - .4f * e) / s.pk, new Color(.21f, 1, .10f), 4, Cards.Glow);
                    }
            }
        }

        static float Frac(float x) => x - Mathf.Floor(x);

        /// <summary>A ball of energy: white heart, the three colours turning round it.</summary>
        void Core(Vector3 p, float g, float scaleK)
        {
            if (g <= .01f)
                return;
            float q = scaleK * g / stage.pk;
            sprites.Sprite(p, 1.15f * q * (1 + .06f * Mathf.Sin(t * 17)), new Color(.92f, .97f, 1), 1.9f * g, Cards.Glow);
            sprites.Sprite(p, .42f * q, Color.white, 5 * g, Cards.Glow);
            for (int i = 0; i < 3; i++)
            {
                float a = t * 5.2f + i * 2.094f;
                sprites.Sprite(p + Wd(Mathf.Cos(a), -.1f, Mathf.Sin(a)) * (.42f * scaleK * g), .95f * q, Trio[i], 1.7f * g, Cards.Glow);
                float el = i * 1.05f + t * .6f;
                ribbons.BeginStrip(40);
                for (int j = 0; j < 40; j++)
                {
                    float u = j / 39f, th = a + u * 4.2f, rr = (.95f - .35f * u) * scaleK * g;
                    var off = Wd(rr * Mathf.Cos(th), rr * Mathf.Sin(th) * Mathf.Sin(el), rr * Mathf.Sin(th) * Mathf.Cos(el));
                    ribbons.Point(p + off, (.10f * scaleK * g * (1 - u) + .004f) / stage.pk, Trio[i], 4.5f * g * (1 - u), t * 2 + u * .8f);
                }
            }
            sprites.Sprite(p, 3.4f * q, new Color(.6f, .8f, 1), .22f * g, Cards.Glow);
        }

        /// <summary>A path from start to end that winds in (the demo's spiral), s 0..1.</summary>
        Vector3 Spiral(Vector3 start, Vector3 end, float u, float turns, int seed)
        {
            var d = start - end;
            float r0 = new Vector2(d.x, d.y).magnitude, a0 = Mathf.Atan2(d.y, d.x);
            float r = r0 * Mathf.Pow(1 - u, 1.25f);
            float a = a0 + turns * 2 * Mathf.PI * Mathf.Pow(u, 1.15f) + .12f * Mathf.Sin(u * 9 + seed);
            return new Vector3(end.x + r * Mathf.Cos(a), end.y + r * Mathf.Sin(a), end.z + d.z * Mathf.Pow(1 - u, 1.1f));
        }

        /// <summary>An energy pouring from start to end: strands of light, the head first, sparks along it.</summary>
        void Stream(float t0, float dur, Vector3 start, Vector3 end, Color color, float turns, int strands, float width, float power, int seed, float tail)
        {
            float h = (t - t0) / dur;
            if (h <= 0 || h >= 1 + tail + .02f)
                return;
            float lo = Mathf.Max(h - tail, 0), hi = Mathf.Min(h, 1);
            if (hi - lo > .01f)
                for (int j = 0; j < strands; j++)
                {
                    ribbons.BeginStrip(48);
                    var off = Wd(Mathf.Sin(j * 2.4f + seed), Mathf.Cos(j * 1.7f) * .5f, Mathf.Cos(j * 2.4f + seed)) * stage.pk;
                    float w = width * (.6f + .4f * ((j * 37) % 10) / 10f);
                    for (int i = 0; i < 48; i++)
                    {
                        float u = Mathf.Lerp(lo, hi, i / 47f), f = (u - lo) / Mathf.Max(h - lo, 1e-3f);
                        var p = Spiral(start, end, u, turns + .06f * j, seed + j);
                        p += off * ((.28f * (1 - u) + .02f) * Mathf.Sin(u * 14 + j + t * 3)) / stage.pk;
                        float tip = h < 1 ? Mathf.Sqrt(Mathf.Clamp01((hi - u) / .07f)) : 1;
                        ribbons.Point(p, (w * (.35f + .65f * f) * tip + .002f) / stage.pk, color, power * Mathf.Pow(f, 1.5f) * Mathf.Clamp01((1 - u) * 12 + .4f), -t * 1.4f + j * .3f + u * 2);
                    }
                }
            var r = Numbers(seed + 50, 34 * 4);
            for (int i = 0; i < 34; i++)
            {
                float u = Mathf.Clamp01(h - tail * r[i * 4] * 1.1f);
                if (u <= 0 || u >= .985f)
                    continue;
                var p = Spiral(start, end, u, turns, seed) + new Vector3(r[i * 4 + 1] - .5f, r[i * 4 + 2] - .5f, r[i * 4 + 3] - .5f) * (.7f * (1 - u) / stage.pk);
                sprites.Sprite(p, (.05f + .05f * r[i * 4 + 3]) / stage.pk, Color.Lerp(color, Color.white, .4f), 4, Cards.Star);
            }
        }

        float[] Numbers(int seed, int n)
        {
            if (!burstNums.TryGetValue(seed, out var a))
            {
                var r = new System.Random(seed);
                a = new float[n];
                for (int i = 0; i < n; i++)
                    a[i] = (float)r.NextDouble();
                burstNums[seed] = a;
            }
            return a;
        }

        /// <summary>Sparks thrown out from a point: drag, gravity, twinkling, gone after their life.</summary>
        void Burst(float t0, Vector3 at, int n, float speed, float life, float size, int seed, float gravity, float power, int cell, Vector3 spread = default, float drag = 1.6f)
        {
            float d = t - t0;
            if (d < 0 || d > life)
                return;
            if (!burstDirs.TryGetValue(seed, out var dirs) || dirs.Length < n)
            {
                var r = new System.Random(seed);
                dirs = new Vector3[n];
                for (int i = 0; i < n; i++)
                    dirs[i] = Gauss3(r).normalized;
                burstDirs[seed] = dirs;
            }
            var nums = Numbers(seed + 1000, n * 4);
            float x = (1 - Mathf.Exp(-drag * d)) / drag;
            for (int i = 0; i < n; i++)
            {
                var dir = spread == default ? dirs[i] : Vector3.Scale(dirs[i], spread);
                float sp = speed * (.25f + .75f * nums[i * 4]);
                var p = at + Wd(dir.x, dir.y, dir.z) * (sp * x) + Wd(0, 0, .5f * gravity * d * d);
                float lf = (.45f + .55f * nums[i * 4 + 1]) * life, k = Mathf.Clamp01(1 - d / lf);
                if (k <= 0)
                    continue;
                var c = Color.Lerp(Trio[i % 3], Color.white, .25f);
                float tw = .6f + .4f * Mathf.Sin(d * 40 + nums[i * 4 + 2] * 6);
                sprites.Sprite(p, size * (.5f + .7f * nums[i * 4 + 3]) * (.3f + .7f * k) / stage.pk, c, power * Mathf.Pow(k, 1.2f) * tw, cell);
            }
        }

        // ---- the close-up on the paddle (k18_reveal.py closeup_fx); positions in paddle metres -----------------------------------------
        static readonly Vector2[][] Pen =
        {
            Q(262, 430, 180, 720, 95, 1030), Q(540, 325, 400, 470, 235, 680), Q(235, 660, 330, 760, 440, 860), Q(475, 520, 530, 460, 640, 310), Q(640, 310, 570, 560, 490, 820),
            Q(900, 195, 800, 250, 715, 320, 690, 400, 715, 470, 790, 520, 840, 580, 835, 650, 780, 710, 700, 725, 645, 690, 640, 610, 690, 530, 760, 480, 810, 420, 850, 310),
            Q(35, 1170, 240, 1010, 480, 880, 890, 735),
        };
        static readonly Vector2[] PenRange = { new Vector2(0, .15f), new Vector2(.15f, .28f), new Vector2(.28f, .38f), new Vector2(.40f, .46f), new Vector2(.46f, .60f), new Vector2(.62f, .86f), new Vector2(.86f, .97f) };

        static Vector2[] Q(params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++)
                p[i] = new Vector2(xy[2 * i] / 3 + 560, xy[2 * i + 1] / 3 + 310);
            return p;
        }

        /// <summary>Where the brush of K18 is (paddle metres), from the strokes traced on the painting.</summary>
        static bool PenTip(float order, out Vector3 tip)
        {
            const float Mm = .2724e-3f;
            tip = default;
            for (int s = 0; s < Pen.Length; s++)
            {
                if (order < PenRange[s].x || order > PenRange[s].y)
                    continue;
                var p = Pen[s];
                float total = 0;
                for (int i = 1; i < p.Length; i++)
                    total += Vector2.Distance(p[i - 1], p[i]);
                float want = (order - PenRange[s].x) / (PenRange[s].y - PenRange[s].x) * total, run = 0;
                for (int i = 1; i < p.Length; i++)
                {
                    float seg = Vector2.Distance(p[i - 1], p[i]);
                    if (run + seg >= want || i == p.Length - 1)
                    {
                        var q = Vector2.Lerp(p[i - 1], p[i], Mathf.Clamp01((want - run) / Mathf.Max(seg, 1e-4f)));
                        tip = new Vector3((q.x - 510) * Mm, -.016f, (1524 - q.y) * Mm);
                        return true;
                    }
                    run += seg;
                }
            }
            return false;
        }

        void CloseUp()
        {
            var s = stage;
            float k = Ease(s.closeTime, s.closeTime + .4f, t) * (1 - .5f * Ease(s.gripTime, s.gripTime + .6f, t));
            // wisps of the three energies slipping past the paddle
            if (k > 0)
                for (int i = 0; i < 6; i++)
                {
                    ribbons.BeginStrip(60);
                    float side = i % 2 == 1 ? -1 : 1;
                    for (int j = 0; j < 60; j++)
                    {
                        float u = j / 59f;
                        float x = side * (.135f + .020f * Mathf.Sin(u * 7 + t * 1.7f + i)) * (1 - .10f * u), y = .06f * Mathf.Sin(u * 5 + t * 1.3f + i * 2) + .035f, z = .45f - .42f * u;
                        float flow = Mathf.Clamp01(Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.6f - Mathf.Repeat(t * .42f + i * .37f, 1.6f) + .5f)));
                        ribbons.Point(P(x, y, z), .010f * Mathf.Sin(Mathf.PI * u) + .001f, Trio[i % 3], 3.4f * k * flow, -t * 1.2f + i + u * 1.4f);
                    }
                }
            // the toad takes shape: green light rushes in, a ring when it is whole
            float g = Ease(17.05f, 17.35f, t) * (1 - Ease(18.35f, 18.75f, t));
            if (g > 0)
            {
                var r = Numbers(310, 140 * 4);
                for (int i = 0; i < 140; i++)
                {
                    float u = Mathf.Repeat(r[i * 4] + t * 1.15f, 1), e = Mathf.Pow(u, 1.8f), b = r[i * 4 + 1] * 6.28f;
                    var p0 = P(-.04f + .26f * Mathf.Cos(b), -.030f - .05f * r[i * 4 + 2], .27f + .22f * Mathf.Sin(b));
                    var p1 = P(-.040f + (r[i * 4 + 3] - .5f) * .085f, -.0125f, .268f + (r[i * 4 + 2] - .5f) * .15f);
                    sprites.Sprite(Vector3.Lerp(p0, p1, e), .0024f * (1.2f - .7f * e), new Color(.21f, 1, .07f), 3.2f * g * Mathf.Sin(Mathf.PI * u), Cards.Glow);
                }
                sprites.Sprite(P(-.04f, -.012f, .27f), .13f, new Color(.19f, 1, .05f), .09f * g, Cards.Glow);
            }
            float d = t - 18.62f;
            if (d > 0 && d < .7f)
            {
                sprites.Sprite(P(-.04f, -.020f, .27f), .03f + .16f * d, new Color(.32f, 1, .13f), 1.5f * Mathf.Exp(-d * 10), Cards.Ring);
                Burst(18.62f, P(-.04f, -.012f, .27f), 46, 4.5f, .7f, .035f, 21, 0, 5, Cards.Star, new Vector3(1, .25f, 1));
            }
            // the brush writes K18 with a white-hot tip and sheds sparks
            float order = V(C.RevK18);
            if (order >= 0 && order <= 1 && PenTip(order, out var tip))
            {
                var at = P(tip.x, tip.y, tip.z);
                sprites.Sprite(at, .020f, new Color(1, .75f, .45f), 1.5f, Cards.Glow);
                sprites.Sprite(at, .0075f, new Color(1, .95f, .85f), 5, Cards.Glow);
                sprites.Sprite(at, .024f, new Color(1, .85f, .6f), 2.2f, Cards.Star, t * 3);
            }
            for (int j = 0; j < 26; j++)
            {
                float tj = 18.23f + j * .062f, oj = Eval("rev_k18", tj);
                if (oj >= 0 && oj <= 1 && t > tj && t < tj + .42f && PenTip(oj, out var pj))
                    BurstSmall(tj, P(pj.x, pj.y, pj.z), 7, 2.6f, .42f, .020f, 400 + j, new Color(1, .55f, .2f));
            }
            if (t > 19.75f)
            {
                float e = t - 19.75f;
                sprites.Sprite(P(.0763f, -.016f, .3178f), .030f * Mathf.Exp(-e * 2.5f), new Color(1, .95f, .85f), 3 * Mathf.Exp(-e * 3), Cards.Star);
            }
            // the grip: three bands wind down round it
            float h = (t - s.gripTime + .15f) / 1.45f;
            if (h > 0 && h < 1.75f)
                for (int i = 0; i < 3; i++)
                {
                    float lo = Mathf.Max(h - .75f, 0), hi = Mathf.Min(h, 1.06f);
                    if (hi <= lo)
                        continue;
                    ribbons.BeginStrip(90);
                    float fade = 1 - Ease(.98f, 1.25f, h);
                    for (int j = 0; j < 90; j++)
                    {
                        float u = Mathf.Lerp(lo, hi, j / 89f), th = 2 * Mathf.PI * (u * 2.6f + i / 3f), z = .128f - .096f * u;
                        float rr = .0315f + .0035f * Mathf.Sin(u * 11 + t * 5), f = (u - lo) / Mathf.Max(h - lo, 1e-3f);
                        ribbons.Point(P(rr * Mathf.Sin(th), -rr * Mathf.Cos(th) * .92f, z), .0052f * f + .0008f, Trio[i], 4.5f * Mathf.Pow(f, 1.3f) * fade, -t * 2.2f + u * 4);
                        if (j == 89 && h < 1.05f)
                            sprites.Sprite(P(rr * Mathf.Sin(th), -rr * Mathf.Cos(th) * .92f, z), .010f, Color.Lerp(Trio[i], Color.white, .5f), 2.5f, Cards.Glow);
                    }
                }
            // F, P, T stamped into the pommel
            var times = stampTimes;
            var xs = StampX;
            var cs = StampColors;
            const float Zb = .0158f;
            for (int i = 0; i < 3; i++)
            {
                float e = t - times[i];
                var pos = P(xs[i], -.0330f, Zb);
                if (e > -.22f && e < 0)
                {
                    float u = 1 + e / .22f;
                    CameraAt(t, out var eye, out _, out _);
                    var from = eye + (pos - eye) * .55f;
                    sprites.Sprite(Vector3.Lerp(from, pos, u * u), .010f + .010f * (1 - u), cs[i], 2 * u, Cards.Glow);
                }
                if (e >= 0 && e < .8f)
                {
                    sprites.Sprite(pos, .022f * (.6f + Mathf.Exp(-e * 12)), Color.Lerp(cs[i], Color.white, .4f), 2.4f * Mathf.Exp(-e * 9), Cards.Glow);
                    sprites.Sprite(pos, .006f + .075f * Mathf.Pow(e, .7f), Color.Lerp(cs[i], Color.white, .3f), 2.4f * Mathf.Exp(-e * 7), Cards.Ring);
                    BurstSmall(times[i], pos, 34, 3.2f, .6f, .026f, 500 + i, cs[i]);
                }
            }
            // the paddle's own lights (real lights, the paddle only)
            float pad = V(C.Pad);
            for (int i = 0; i < padLights.Length && i < s.padLights.Length; i++)
                SetLight(padLights[i], s.padLights[i], s.padColors[i], s.padPower[i] * pad / (s.pk * s.pk));
        }

        /// <summary>Sparks in paddle metres (the burst of the close-up: one colour).</summary>
        void BurstSmall(float t0, Vector3 at, int n, float speed, float life, float size, int seed, Color color)
        {
            float d = t - t0;
            if (d < 0 || d > life)
                return;
            if (!burstDirs.TryGetValue(seed, out var dirs) || dirs.Length < n)
            {
                var r = new System.Random(seed);
                dirs = new Vector3[n];
                for (int i = 0; i < n; i++)
                    dirs[i] = Gauss3(r).normalized;
                burstDirs[seed] = dirs;
            }
            var nums = Numbers(seed + 1000, n * 4);
            float x = (1 - Mathf.Exp(-3 * d)) / 3;
            for (int i = 0; i < n; i++)
            {
                var p = at + dirs[i] * (speed * (.25f + .75f * nums[i * 4]) * x / stage.pk) + new Vector3(0, -.5f * 3 * d * d / stage.pk, 0);
                float lf = (.45f + .55f * nums[i * 4 + 1]) * life, k = Mathf.Clamp01(1 - d / lf);
                if (k > 0)
                    sprites.Sprite(p, size / stage.pk * (.5f + .7f * nums[i * 4 + 3]) * (.3f + .7f * k), Color.Lerp(color, Color.white, .3f), 6 * Mathf.Pow(k, 1.2f), Cards.Star);
            }
        }

        /// <summary>The three energies sweep over the lens as the blades of the FPT mark (blue, green, orange), then part on the room.</summary>
        void Cover()
        {
            var s = stage;
            float t0 = s.coverTime, t1 = s.swapTime - .06f, t2 = s.swapTime + .72f;
            cover.renderer.enabled = t >= t0 && t <= t2;
            if (!cover.renderer.enabled)
                return;
            CameraAt(t, out var eye, out var look, out float lens);
            var fwd = (look - eye).normalized;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var up = Vector3.Cross(fwd, right);
            float z = t >= s.swapTime ? .06f : Mathf.Max(V(C.Focus) * .94f, .01f);
            float hw = z * 18 / lens;
            float hh = hw / Mathf.Max(preview.previewCamera.aspect, .1f);
            var cols = CoverColors;
            float[] x0s = CoverX0, x1s = CoverX1, ups = CoverUp, delays = CoverDelay;
            const int nx = 28, ny = 60;
            for (int i = 0; i < 3; i++)
            {
                float dl = delays[i];
                float lead = -1.5f + 3.2f * Smooth5(t0 + dl, t1 - .16f + dl, t), trail = -1.75f + 3.6f * Smooth5(s.swapTime + dl * .7f, t2 - .14f + dl * .7f, t);
                int start = cover.vertices;
                for (int jy = 0; jy < ny; jy++)
                    for (int jx = 0; jx < nx; jx++)
                    {
                        float sx = jx / (nx - 1f), sy = jy / (ny - 1f);
                        float wob = .10f * Mathf.Sin(sx * 9 + t * 9 + i * 2) + .06f * Mathf.Sin(sx * 21 - t * 13 + i) + .16f * Mathf.Cos((sx - .5f) * Mathf.PI);
                        float y0 = trail + wob * .8f, y1 = Mathf.Max(lead + wob, y0 + .001f), y = y0 + (y1 - y0) * sy;
                        float edge = .035f * Mathf.Sin(y * 7 + t * 8 + i * 2.1f) + .018f * Mathf.Sin(y * 17 - t * 11 + i);
                        float x = x0s[i] + (x1s[i] - x0s[i]) * sx + edge + .24f * y * ups[i];
                        float rim = Mathf.Min(Mathf.Min(x0s[i] > -1 ? sx / .05f : 1, x1s[i] < 1 ? (1 - sx) / .05f : 1), Mathf.Min((y - y0) / .05f, (y1 - y) / .05f));
                        var p = eye + fwd * (z * (1 - .006f * i)) + right * (x * hw) + up * (y * ups[i] * hh);
                        cover.Vertex(p, new Color(cols[i].r, cols[i].g, cols[i].b, Mathf.Clamp01(rim)), new Vector2(y * .55f - t * 1.6f, sx * 1.6f + i * .3f));
                    }
                for (int jy = 0; jy < ny - 1; jy++)
                    for (int jx = 0; jx < nx - 1; jx++)
                    {
                        int q = start + jy * nx + jx;
                        cover.Triangle(q, q + 1, q + nx + 1);
                        cover.Triangle(q, q + nx + 1, q + nx);
                    }
            }
        }

        static float Smooth5(float a, float b, float x)
        {
            float u = Mathf.Clamp01((x - a) / (b - a));
            return u * u * u * (u * (u * 6 - 15) + 10);
        }

        /// <summary>Bloom and vignette through the whole reveal, the demo's depth of field (lens, focus, aperture) on desktops.</summary>
        void Post(Vector3 eye, Vector3 look, float lens)
        {
            exposure.postExposure.value = HallExposure * (1 - Ease(stage.swapTime, stage.swapTime + .5f, t));
            if (!depth)
                return;
            float focus = Mathf.Max(V(C.Focus), .01f) * scale;
            // the demo's f-stop belongs to a hall eight times larger: at this size it is the f-stop times pk / scale; a wide aperture
            // (small number) blurs sooner behind the focus and more
            float aperture = Mathf.Clamp(V(C.FStop) * stage.pk / scale, 1, 32);
            depth.gaussianStart.value = focus * (1 + .12f * aperture);
            depth.gaussianEnd.value = focus * (1.6f + .5f * aperture);
            depth.gaussianMaxRadius.value = Mathf.Clamp(1.5f / aperture, .5f, 1.25f);
            depth.active = !swapped;
        }

        // ---- light geometry rebuilt each frame --------------------------------------------------------------------------------------------
        /// <summary>Camera-facing sprites, flames, ribbons and the cover: fixed arrays, one mesh, nothing allocated per frame.</summary>
        sealed class Cards
        {
            public const int Glow = 0, Star = 1, Ring = 2, Puff = 3;
            public readonly Mesh mesh;
            public Renderer renderer;
            readonly Vector3[] positions;
            readonly Color[] colors;
            readonly Vector2[] uvs;
            readonly int[] indices;
            int nv, ni, strip, stripCount;
            Vector3 right, up, eye;
            Vector3 lastPoint;
            float lastWidth, lastStrength, lastU;
            Color lastColor;

            public int Quads => ni / 6;

            /// <summary>Whether every vertex built this frame is a finite number (tests).</summary>
            public bool Finite()
            {
                for (int i = 0; i < nv; i++)
                {
                    var p = positions[i];
                    var c = colors[i];
                    if (!(float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z) && float.IsFinite(c.r) && float.IsFinite(c.g) && float.IsFinite(c.b)
                          && float.IsFinite(c.a)))
                        return false;
                }
                return true;
            }
            public int vertices => nv;

            public Cards(int maxVertices, int maxIndices)
            {
                positions = new Vector3[maxVertices];
                colors = new Color[maxVertices];
                uvs = new Vector2[maxVertices];
                indices = new int[maxIndices];
                mesh = new Mesh { name = "K18 Light", indexFormat = maxVertices > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.MarkDynamic();
            }

            public void Begin(Vector3 r, Vector3 u, Vector3 e)
            {
                right = r;
                up = u;
                eye = e;
                nv = ni = 0;
                stripCount = 0;
            }

            public void End()
            {
                mesh.Clear(true);
                if (ni == 0)
                {
                    if (renderer)
                        renderer.enabled = false;
                    return;
                }
                mesh.SetVertices(positions, 0, nv);
                mesh.SetColors(colors, 0, nv);
                mesh.SetUVs(0, uvs, 0, nv);
                mesh.SetIndices(indices, 0, ni, MeshTopology.Triangles, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
                if (renderer)
                    renderer.enabled = true;
            }

            public void Vertex(Vector3 p, Color c, Vector2 uv)
            {
                if (nv >= positions.Length)
                    return;
                positions[nv] = p;
                colors[nv] = c;
                uvs[nv] = uv;
                nv++;
            }

            public void Triangle(int a, int b, int c)
            {
                if (ni + 3 > indices.Length || c >= nv || b >= nv)
                    return;
                indices[ni++] = a;
                indices[ni++] = b;
                indices[ni++] = c;
            }

            /// <summary>A sprite of the 2 x 2 atlas facing the camera; aspect stretches it across, angle turns it.</summary>
            public void Sprite(Vector3 p, float size, Color color, float strength, int cell, float angle = 0, float aspect = 1)
            {
                // written so that NaN fails too: one NaN light would spread over the screen through bloom
                if (!(strength > 1e-3f) || !(size > 1e-5f) || float.IsInfinity(strength) || nv + 4 > positions.Length || ni + 6 > indices.Length)
                    return;
                float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle);
                float cx = cell % 2, cy = cell / 2;
                var c = new Color(color.r, color.g, color.b, strength);
                int b = nv;
                for (int k = 0; k < 4; k++)
                {
                    float u = k == 0 || k == 3 ? -1 : 1, v = k < 2 ? -1 : 1;
                    float du = u * size * aspect, dv = v * size;
                    var off = right * (du * ca - dv * sa) + up * (du * sa + dv * ca);
                    Vertex(p + off, c, new Vector2((cx + .5f + .498f * u) / 2, 1 - (cy + .5f - .498f * v) / 2));
                }
                Triangle(b, b + 1, b + 2);
                Triangle(b, b + 2, b + 3);
            }

            /// <summary>A flame standing on p, turned round the vertical to the camera; one cell of the 8 x 4 flipbook.</summary>
            public void Flame(Vector3 p, float w, float h, float strength, int frame)
            {
                if (nv + 4 > positions.Length)
                    return;
                var d = new Vector3(eye.x - p.x, 0, eye.z - p.z).normalized;
                var side = new Vector3(-d.z, 0, d.x);
                float fx = frame % 8, fy = (frame / 8) % 4;
                var c = new Color(1, 1, 1, strength);
                int b = nv;
                for (int k = 0; k < 4; k++)
                {
                    float u = k == 0 || k == 3 ? -1 : 1, v = k < 2 ? 0 : 1;
                    Vertex(p + side * (u * w) + Vector3.up * (h * v), c, new Vector2((fx + .5f + .49f * u) / 8, 1 - (fy + 1 - v * .985f - .005f) / 4));
                }
                Triangle(b, b + 1, b + 2);
                Triangle(b, b + 2, b + 3);
            }

            /// <summary>Start a ribbon of n points (then call Point n times).</summary>
            public void BeginStrip(int n)
            {
                strip = nv;
                stripCount = 0;
            }

            /// <summary>The next point of the ribbon: half width, colour, strength, texture position along it.</summary>
            public void Point(Vector3 p, float width, Color color, float strength, float u)
            {
                if (nv + 2 > positions.Length)
                    return;
                strength = strength > 0 && strength < 1e4f ? strength : 0;     // NaN and infinity drawn as nothing
                width = width > 0 && width < 1e3f ? width : 0;
                if (stripCount > 0)
                {
                    // the segment just finished: its side faces the camera
                    var tangent = (p - lastPoint);
                    var side = Vector3.Cross(tangent, eye - p);
                    side = side.sqrMagnitude > 1e-12f ? side.normalized : right;
                    if (stripCount == 1)
                    {
                        Vertex(lastPoint - side * lastWidth, new Color(lastColor.r, lastColor.g, lastColor.b, lastStrength), new Vector2(lastU, .02f));
                        Vertex(lastPoint + side * lastWidth, new Color(lastColor.r, lastColor.g, lastColor.b, lastStrength), new Vector2(lastU, .98f));
                    }
                    Vertex(p - side * width, new Color(color.r, color.g, color.b, strength), new Vector2(u, .02f));
                    Vertex(p + side * width, new Color(color.r, color.g, color.b, strength), new Vector2(u, .98f));
                    int a = nv - 4;
                    Triangle(a, a + 1, a + 3);
                    Triangle(a, a + 3, a + 2);
                }
                lastPoint = p;
                lastWidth = width;
                lastStrength = strength;
                lastColor = color;
                lastU = u;
                stripCount++;
            }
        }
    }
}
