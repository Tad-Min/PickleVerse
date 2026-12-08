// Mục đích tệp: màn trình diễn Blue Phoenix khi mở xem vợt (trứng nứt vỡ, phượng hoàng bay ra, hét, nhập vợt, lửa xanh đen bùng rồi tắt).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using PickleVerse.Shop;
using UnityEngine;

namespace PickleVerse.VFX
{
    /// <summary>
    /// "Lam Phượng Phá Noãn": in the dark room a blue-black egg beats, rocks and cracks along its shards, bursts into blue-black fire;
    /// the blue phoenix flies out, screams at the camera, loops and dives into the paddle, which forms out of blue fire just in time;
    /// a ring of blue-black fire flares around the paddle and dies. Actors on top of <see cref="SkinReveal"/>. The egg is made in code
    /// (no asset) and the phoenix reuses the in-game spirit mesh and feather atlas.
    /// </summary>
    public sealed class BluePhoenixReveal : SkinReveal
    {
        const int Rings = 48, Segments = 72, Seeds = 34;
        static readonly int WingId = Shader.PropertyToID("_Wing"), PoseId = Shader.PropertyToID("_Pose"), EntryId = Shader.PropertyToID("_Entry"),
            CrackId = Shader.PropertyToID("_Crack"), StateId = Shader.PropertyToID("_State"), OriginId = Shader.PropertyToID("_Origin"),
            SeedsId = Shader.PropertyToID("_Seeds"), ShardCId = Shader.PropertyToID("_ShardC"), ShardVId = Shader.PropertyToID("_ShardV"),
            ShardWId = Shader.PropertyToID("_ShardW"), SeedCountId = Shader.PropertyToID("_SeedCount");
        static readonly Color Blue = new Color(.25f, .55f, 1), FireBlue = new Color(.20f, .48f, 1);

        enum C { Room, CrackR, CrackW, CrackI, Inside, ColH, ColI, Grow, Open, Flap, Dihedral, HeadUp, Beak, Heat, RingR, RingH, RingI, WaveR, WaveA, WarmA,
                 FormR, SweepR, Band, Glow, FlashA, FlashB, LCol, LPhx, LFlash, LRing, LFace, ShakeB, ShakeS, ShakeF }
        /// <summary>Timeline channels read from the data, in the order of <see cref="C"/>.</summary>
        public static readonly string[] Channels = { "room", "crack_r", "crack_w", "crack_i", "inside", "col_h", "col_i", "grow", "open", "flap", "dihedral",
            "head_up", "beak", "heat", "ring_r", "ring_h", "ring_i", "wave_r", "wave_a", "warm_a", "form_r", "sweep_r", "band", "glow", "flash_a", "flash_b",
            "l_col", "l_phx", "l_flash", "l_ring", "l_face", "shake_b", "shake_s", "shake_f" };
        protected override string[] ChannelNames => Channels;

        Transform egg;
        Renderer eggRenderer, phoenixRenderer;
        Material eggMaterial, phoenixMaterial;
        Vector3 eggCentre;
        readonly Renderer[] flames = new Renderer[5];
        readonly Material[] flameMaterials = new Material[5];
        Light eggLight, fireLight, phoenixLight, flashLight;
        float heart;

        float V(C c) => Ch((int)c);
        float Burst => data.burstTime;
        float Scream => data.roarTime;
        float FireRing => data.manifestTime;
        Vector3 EggMid => data.floorPoint + new Vector3(0, data.eggHeight * .5f, 0);
        static readonly Vector3 KeyPool = new Vector3(-.05f, .45f, .05f);

        protected override void BuildActor()
        {
            // the egg: made here, cracks and shards on the GPU
            var mesh = EggMesh(data.eggHeight, data.eggRadius, out var seeds, out var centres, out var velocities, out var spins, out var origin);
            eggMaterial = Own(new Material(data.egg));
            eggMaterial.SetTexture(NoiseId, Noise());
            eggMaterial.SetVectorArray(SeedsId, seeds);
            eggMaterial.SetVectorArray(ShardCId, centres);
            eggMaterial.SetVectorArray(ShardVId, velocities);
            eggMaterial.SetVectorArray(ShardWId, spins);
            eggMaterial.SetFloat(SeedCountId, Seeds);
            eggMaterial.SetVector(OriginId, origin);
            var go = Child("Egg");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            eggRenderer = Quiet(go.AddComponent<MeshRenderer>(), eggMaterial);
            eggRenderer.localBounds = new Bounds(new Vector3(0, 1, 0), new Vector3(4, 2.2f, 4));     // shards fly a metre or so
            egg = go.transform;
            Keep(mesh);

            // the phoenix: the in-game spirit, flying the baked path on the GPU
            phoenixMaterial = Own(new Material(data.spirit));
            phoenixMaterial.SetTexture(PathTexId, PathTexture());
            phoenixMaterial.SetTexture(NoiseId, Noise());
            phoenixMaterial.SetVector(PathInfoId, new Vector4(data.pathStep, data.pathPosition.Length, 0, 0));
            phoenixMaterial.SetVector(EntryId, data.entryPoint);
            var bird = Child("Phoenix");
            bird.AddComponent<MeshFilter>().sharedMesh = data.spiritMesh;
            phoenixRenderer = Quiet(bird.AddComponent<MeshRenderer>(), phoenixMaterial);
            phoenixRenderer.localBounds = new Bounds(new Vector3(0, PaddlePreviewRoom.Height / 2, 0),
                new Vector3(2 * PaddlePreviewRoom.HalfSize, PaddlePreviewRoom.Height, 2 * PaddlePreviewRoom.HalfSize));

            // blue fire edged with black: the column at the egg, the ring around the paddle
            flames[0] = AddFlame("Fire Column", data.flame, true, data.floorPoint, out flameMaterials[0]);
            flames[1] = AddFlame("Fire Column Black", data.blackFlame, true, data.floorPoint, out flameMaterials[1]);
            var ringAt = new Vector3(0, 0, -.02f);
            flames[2] = AddFlame("Fire Ring 0", data.flame, false, ringAt, out flameMaterials[2]);
            flames[3] = AddFlame("Fire Ring 1", data.flame, false, ringAt, out flameMaterials[3]);
            flames[4] = AddFlame("Fire Ring Black", data.blackFlame, false, ringAt, out flameMaterials[4]);
            eggLight = PointLight("Egg Light");
            fireLight = PointLight("Fire Light");
            phoenixLight = PointLight("Phoenix Light");
            flashLight = PointLight("Flash Light");
            SetFlashColours(new Color(.65f, .85f, 1), new Color(.35f, .65f, 1), new Color(.30f, .62f, 1));
        }

        protected override void EndActor()
        {
            if (egg)
            {
                egg.localPosition = data.floorPoint;
                egg.localRotation = Quaternion.identity;
                egg.localScale = Vector3.one;
            }
        }

        protected override float ShakeAmount() => V(C.ShakeB) * .008f + V(C.ShakeS) * .010f + V(C.ShakeF) * .008f + .004f * heart;

        protected override void StepActor(float dt)
        {
            float glowPulse = .82f + .18f * Mathf.Sin(t * 5.2f), facePulse = .8f + .2f * Mathf.Sin(t * 5.2f);
            PaddleAxes(out var nrm, out var side);
            float tau = t - Burst;
            heart = 0;
            if (t < Burst)
                foreach (var b in data.beats)
                    heart += b.y * Mathf.Exp(-Mathf.Pow((t - b.x) / .07f, 2));
            float vein = t < Burst ? .03f + heart + .15f * Ease(1.3f, 2.9f, t) : 0;
            float lEgg = t < Burst + .05f ? 6 + 40 * heart + 1.6f * V(C.CrackI) : 0;

            // the egg: rocks after each heartbeat, beats, cracks; after the burst its shards fly
            eggRenderer.enabled = tau < 1.8f;
            if (tau < 0)
                Rock();
            else
            {
                egg.localPosition = data.floorPoint;
                egg.localRotation = Quaternion.identity;
                egg.localScale = Vector3.one;
            }
            eggMaterial.SetVector(CrackId, new Vector4(V(C.CrackW), V(C.CrackR), V(C.CrackI), vein));
            eggMaterial.SetVector(StateId, new Vector4(V(C.Inside), 0, tau, 0));

            // the phoenix
            float lh = data.head.Evaluate(t), grow = V(C.Grow), k = data.spiritScale * grow;
            bool visible = t > Burst - .02f && lh < data.entryArc + data.bodyLength * grow + .05f;
            phoenixRenderer.enabled = visible;
            phoenixMaterial.SetVector(HeadId, new Vector4(lh, data.entryArc, data.bodyLength, k));
            phoenixMaterial.SetVector(WingId, new Vector4(V(C.Open), V(C.Flap), V(C.Dihedral), t));
            phoenixMaterial.SetVector(PoseId, new Vector4(V(C.HeadUp), V(C.Beak), V(C.Heat), 0));
            Vector3 beak = Bird(0, 0, .015f, lh, k), neck = data.PathPoint(lh - .1f, out _, out _, out _);

            // fire: blue with black tongues; the column where the egg burst, the ring that flares around the paddle
            float colH = V(C.ColH), colI = V(C.ColI);
            SetFlame(flames[0], flameMaterials[0], .16f, colH, colI, t * 1.6f, 4);
            SetFlame(flames[1], flameMaterials[1], .184f, colH * 1.12f, colI, t * 1.6f + 3, 4);
            float ringR = V(C.RingR), ringH = V(C.RingH), ringI = V(C.RingI);
            SetFlame(flames[2], flameMaterials[2], ringR, ringH, ringI, t);
            SetFlame(flames[3], flameMaterials[3], ringR * .82f, ringH * .7f, ringI, t + 7);
            SetFlame(flames[4], flameMaterials[4], ringR * 1.1f, ringH * 1.15f, ringI, t + 14);

            if (dt > 0)
                Emit(dt, lh, k, visible, beak, neck, nrm, side, ringR, ringI, colI);
            SetShocks(visible, beak, (beak - neck).normalized);
            float flashA = V(C.FlashA), flashB = V(C.FlashB);
            SetFlash(Mathf.Max(flashA, flashB), flashA > flashB ? EggMid + new Vector3(.05f, .05f, -.12f) : data.entryPoint + nrm * .03f);

            // the dark room, lit by the egg, the fire, the phoenix and the flash
            bool early = t < FireRing - .3f;
            // the demo's dark (3 %) is the room lights off: the walls stay black, only the key and the fire light the stage
            room.SetLighting(Mathf.InverseLerp(.03f, 1, V(C.Room)));
            room.SetWave(new Vector4(V(C.WaveR), V(C.WaveA), early ? .16f + .5f * Ease(Burst, Burst + .8f, t) : ringR, V(C.WarmA)));
            room.SetFireLook(new Color(.10f, .38f, 1), early ? new Vector2(data.floorPoint.x, data.floorPoint.z) : new Vector2(0, -.02f));
            float lCol = V(C.LCol), lRing = V(C.LRing), lPhx = visible ? V(C.LPhx) : 0;
            float lFlash = V(C.LFlash), lFace = V(C.LFace) * facePulse;
            var colPos = data.floorPoint + new Vector3(.05f, .35f, -.12f);
            var ringPos = new Vector3(0, .45f, -.25f);
            var firePos = lRing > lCol ? ringPos : colPos;
            var birdPos = data.PathPoint(lh - .3f, out _, out var back, out _) + back * .25f;
            SetLight(eggLight, EggMid, Blue, lEgg);
            SetLight(fireLight, firePos, FireBlue, lCol + lRing);
            SetLight(phoenixLight, birdPos, Blue, lPhx);
            SetLight(flashLight, data.entryPoint + nrm * .5f, new Color(.4f, .7f, 1), lFlash + lFace);
            room.SetFill(new Color(.25f, .55f, 1) * (.05f * Mathf.Clamp01((lCol + lRing + lPhx) / 40) * (1 - V(C.Room))));
            // the room has no shadows: until the burst the shell holds the egg's light in, only a faint glow leaks through the cracks
            room.SetFire(0, EggMid, Blue, tau < 0 ? .2f * heart + .006f * V(C.CrackI) : lEgg);
            room.SetFire(1, firePos, FireBlue, lCol + lRing);
            room.SetFire(2, birdPos, Blue, lPhx);
            // the demo's key spotlight leaves a soft pool on the dark floor around the egg until the fire takes over; then the flash
            if (lFlash + lFace > .01f)
                room.SetFire(3, data.entryPoint + nrm * .5f, new Color(.55f, .80f, 1), lFlash + lFace);
            else
                room.SetFire(3, KeyPool, new Color(.90f, .95f, 1), 2.2f * (1 - Ease(Burst, Burst + .6f, t)) * (1 - V(C.Room)));

            // the paddle appears only when the phoenix dives: it forms out of blue fire from the face centre
            float formed = V(C.FormR);
            paddleVisible = formed > 0;
            formRadius = formed < .46f ? formed : 10;
            formEdge = formed < .46f ? 30 : 0;
            revealSweep = V(C.SweepR);
            revealBand = V(C.Band);
            revealGlow = V(C.Glow) * glowPulse;
        }

        /// <summary>The egg rocks about its bottom edge after each heartbeat and swells a little with it (the demo's wobble).</summary>
        void Rock()
        {
            var axis = Vector3.zero;
            for (int i = 0; i < data.beats.Length; i++)
            {
                var b = data.beats[i];
                if (t <= b.x)
                    continue;
                float x = t - b.x;
                float w = b.y * (4 + 8 * b.y) * Mathf.Deg2Rad * Mathf.Exp(-x / .16f) * Mathf.Sin(2 * Mathf.PI * x / .2f);
                axis += new Vector3(Mathf.Cos(1.9f * i + .4f), 0, Mathf.Sin(1.9f * i + .4f)) * w;
            }
            float angle = axis.magnitude;
            var dir = angle > 1e-6f ? axis / angle : Vector3.right;
            // Blender turns right-handed about its axis; the same turn in Unity's axes goes the other way
            var rot = Quaternion.AngleAxis(-angle * Mathf.Rad2Deg, dir);
            var pivot = new Vector3(-dir.z, 0, dir.x) * data.eggRadius * .55f;
            egg.localRotation = rot;
            egg.localPosition = data.floorPoint + pivot - rot * pivot;
            egg.localScale = new Vector3(1 + .018f * heart, 1 + .012f * heart, 1 + .018f * heart);
        }

        /// <summary>A point of the phoenix in stage metres (spine coordinates, same pose as the shader without the wing beat).</summary>
        Vector3 Bird(float s0, float y, float z, float lh, float k)
        {
            float s = s0;
            Turn(ref s, ref z, .17f, .02f, Ease(.17f, .05f, s0) * V(C.HeadUp));
            s *= k;
            y *= k;
            z *= k;
            float anchor = .2f * k, bodyEnd = .34f * k;
            var pA = data.PathPoint(lh - anchor, out var fA, out var dA, out var bA);
            pA += fA * (anchor - s) + dA * z + bA * y;
            var pS = data.PathPoint(lh - s, out _, out var dS, out var bS) + dS * z + bS * y;
            var p = Vector3.Lerp(pA, pS, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(bodyEnd - .06f * k, bodyEnd + .24f * k, s)));
            return data.entryPoint + (p - data.entryPoint) * Ease(data.entryArc, data.entryArc - .07f, lh - s);
        }

        /// <summary>A point on the wings (beating) or the tail, for the embers and smoke they shed.</summary>
        Vector3 Feather(float lh, float k)
        {
            if (Rand() < .6f)
            {
                float span = .15f + .55f * Rand(), sideSign = Rand() < .5f ? -1 : 1, open = V(C.Open);
                float from = span - .045f, r = from * Mathf.Lerp(.22f, 1, open);
                float beat = Mathf.Sin(t * 11.5f - from * 2.6f + 1.2f);
                float ang = (V(C.Dihedral) + V(C.Flap) * beat * (.55f + .45f * Mathf.Clamp01(from / .735f)) * open) * Mathf.Deg2Rad - 55 * Mathf.Deg2Rad * (1 - open);
                return Bird(.12f + .3f * Rand(), sideSign * (.045f + r * Mathf.Cos(ang)), .03f + r * Mathf.Sin(ang), lh, k);
            }
            float s = .4f + 1.2f * Rand();
            return Bird(s, (Rand() - .5f) * .6f * s / 1.6f, 0, lh, k);
        }

        void Emit(float dt, float lh, float k, bool visible, Vector3 beak, Vector3 neck, Vector3 nrm, Vector3 side, float ringR, float ringI, float colI)
        {
            float rate = dt * 60;
            var up = Vector3.up;
            var eggAt = data.floorPoint;
            float tau = t - Burst;
            if (t > 2.2f && tau < 0)                                           // light leaking from the cracks
            {
                int m = Poisson((3 + 5 * heart) * rate);
                for (int i = 0; i < m; i++)
                {
                    float a = Rand() * 6.2831853f;
                    var p = eggAt + new Vector3(data.eggRadius * .9f * Mathf.Cos(a), .08f + .2f * Rand(), data.eggRadius * .9f * Mathf.Sin(a));
                    Spawn(embers, p, RandDir() * .12f + up * .25f, .4f + .4f * Rand(), .0012f + .001f * Rand());
                }
            }
            if (tau > 0 && tau < .16f)                                         // the burst
            {
                int m = Poisson(60 * rate);
                for (int i = 0; i < m; i++)
                    Spawn(embers, EggMid + RandDir() * .05f, RandDir() * 1.4f + up * 1.6f * Rand(), .5f + .8f * Rand(), .0018f + .002f * Rand());
                m = Poisson(6 * rate);
                for (int i = 0; i < m; i++)
                    Spawn(puffs, EggMid + RandDir() * .04f, RandDir() * .5f + up, .6f + .5f * Rand(), .025f + .02f * Rand());
            }
            if (tau > 0 && tau < 1.5f)                                         // the column of blue-black fire
            {
                int m = Poisson(10 * colI * rate);
                for (int i = 0; i < m; i++)
                {
                    float a = Rand() * 6.2831853f;
                    Spawn(embers, eggAt + new Vector3(.1f * Mathf.Cos(a), .02f, .1f * Mathf.Sin(a)), RandDir() * .15f + up * 1.2f, .5f + .6f * Rand(), .0016f + .0016f * Rand());
                }
                m = Poisson(1.4f * colI * rate);
                for (int i = 0; i < m; i++)
                    Spawn(puffs, eggAt + new Vector3(Gauss() * .04f, .15f, Gauss() * .04f), RandDir() * .2f + up * .9f, .7f + .5f * Rand(), .022f + .015f * Rand());
            }
            if (visible)                                                       // embers, black smoke and blue fire shed by the feathers
            {
                int m = Poisson(6 * rate);
                for (int i = 0; i < m; i++)
                    Spawn(embers, Feather(lh, k), RandDir() * .12f + up * .15f, .45f + .6f * Rand(), .0014f + .0014f * Rand());
                m = Poisson(2.2f * rate);
                for (int i = 0; i < m; i++)
                    Spawn(smoke, Feather(lh, k), RandDir() * .08f + up * .12f, .45f + .4f * Rand(), .012f + .010f * Rand());
                m = Poisson(.6f * rate);
                for (int i = 0; i < m; i++)
                    Spawn(puffs, Feather(lh, k), RandDir() * .08f + up * .15f, .35f + .3f * Rand(), .010f + .008f * Rand());
                if (t > Scream + .12f && t < Scream + .8f)                    // the scream: blue fire from the beak
                {
                    var d = ((beak - neck).normalized + up * .9f).normalized;
                    int m2 = Poisson(.5f * rate);
                    for (int i = 0; i < m2; i++)
                        Spawn(puffs, beak + d * .02f, d * (1.2f + .7f * Rand()) + RandDir() * .3f, .3f + .3f * Rand(), .016f + .012f * Rand());
                    m2 = Poisson(3 * rate);
                    for (int i = 0; i < m2; i++)
                        Spawn(embers, beak, d * (1.8f + 1.4f * Rand()) + RandDir() * .5f, .4f + .5f * Rand(), .002f + .0015f * Rand());
                }
            }
            if (t > data.entryTime - .02f && t < data.entryTime + .09f)        // sparks where the phoenix enters
            {
                int m = Poisson(70 * rate);
                for (int i = 0; i < m; i++)
                {
                    float a = Rand() * 6.2831853f;
                    var dir = side * Mathf.Cos(a) + up * Mathf.Sin(a) + nrm * (.2f + .6f * Rand());
                    Spawn(sparks, data.entryPoint + nrm * .015f, dir * (1.4f + 2.2f * Rand()), .3f + .5f * Rand(), .0012f + .001f * Rand());
                }
            }
            if (t > FireRing && t < FireRing + 1.6f)                           // the big ring of fire around the paddle
            {
                int m = Poisson(30 * ringI * rate);
                for (int i = 0; i < m; i++)
                {
                    float a = Rand() * 6.2831853f, r = ringR * (.9f + .15f * Rand());
                    Spawn(embers, new Vector3(r * Mathf.Cos(a), .02f, r * Mathf.Sin(a) - .02f), RandDir() * .15f + up * (.6f + .8f * Rand()), .6f + .8f * Rand(), .002f + .002f * Rand());
                }
                m = Poisson(1.4f * ringI * rate);
                for (int i = 0; i < m; i++)
                {
                    float a = Rand() * 6.2831853f;
                    Spawn(puffs, new Vector3(ringR * Mathf.Cos(a), .25f, ringR * Mathf.Sin(a) - .02f), RandDir() * .2f + up * .8f, .8f + .6f * Rand(), .022f + .016f * Rand());
                }
            }
            if (t > data.entryTime + .1f)                                      // the paddle smoulders
            {
                int m = Poisson(1.6f * rate);
                for (int i = 0; i < m; i++)
                    Spawn(embers, FaceCentre + side * (Rand() * .16f - .08f) + up * (Rand() * .2f - .1f) + nrm * .012f, RandDir() * .05f + up * .15f, .9f + .8f * Rand(), .0012f + .001f * Rand());
            }
        }

        /// <summary>
        /// The egg (metres, y up, bottom at 0): a lathe of the demo's profile, split into shards (Voronoi of seeds on the shell, smaller
        /// near the top), with the flight of each shard for the burst. Same random seed every time, so every reveal looks the same.
        /// </summary>
        public static Mesh EggMesh(float height, float radius, out Vector4[] seeds, out Vector4[] centres, out Vector4[] velocities, out Vector4[] spins, out Vector3 origin)
        {
            var rnd = new System.Random(11);
            float R() => (float)rnd.NextDouble();
            var y = new float[Rings + 1];
            var r = new float[Rings + 1];
            for (int i = 0; i <= Rings; i++)
            {
                float u = i / (float)Rings;
                y[i] = height * (1 - Mathf.Cos(Mathf.PI * u)) / 2;
                float zn = 2 * y[i] / height - 1;
                r[i] = radius * Mathf.Sqrt(Mathf.Max(0, 1 - zn * zn)) * (1 - .14f * zn);
            }
            Vector3 At(int i, float a) => new Vector3(r[i] * Mathf.Cos(a), y[i], r[i] * Mathf.Sin(a));
            int count = (Rings + 1) * Segments;
            var grid = new Vector3[count];
            var normals = new Vector3[count];
            for (int i = 0; i <= Rings; i++)
            {
                int i0 = Mathf.Max(i - 1, 0), i1 = Mathf.Min(i + 1, Rings);
                float dr = r[i1] - r[i0], dy = y[i1] - y[i0];
                for (int j = 0; j < Segments; j++)
                {
                    float a = 2 * Mathf.PI * j / Segments;
                    grid[i * Segments + j] = At(i, a);
                    normals[i * Segments + j] = new Vector3(dy * Mathf.Cos(a), -dr, dy * Mathf.Sin(a)).normalized;
                }
            }
            seeds = new Vector4[40];
            for (int k = 0; k < Seeds; k++)
            {
                float u = k < 16 ? .05f + .60f * R() : .60f + .37f * R();
                seeds[k] = At(Mathf.Clamp(Mathf.RoundToInt(u * Rings), 0, Rings), 2 * Mathf.PI * R());
            }
            var dir = new Vector3(.6f, 0, -1).normalized;                           // the side that faces the camera
            int ring = Mathf.RoundToInt(.66f * Rings);
            origin = new Vector3(r[ring] * dir.x, y[ring], r[ring] * dir.z);

            var verts = new System.Collections.Generic.List<Vector3>();
            var norms = new System.Collections.Generic.List<Vector3>();
            var shardOf = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();
            var map = new System.Collections.Generic.Dictionary<int, int>();
            var sum = new Vector3[Seeds];
            var n = new int[Seeds];
            int Vertex(int g, int shard)
            {
                int key = g * 64 + shard;
                if (map.TryGetValue(key, out var index))
                    return index;
                index = verts.Count;
                map[key] = index;
                verts.Add(grid[g]);
                norms.Add(normals[g]);
                shardOf.Add(new Vector2(shard, 0));
                sum[shard] += grid[g];
                n[shard]++;
                return index;
            }
            for (int i = 0; i < Rings; i++)
                for (int j = 0; j < Segments; j++)
                {
                    int a = i * Segments + j, b = i * Segments + (j + 1) % Segments, c = (i + 1) * Segments + (j + 1) % Segments, d = (i + 1) * Segments + j;
                    var centre = (grid[a] + grid[b] + grid[c] + grid[d]) * .25f;
                    int shard = 0;
                    float best = float.MaxValue;
                    for (int k = 0; k < Seeds; k++)
                    {
                        float dist = ((Vector3)seeds[k] - centre).sqrMagnitude;
                        if (dist < best)
                        {
                            best = dist;
                            shard = k;
                        }
                    }
                    int va = Vertex(a, shard), vb = Vertex(b, shard), vc = Vertex(c, shard), vd = Vertex(d, shard);
                    tris.Add(va); tris.Add(vd); tris.Add(vc);            // clockwise seen from outside
                    tris.Add(va); tris.Add(vc); tris.Add(vb);
                }
            centres = new Vector4[40];
            velocities = new Vector4[40];
            spins = new Vector4[40];
            for (int k = 0; k < Seeds; k++)
            {
                var c = n[k] > 0 ? sum[k] / n[k] : (Vector3)seeds[k];
                var outward = (c - new Vector3(0, height * .45f, 0)).normalized;
                centres[k] = new Vector4(c.x, c.y, c.z, c.y < .075f ? 1 : 0);
                velocities[k] = outward * (.9f + 1.1f * R()) + Vector3.up * (.6f + 1.0f * R());
                spins[k] = new Vector3(R() - .5f, R() - .5f, R() - .5f).normalized * (6 + 8 * R());
            }
            var mesh = new Mesh { name = "Reveal Egg", indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(2, shardOf);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        protected override Gradient EmberColors => Ember;
        protected override Gradient PuffColors => Puff;
        static readonly Gradient Ember = MakeEmber(), Puff = MakePuff();

        static Gradient MakeEmber()
        {
            var g = new Gradient();
            g.SetKeys(new[]
            {
                new GradientColorKey(new Color(.75f, .92f, 1), 0), new GradientColorKey(new Color(.25f, .62f, 1) * (1.18f / 1.4f), .22f),
                new GradientColorKey(new Color(.06f, .26f, 1) * (.85f / 1.4f), .55f), new GradientColorKey(new Color(.02f, .08f, .5f) * (.55f / 1.4f), .85f),
                new GradientColorKey(new Color(0, .01f, .12f) * (.4f / 1.4f), 1),
            }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            return g;
        }

        static Gradient MakePuff()
        {
            // blue fire that turns to black smoke
            var g = new Gradient();
            g.SetKeys(new[]
            {
                new GradientColorKey(new Color(.6f, .85f, 1), 0), new GradientColorKey(new Color(.12f, .42f, 1) * .86f, .2f),
                new GradientColorKey(new Color(.03f, .12f, .55f) * .6f, .45f), new GradientColorKey(new Color(.008f, .012f, .04f), .7f),
                new GradientColorKey(new Color(.003f, .004f, .01f), 1),
            }, new[] { new GradientAlphaKey(.45f, 0), new GradientAlphaKey(.25f, .35f), new GradientAlphaKey(.1f, .7f), new GradientAlphaKey(0, 1) });
            return g;
        }
    }
}
