// Mục đích tệp: nền chung của màn trình diễn khi mở xem skin vợt trong Cửa hàng và Bộ sưu tập.
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Collections.Generic;
using PickleVerse.Audio;
using PickleVerse.Settings;
using PickleVerse.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace PickleVerse.VFX
{
    /// <summary>
    /// Plays a skin reveal (<see cref="SkinRevealData"/>) once each time that skin is inspected in the Shop or the Collection: the
    /// timeline of the approved Blender demo drives the actors of the skin (<see cref="DragonRubyReveal"/>, <see cref="BluePhoenixReveal"/>),
    /// while this base drives what every reveal shares: the dark stage in the white grid room, the camera, the paddle, sparks and smoke,
    /// glows, sound cues and the HUD, then hands the camera back. Any click, touch, key or drag skips to the end. Runs on unscaled time;
    /// nothing is allocated per frame.
    /// </summary>
    public abstract class SkinReveal : MonoBehaviour
    {
        protected const int Layer = PaddlePreviewRoom.Layer;
        const float DefaultPitch = -8;
        static readonly Dictionary<string, SkinRevealData> loaded = new Dictionary<string, SkinRevealData>();
        static Texture2D noiseTexture;
        protected static readonly int PathTexId = Shader.PropertyToID("_PathTex"), PathInfoId = Shader.PropertyToID("_PathInfo"), HeadId = Shader.PropertyToID("_Head"),
            NoiseId = Shader.PropertyToID("_Noise"), FlameId = Shader.PropertyToID("_Flame"), GlowId = Shader.PropertyToID("_Glow"), ColorId = Shader.PropertyToID("_Color"),
            RevealId = Shader.PropertyToID("_Reveal"), FormId = Shader.PropertyToID("_Form"), FillId = Shader.PropertyToID("_Fill");

        protected SkinRevealData data;
        protected PaddlePreview preview;
        protected PaddlePreviewRoom room;
        protected Transform root;
        protected float scale, t;
        protected float[] v = System.Array.Empty<float>();
        protected System.Random random;
        protected ParticleSystem embers, sparks, puffs, smoke;
        protected readonly Transform[] shocks = new Transform[3];
        protected Transform flash, streak;
        /// <summary>Set by the actor each step: the face reveal (sweep radius, band, glow), how far the paddle has formed and whether it shows.</summary>
        protected float revealSweep = -1, revealBand, revealGlow, formRadius = 10, formEdge;
        protected bool paddleVisible = true;
        /// <summary>Set by the actor each step: the paddle's size (1 = as shown) and how far it floats above its place (stage m).</summary>
        protected float paddleScale = 1, paddleLift, paddleBack;
        Vector3 pivotPosition, pivotScale = Vector3.one;
        readonly Material[] shockMaterials = new Material[3];
        Material flashMaterial, streakMaterial;
        readonly List<Material> owned = new List<Material>();
        readonly List<Object> ownedObjects = new List<Object>();
        AnimationCurve[] curves = System.Array.Empty<AnimationCurve>();
        AudioSource[] cueSources = System.Array.Empty<AudioSource>();
        bool[] cuePlayed = System.Array.Empty<bool>();
        float revealFovValue, defaultFov, uiAlpha = 1;
        bool running, firstFrame;
        Vector3 defaultPosition;
        Quaternion defaultRotation;
        Renderer[] paddleRenderers = System.Array.Empty<Renderer>();
        MaterialPropertyBlock block;
        CanvasGroup hud;
        TMP_Text hint;

        /// <summary>True while a reveal is running.</summary>
        public bool Running => running;
        /// <summary>Seconds into the running reveal.</summary>
        public float Time => t;
        /// <summary>The reveal playing, or last played.</summary>
        public SkinRevealData Data => data;

        protected abstract string[] ChannelNames { get; }
        /// <summary>Create the skin's own meshes, materials, flames and lights under <see cref="root"/>.</summary>
        protected abstract void BuildActor();
        /// <summary>Drive the skin's actors for the time <see cref="t"/> (channels in <see cref="v"/>); dt is 0 on the first frame.</summary>
        protected abstract void StepActor(float dt);
        /// <summary>Camera shake (m) for the time <see cref="t"/>.</summary>
        protected abstract float ShakeAmount();
        protected abstract Gradient EmberColors { get; }
        protected abstract Gradient PuffColors { get; }
        protected virtual void BeginActor() { }
        /// <summary>Add the skin's own values to the paddle's property block (set every step, cleared at the end).</summary>
        protected virtual void PaddleBlock(MaterialPropertyBlock block) { }
        protected virtual void EndActor() { }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            loaded.Clear();
            noiseTexture = null;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            PaddlePreview.Presented += OnPresented;
            PaddlePreview.Withdrawn += OnWithdrawn;
        }

        /// <summary>The reveal of a skin, or null when it has none.</summary>
        public static SkinRevealData Load(string skinId)
        {
            if (string.IsNullOrEmpty(skinId))
                return null;
            if (!loaded.TryGetValue(skinId, out var d))
                loaded[skinId] = d = Resources.Load<SkinRevealData>(SkinRevealData.ResourceFolder + skinId);
            return d;
        }

        /// <summary>The component that plays reveals of this kind.</summary>
        public static System.Type PlayerFor(RevealKind kind) =>
            kind == RevealKind.BluePhoenix ? typeof(BluePhoenixReveal) : kind == RevealKind.Sakura ? typeof(SakuraReveal) : kind == RevealKind.K18 ? typeof(K18Reveal)
                : typeof(DragonRubyReveal);

        static void OnPresented(PaddlePreview preview)
        {
            if (!preview || !preview.pivot || !preview.pivot.parent)
                return;
            var studio = preview.pivot.parent;
            var data = preview.Offer != null ? Load(preview.Offer.id) : null;
            bool playable = data && preview.previewCamera && preview.CurrentModel;
            var type = playable ? PlayerFor(data.kind) : null;
            foreach (var other in studio.GetComponents<SkinReveal>())
                if (other.GetType() != type)
                    other.Stop();
            if (!playable)
                return;
            var reveal = (SkinReveal)studio.GetComponent(type);
            if (!reveal)
                reveal = (SkinReveal)studio.gameObject.AddComponent(type);
            reveal.Play(preview, data);
        }

        static void OnWithdrawn(PaddlePreview preview)
        {
            if (!preview || !preview.pivot || !preview.pivot.parent)
                return;
            foreach (var reveal in preview.pivot.parent.GetComponents<SkinReveal>())
                reveal.Stop();
        }

        /// <summary>Start (or restart) the reveal on the inspected paddle.</summary>
        public void Play(PaddlePreview target, SkinRevealData reveal)
        {
            if (running)
                End(false);
            preview = target;
            room = PaddlePreviewRoom.Ensure(transform);    // before the rig, so the room only dims the studio's own lights
            if (data != reveal || !root)
            {
                data = reveal;
                Build();
            }
            random = new System.Random(7);
            t = 0;
            firstFrame = true;
            var cam = preview.previewCamera;
            defaultPosition = cam.transform.localPosition;
            defaultRotation = cam.transform.localRotation;
            defaultFov = cam.fieldOfView;
            paddleRenderers = preview.CurrentModel.GetComponentsInChildren<Renderer>(true);
            pivotPosition = preview.pivot.localPosition;
            pivotScale = preview.pivot.localScale;
            paddleScale = 1;
            paddleLift = 0;
            paddleBack = 0;
            preview.Directed = true;
            preview.SkipRequested -= Skip;
            preview.SkipRequested += Skip;
            root.gameObject.SetActive(true);
            foreach (var ps in Systems())
            {
                ps.Clear(true);
                ps.Play(true);
            }
            System.Array.Clear(cuePlayed, 0, cuePlayed.Length);
            FindHud();
            running = true;
            // the reveal's own sound is heard alone: the background music pauses until the reveal ends
            MusicHold.Hold(this);
            BeginActor();
            Step(0);
        }

        /// <summary>Jump to the end: the plain room, the paddle in the player's hands.</summary>
        public void Skip()
        {
            if (running)
                End(true);
        }

        /// <summary>Stop at once (detail closed, another paddle chosen).</summary>
        public void Stop()
        {
            if (!running)
                return;
            End(true);
            SetHud(1);
        }

        void Update()
        {
            if (!running)
            {
                if (hud && uiAlpha < 1)
                    SetHud(Mathf.MoveTowards(uiAlpha, 1, UnityEngine.Time.unscaledDeltaTime / .4f));
                return;
            }
            if (t > .3f && SkipPressed())
            {
                End(true);
                return;
            }
            Advance(UnityEngine.Time.unscaledDeltaTime);
        }

        /// <summary>One frame of the running reveal after frameDelta seconds (unscaled); Update calls it, tests drive it directly.</summary>
        internal void Advance(float frameDelta)
        {
            if (!running)
                return;
            if (!preview || !preview.previewCamera || !preview.CurrentModel)
            {
                End(true);
                return;
            }
            // the first frame may carry the load of opening the view: start the clock after it
            float dt = firstFrame ? 0 : Mathf.Min(frameDelta, .1f);
            firstFrame = false;
            t += dt;
            if (t >= data.length)
            {
                End(false);
                return;
            }
            Step(dt);
        }

        void OnDestroy()
        {
            if (running)
                End(true);
            MusicHold.Release(this);
            foreach (var m in owned)
                Discard(m);
            foreach (var o in ownedObjects)
                Discard(o);
            if (root)
                Discard(root.gameObject);
        }

        protected static void Discard(Object o)
        {
            if (!o)
                return;
            if (Application.isPlaying)
                Destroy(o);
            else
                DestroyImmediate(o);
        }

        // ---- timeline -------------------------------------------------------------------------------------------------------------
        void Step(float dt)
        {
            for (int i = 0; i < v.Length; i++)
                v[i] = curves[i] != null ? curves[i].Evaluate(t) : 0;
            StepActor(dt);

            // paddle: turned toward the camera, swaying, then spinning like the preview; the face lights up
            float hand = HandBack(t);
            preview.pivot.localRotation = Quaternion.Euler(Mathf.Lerp(0, DefaultPitch, hand), -BlenderYaw(t) * Mathf.Rad2Deg, 0);
            preview.pivot.localScale = pivotScale * Mathf.Max(paddleScale, 1e-3f);
            preview.pivot.localPosition = pivotPosition + new Vector3(0, paddleLift, paddleBack) * scale;
            if (block == null)
                block = new MaterialPropertyBlock();
            block.SetVector(RevealId, new Vector4(revealSweep, revealBand, revealGlow, data.faceCentre));
            block.SetVector(FormId, new Vector4(formRadius, formEdge, 0, 0));
            PaddleBlock(block);
            foreach (var r in paddleRenderers)
                if (r)
                {
                    r.enabled = paddleVisible;
                    r.SetPropertyBlock(block);
                }

            // camera along the demo's path, with shake, blended back to the default view at the end
            var cam = preview.previewCamera.transform;
            var shake = ShakeAmount() * new Vector3(Mathf.Sin(t * 61), Mathf.Sin(t * 67 + 2), Mathf.Sin(t * 73 + 1));
            CameraAt(t, out var eye, out var look, out float lens);
            eye += shake;
            look += shake * .6f;
            var rotation = Quaternion.LookRotation((look - eye).normalized, Vector3.up);
            cam.localPosition = Vector3.Lerp(root.localPosition + eye * scale, defaultPosition, hand);
            cam.localRotation = Quaternion.Slerp(rotation, defaultRotation, hand);
            revealFovValue = RevealFov(preview.previewCamera.aspect, lens);
            preview.previewCamera.fieldOfView = Mathf.Lerp(revealFovValue, defaultFov, hand);

            // sound cues, at the effects volume
            float fx = SettingsRuntime.EffectsVolume;
            for (int i = 0; i < cueSources.Length; i++)
            {
                var cue = data.sounds[i];
                if (!cuePlayed[i] && t >= cue.time && cue.clip)
                {
                    cuePlayed[i] = true;
                    cueSources[i].Play();
                }
                float fade = cue.fadeTo > cue.fadeFrom ? 1 - Ease(cue.fadeFrom, cue.fadeTo, t) : 1;
                cueSources[i].volume = cue.volume * fx * fade;
            }

            // the HUD steps aside for the show and returns for the hand back
            SetHud(Mathf.Clamp01(1 - t / .35f) * (1 - hand) + hand);
            if (hint)
                hint.alpha = Mathf.Clamp01((t - .8f) / .4f) * (1 - hand) * (.55f + .2f * Mathf.Sin(t * 3));
        }

        void End(bool skipped)
        {
            running = false;
            MusicHold.Release(this);
            if (preview)
            {
                if (preview.pivot)
                {
                    preview.pivot.localPosition = pivotPosition;
                    preview.pivot.localScale = pivotScale;
                }
                preview.SkipRequested -= Skip;
                if (preview.previewCamera)
                    preview.previewCamera.fieldOfView = defaultFov;
                preview.Release(skipped ? -18 : -BlenderYaw(data.length) * Mathf.Rad2Deg, DefaultPitch);
            }
            foreach (var r in paddleRenderers)
                if (r)
                {
                    r.enabled = true;
                    r.SetPropertyBlock(null);
                }
            foreach (var ps in Systems())
                ps.Clear(true);
            foreach (var s in cueSources)
                if (s)
                    s.Stop();
            if (room)
                room.ResetLighting();
            EndActor();
            if (root)
                root.gameObject.SetActive(false);
            if (hint)
                hint.alpha = 0;
        }

        IEnumerable<ParticleSystem> Systems()
        {
            if (embers) yield return embers;
            if (sparks) yield return sparks;
            if (puffs) yield return puffs;
            if (smoke) yield return smoke;
        }

        // ---- shared pieces the actors drive ----------------------------------------------------------------------------------------
        /// <summary>Paddle turn of the demo (Blender sense, rad): toward the camera, a slow sway, then a spin as in the preview.</summary>
        protected virtual float BlenderYaw(float time)
        {
            float t6 = data.spinFrom, rate = 16 * Mathf.Deg2Rad;
            float spin = time < t6 + 1 ? rate * Mathf.Pow(Mathf.Max(0, time - t6), 2) / 2 : rate * (.5f + (time - t6 - 1));
            return data.restYaw + 1.6f * Mathf.Deg2Rad * Mathf.Sin(time * 1.3f) + spin;
        }

        /// <summary>Face normal and side of the paddle (stage axes) for the current turn.</summary>
        protected void PaddleAxes(out Vector3 normal, out Vector3 side)
        {
            float yaw = BlenderYaw(t);
            normal = new Vector3(Mathf.Sin(yaw), 0, -Mathf.Cos(yaw));
            side = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw));
        }

        protected Vector3 FaceCentre => new Vector3(0, data.paddleCentre - .206f + data.faceCentre, 0);

        float HandBack(float time) => Ease(data.length - data.handBack, data.length, time);

        /// <summary>Camera eye and target (stage m) and the focal length (mm) at a time: the baked camera curves and the 40 mm lens.</summary>
        protected virtual void CameraAt(float time, out Vector3 eye, out Vector3 look, out float lens)
        {
            eye = new Vector3(data.camera[0].Evaluate(time), data.camera[1].Evaluate(time), data.camera[2].Evaluate(time));
            look = new Vector3(data.camera[3].Evaluate(time), data.camera[4].Evaluate(time), data.camera[5].Evaluate(time));
            lens = 40;
        }

        /// <summary>Vertical field of view of the demo's lens on a 36 mm sensor (16:9 frame); narrow screens keep its width.</summary>
        public static float RevealFov(float aspect, float lens = 40)
        {
            float halfWidth = Mathf.Atan(18f / lens);
            float fov = 2 * Mathf.Atan(Mathf.Tan(halfWidth) / Mathf.Max(aspect, .1f)) * Mathf.Rad2Deg;
            float wide = 2 * Mathf.Atan(Mathf.Tan(halfWidth) / (16f / 9f)) * Mathf.Rad2Deg;
            return Mathf.Max(wide, fov);
        }

        /// <summary>Roar / scream rings: k (0..1) of each ring, from the mouth along dir.</summary>
        protected void SetShocks(bool visible, Vector3 mouth, Vector3 dir)
        {
            for (int i = 0; i < 3; i++)
            {
                float k = data.shockTimes.Length > i && t >= data.shockTimes[i] ? Mathf.Clamp01((t - data.shockTimes[i]) / .5f) : 0;
                bool on = visible && k > 0 && k < 1;
                shocks[i].gameObject.SetActive(on);
                if (!on)
                    continue;
                shocks[i].localPosition = mouth + dir * (.03f + .10f * k);
                shocks[i].localRotation = Quaternion.LookRotation(dir);
                shocks[i].localScale = Vector3.one * (.04f + (i == 0 ? .36f : i == 1 ? .28f : .21f) * (1 - Mathf.Pow(1 - k, 2.2f)));
                shockMaterials[i].SetVector(GlowId, new Vector4(Mathf.Pow(1 - k, 1.5f) * (i == 0 ? 1 : i == 1 ? .75f : .55f), 1, 0, 0));
            }
        }

        /// <summary>Flash and streak facing the camera at a stage point.</summary>
        protected void SetFlash(float strength, Vector3 at)
        {
            bool on = strength > .01f;
            flash.gameObject.SetActive(on);
            streak.gameObject.SetActive(on);
            if (!on)
                return;
            var rot = preview.previewCamera.transform.rotation;
            float grow = .6f + .6f * strength;
            flash.localPosition = streak.localPosition = at;
            flash.rotation = streak.rotation = rot;
            flash.localScale = new Vector3(.30f * grow, .30f * grow, 1);
            streak.localScale = new Vector3(1.0f * grow, .018f * grow, 1);
            flashMaterial.SetVector(GlowId, new Vector4(strength, 0, 0, 0));
            streakMaterial.SetVector(GlowId, new Vector4(strength, 0, 0, 0));
        }

        protected void SetFlashColours(Color flashColour, Color streakColour, Color shockColour)
        {
            flashMaterial.SetColor(ColorId, flashColour);
            streakMaterial.SetColor(ColorId, streakColour);
            foreach (var m in shockMaterials)
                m.SetColor(ColorId, shockColour);
        }

        protected void SetLight(Light light, Vector3 stage, Color color, float watts)
        {
            light.enabled = watts > .01f;
            if (!light.enabled)
                return;
            light.transform.localPosition = stage;
            light.color = color;
            // Blender watts to URP intensity at this stage scale: P / (4 pi^3) per square metre, times the scale squared
            light.intensity = watts * .00806f * scale * scale;
        }

        /// <summary>A wall of flame (unit cylinder or cone) under the root, with its own material.</summary>
        protected Renderer AddFlame(string name, Material template, bool cone, Vector3 at, out Material material)
        {
            material = Own(new Material(template));
            material.SetTexture(NoiseId, Noise());
            var go = Child(name);
            go.AddComponent<MeshFilter>().sharedMesh = cone ? coneMesh : cylinderMesh;
            go.transform.localPosition = at;
            return Quiet(go.AddComponent<MeshRenderer>(), material);
        }

        /// <summary>Size and animate a flame: radius and height (m), intensity, time; tongues about 7 cm wide.</summary>
        protected static void SetFlame(Renderer r, Material m, float radius, float height, float intensity, float time, float tilesAround = -1)
        {
            r.enabled = height > 1e-3f && intensity > .01f;
            if (!r.enabled)
                return;
            r.transform.localScale = new Vector3(radius, Mathf.Max(height, 1e-4f), radius);
            float around = tilesAround > 0 ? tilesAround : Mathf.Max(1, Mathf.Round(3.61f * Mathf.Max(1.2f, radius * 7.5f)));
            m.SetVector(FlameId, new Vector4(time, intensity, around, .86f));
        }

        protected void Spawn(ParticleSystem ps, Vector3 stage, Vector3 velocity, float life, float size)
        {
            if (!ps)
                return;
            var e = new ParticleSystem.EmitParams
            {
                position = root.TransformPoint(stage),
                velocity = root.TransformVector(velocity),
                startLifetime = life,
                startSize = size * scale * (ps == puffs || ps == smoke ? 3.5f : 1.2f),
                startColor = Color.white,
                applyShapeToPosition = false,
            };
            ps.Emit(e, 1);
        }

        protected GameObject Child(string name)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(root, false);
            return go;
        }

        protected Material Own(Material m)
        {
            owned.Add(m);
            return m;
        }

        /// <summary>An object made at run time (mesh, texture) that goes with this component.</summary>
        protected T Keep<T>(T o) where T : Object
        {
            ownedObjects.Add(o);
            return o;
        }

        protected static Renderer Quiet(Renderer r, Material m)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return r;
        }

        protected Light PointLight(string name)
        {
            var l = Child(name).AddComponent<Light>();
            l.type = LightType.Point;
            l.shadows = LightShadows.None;
            l.cullingMask = 1 << Layer;
            l.range = 8 * scale;
            l.renderMode = LightRenderMode.ForcePixel;
            l.enabled = false;
            return l;
        }

        /// <summary>The flight path for the GPU: four rows (position, forward, back, side) of half floats.</summary>
        protected Texture2D PathTexture()
        {
            int n = data.pathPosition.Length;
            var tex = new Texture2D(n, 4, TextureFormat.RGBAHalf, false, true) { name = "Reveal Path", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * 4];
            for (int i = 0; i < n; i++)
            {
                pixels[i] = (Vector4)data.pathPosition[i];
                pixels[n + i] = (Vector4)data.pathForward[i];
                pixels[2 * n + i] = (Vector4)data.pathBack[i];
                pixels[3 * n + i] = (Vector4)data.pathSide[i];
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Keep(tex);
        }

        // ---- helpers ---------------------------------------------------------------------------------------------------------------
        protected float Ch(int index) => v[index];

        protected static float Ease(float a, float b, float x)
        {
            float u = Mathf.Clamp01((x - a) / (b - a));
            return u * u * (3 - 2 * u);
        }

        protected static void Turn(ref float s, ref float u, float cs, float cu, float a)
        {
            float c = Mathf.Cos(a), sn = Mathf.Sin(a), ds = s - cs, du = u - cu;
            s = cs + ds * c + du * sn;
            u = cu - ds * sn + du * c;
        }

        protected float Rand() => (float)random.NextDouble();
        protected float Gauss() => Mathf.Sqrt(-2 * Mathf.Log(Mathf.Max(Rand(), 1e-6f))) * Mathf.Cos(6.2831853f * Rand());
        protected Vector3 RandDir()
        {
            var d = new Vector3(Gauss(), Gauss(), Gauss());
            return d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.up;
        }
        protected int Poisson(float lambda)
        {
            if (lambda <= 0)
                return 0;
            if (lambda > 30)
                return Mathf.Max(0, Mathf.RoundToInt(lambda + Mathf.Sqrt(lambda) * Gauss()));
            float l = Mathf.Exp(-lambda), p = 1;
            int k = 0;
            do
            {
                k++;
                p *= Rand();
            } while (p > l);
            return k - 1;
        }

        static bool SkipPressed()
        {
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                return true;
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                return true;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
                return true;
            var pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
        }

        void FindHud()
        {
            if (hud)
                return;
            var screen = FindAnyObjectByType<ShopScreen>();
            if (!screen || !screen.safeArea)
                return;
            hud = screen.safeArea.GetComponent<CanvasGroup>();
            if (!hud)
                hud = screen.safeArea.gameObject.AddComponent<CanvasGroup>();
            var parentCanvas = screen.safeArea.GetComponentInParent<Canvas>();
            var canvas = parentCanvas ? parentCanvas.rootCanvas : null;
            if (!canvas || !screen.status)
                return;
            var existing = canvas.transform.Find("Reveal Skip Hint");
            if (existing)
            {
                hint = existing.GetComponent<TMP_Text>();
                return;
            }
            var go = new GameObject("Reveal Skip Hint", typeof(RectTransform));
            go.layer = canvas.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(0, 28);
            rect.sizeDelta = new Vector2(600, 40);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = screen.status.font;
            text.fontSize = 18;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1, .93f, .82f);
            text.text = "Chạm để bỏ qua";
            text.raycastTarget = false;
            text.alpha = 0;
            hint = text;
        }

        void SetHud(float alpha)
        {
            uiAlpha = alpha;
            if (!hud)
                return;
            hud.alpha = alpha;
            bool interactive = alpha > .99f;
            hud.interactable = interactive;
            hud.blocksRaycasts = interactive;
        }

        // ---- rig ---------------------------------------------------------------------------------------------------------------------
        static Mesh quadMesh, cylinderMesh, coneMesh;
        /// <summary>A quad of vertices -1..1 facing -z (glows).</summary>
        protected static Mesh QuadMesh => quadMesh;

        void Build()
        {
            if (root)
                Discard(root.gameObject);
            scale = PaddlePreviewRoom.PaddleScale;
            var names = ChannelNames;
            curves = new AnimationCurve[names.Length];
            v = new float[names.Length];
            for (int i = 0; i < names.Length; i++)
                curves[i] = data.Curve(names[i]);
            root = new GameObject("Skin Reveal (" + data.skinId + ")").transform;
            root.gameObject.layer = Layer;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0, -data.paddleCentre * scale, 0);
            root.localScale = Vector3.one * scale;
            if (!quadMesh)
                quadMesh = Quad();
            if (!cylinderMesh)
                cylinderMesh = Cylinder(false);
            if (!coneMesh)
                coneMesh = Cylinder(true);

            float lift = 9.81f / scale;
            embers = Particles("Embers", data.ember, 1500, -1.2f / lift, 1.7f, true, EmberColors, new AnimationCurve(new Keyframe(0, 1), new Keyframe(.6f, .78f), new Keyframe(1, 0)), false);
            sparks = Particles("Sparks", data.spark, 500, 3.2f / lift, 1.0f, false, EmberColors, new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .2f)), false);
            var grow = new AnimationCurve(new Keyframe(0, .26f), new Keyframe(.25f, .63f), new Keyframe(.5f, .78f), new Keyframe(1, 1));
            puffs = Particles("Puffs", data.puff, 160, -.7f / lift, 2.8f, true, PuffColors, grow, true);
            if (data.smoke)
                smoke = Particles("Smoke", data.smoke, 220, -.7f / lift, 2.8f, true, SmokeColors(), grow, true);

            for (int i = 0; i < 3; i++)
                shocks[i] = Glow("Shock " + i, data.ring, out shockMaterials[i]);
            flash = Glow("Flash", data.glow, out flashMaterial);
            streak = Glow("Streak", data.glow, out streakMaterial);
            SetFlashColours(new Color(1, .80f, .55f), new Color(1, .55f, .25f), new Color(1, .45f, .10f));

            foreach (var old in cueSources)
                Discard(old);
            var sources = new List<AudioSource>();
            foreach (var cue in data.sounds)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.clip = cue.clip;
                s.playOnAwake = false;
                s.loop = false;
                s.spatialBlend = 0;
                s.dopplerLevel = 0;
                s.priority = 40;
                sources.Add(s);
                ownedObjects.Add(s);
            }
            cueSources = sources.ToArray();
            cuePlayed = new bool[cueSources.Length];
            BuildActor();
            root.gameObject.SetActive(false);
        }

        Transform Glow(string name, Material template, out Material material)
        {
            material = Own(new Material(template));
            var go = Child(name);
            go.AddComponent<MeshFilter>().sharedMesh = quadMesh;
            Quiet(go.AddComponent<MeshRenderer>(), material);
            go.SetActive(false);
            return go.transform;
        }

        ParticleSystem Particles(string name, Material material, int max, float gravity, float drag, bool turbulent, Gradient color, AnimationCurve size, bool ball)
        {
            var go = Child(name);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.startSpeed = 0;
            main.startLifetime = 1;
            main.maxParticles = max;
            main.gravityModifier = gravity;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(color);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1, size);
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 1e4f;
            limit.drag = drag;
            limit.multiplyDragByParticleSize = false;
            limit.multiplyDragByParticleVelocity = false;
            if (turbulent)
            {
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = .25f * scale;
                noise.frequency = .35f;
                noise.scrollSpeed = .4f;
                noise.damping = false;
                noise.quality = ParticleSystemNoiseQuality.Low;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ball ? ParticleSystemRenderMode.Billboard : ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2.5f;
            r.velocityScale = 2.2f / 60;
            r.sortMode = ball ? ParticleSystemSortMode.Distance : ParticleSystemSortMode.None;
            r.maxParticleSize = 1;
            Quiet(r, material);
            return ps;
        }

        static Gradient SmokeColors()
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(.004f, .008f, .03f), 0), new GradientColorKey(new Color(.004f, .008f, .03f), 1) },
                new[] { new GradientAlphaKey(.6f, 0), new GradientAlphaKey(.36f, .35f), new GradientAlphaKey(.13f, .7f), new GradientAlphaKey(0, 1) });
            return g;
        }

        static Mesh Quad()
        {
            var m = new Mesh { name = "Reveal Quad" };
            m.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0), new Vector3(1, -1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.bounds = new Bounds(Vector3.zero, new Vector3(2, 2, .1f));
            return m;
        }

        /// <summary>Open unit cylinder (radius 1, height 1); the cone version narrows to 30 % at the top (a column of fire).</summary>
        static Mesh Cylinder(bool cone)
        {
            const int seg = 64;
            var vs = new Vector3[seg * 2];
            var tris = new int[seg * 6];
            for (int i = 0; i < seg; i++)
            {
                float a = 2 * Mathf.PI * i / seg;
                vs[i] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                vs[seg + i] = new Vector3(Mathf.Cos(a) * (cone ? .3f : 1), 1, Mathf.Sin(a) * (cone ? .3f : 1));
                int j = (i + 1) % seg;
                tris[i * 6] = i;
                tris[i * 6 + 1] = seg + i;
                tris[i * 6 + 2] = seg + j;
                tris[i * 6 + 3] = i;
                tris[i * 6 + 4] = seg + j;
                tris[i * 6 + 5] = j;
            }
            var m = new Mesh { name = cone ? "Reveal Cone" : "Reveal Cylinder", vertices = vs, triangles = tris };
            m.bounds = new Bounds(new Vector3(0, .5f, 0), new Vector3(2, 1, 2));
            return m;
        }

        /// <summary>Tileable fractal noise (128 x 128, one channel) for flames and fire, made once in memory instead of shipping a texture.</summary>
        protected static Texture2D Noise()
        {
            if (noiseTexture)
                return noiseTexture;
            const int size = 128;
            var lattice = new float[3][];
            var seed = new System.Random(23);
            for (int o = 0; o < 3; o++)
            {
                int cells = 4 << o;
                lattice[o] = new float[cells * cells];
                for (int i = 0; i < lattice[o].Length; i++)
                    lattice[o][i] = (float)seed.NextDouble();
            }
            var bytes = new byte[size * size];
            float min = 1, max = 0;
            var values = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sum = 0, amp = 1, norm = 0;
                    for (int o = 0; o < 3; o++)
                    {
                        int cells = 4 << o;
                        float fx = x * cells / (float)size, fy = y * cells / (float)size;
                        int x0 = (int)fx, y0 = (int)fy;
                        float tx = fx - x0, ty = fy - y0;
                        tx = tx * tx * (3 - 2 * tx);
                        ty = ty * ty * (3 - 2 * ty);
                        float L(int i, int j) => lattice[o][(j % cells) * cells + i % cells];
                        float n = Mathf.Lerp(Mathf.Lerp(L(x0, y0), L(x0 + 1, y0), tx), Mathf.Lerp(L(x0, y0 + 1), L(x0 + 1, y0 + 1), tx), ty);
                        sum += n * amp;
                        norm += amp;
                        amp *= .55f;
                    }
                    float value = sum / norm;
                    values[y * size + x] = value;
                    min = Mathf.Min(min, value);
                    max = Mathf.Max(max, value);
                }
            for (int i = 0; i < values.Length; i++)
                bytes[i] = (byte)Mathf.RoundToInt(Mathf.Lerp(.2f, .8f, (values[i] - min) / Mathf.Max(max - min, 1e-4f)) * 255);
            noiseTexture = new Texture2D(size, size, TextureFormat.R8, false, true) { name = "Reveal Flame Noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            noiseTexture.SetPixelData(bytes, 0);
            noiseTexture.Apply(false, true);
            return noiseTexture;
        }

        /// <summary>Timeline channels the runtime of a kind reads from <see cref="SkinRevealData.channels"/>.</summary>
        public static string[] ChannelsOf(RevealKind kind) =>
            kind == RevealKind.BluePhoenix ? BluePhoenixReveal.Channels : kind == RevealKind.Sakura ? SakuraReveal.Channels : kind == RevealKind.K18 ? K18Reveal.Channels
                : DragonRubyReveal.Channels;
    }
}
