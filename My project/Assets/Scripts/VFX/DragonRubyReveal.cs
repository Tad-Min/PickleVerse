// Mục đích tệp: màn trình diễn Dragon Ruby khi mở xem vợt (rồng bay vòng, cuộn ∞, gầm, nhập vợt, lửa tỏa).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using PickleVerse.Shop;
using UnityEngine;

namespace PickleVerse.VFX
{
    /// <summary>
    /// "Hỏa Long Nhập Vợt": the long red dragon breaks through the floor, circles the paddle, coils into a figure eight, roars at the
    /// camera and plunges head first into the face; the ring of fire spreads over the room. Actors on top of <see cref="SkinReveal"/>.
    /// </summary>
    public sealed class DragonRubyReveal : SkinReveal
    {
        static readonly int PoseId = Shader.PropertyToID("_Pose"), HeatId = Shader.PropertyToID("_Heat");
        // trunk radius along the body (sculpt metres, stretched x1.7 after 0.3 m) for sparks shed by the body
        static readonly float[] TrunkS = { .14f, .24f, .37f, .727f, 1.237f, 1.832f, 2.427f, 2.937f, 3.328f, 3.617f };
        static readonly float[] TrunkR = { .040f, .040f, .046f, .058f, .060f, .053f, .041f, .028f, .015f, .004f };

        enum C { Room, RingR, RingH, RingI, ColH, ColI, WaveR, WaveA, WarmA, SweepR, Band, Glow, HeadUp, Jaw, Wiggle, Heat, FlashA, FlashB,
                 LRing, LCol, LDragon, LMouth, LFlashA, LFlashB, LFace, ShakeA, ShakeB, ShakeC }
        /// <summary>Timeline channels read from the data, in the order of <see cref="C"/>.</summary>
        public static readonly string[] Channels = { "room", "ring_r", "ring_h", "ring_i", "col_h", "col_i", "wave_r", "wave_a", "warm_a", "sweep_r", "band", "glow",
            "head_up", "jaw", "wiggle", "heat", "flash_a", "flash_b", "l_ring", "l_col", "l_dragon", "l_mouth", "l_flash_a", "l_flash_b", "l_face",
            "shake_a", "shake_b", "shake_c" };
        protected override string[] ChannelNames => Channels;

        Renderer dragonRenderer;
        Material dragonMaterial;
        readonly Renderer[] flames = new Renderer[3];
        readonly Material[] flameMaterials = new Material[3];
        Light fireLight, dragonLight, flashLight;

        float V(C c) => Ch((int)c);

        protected override void BuildActor()
        {
            // dragon: every vertex follows the baked path on the GPU
            int n = data.pathPosition.Length;
            dragonMaterial = Own(new Material(data.spirit));
            dragonMaterial.SetTexture(PathTexId, PathTexture());
            dragonMaterial.SetVector(PathInfoId, new Vector4(data.pathStep, n, 0, 0));
            var dragon = Child("Dragon");
            dragon.AddComponent<MeshFilter>().sharedMesh = data.spiritMesh;
            dragonRenderer = Quiet(dragon.AddComponent<MeshRenderer>(), dragonMaterial);
            // the shader moves every vertex along the path: bound the whole room
            dragonRenderer.localBounds = new Bounds(new Vector3(0, PaddlePreviewRoom.Height / 2, 0),
                new Vector3(2 * PaddlePreviewRoom.HalfSize, PaddlePreviewRoom.Height, 2 * PaddlePreviewRoom.HalfSize));
            for (int i = 0; i < 3; i++)
                flames[i] = AddFlame(i < 2 ? "Fire Ring " + i : "Fire Column", data.flame, i == 2, i == 2 ? data.floorPoint : Vector3.zero, out flameMaterials[i]);
            fireLight = PointLight("Fire Light");
            dragonLight = PointLight("Dragon Light");
            flashLight = PointLight("Flash Light");
        }

        protected override float ShakeAmount() => V(C.ShakeA) * .010f + V(C.ShakeB) * .007f + V(C.ShakeC) * .004f;

        protected override void StepActor(float dt)
        {
            float glowPulse = .82f + .18f * Mathf.Sin(t * 5.2f), facePulse = .8f + .2f * Mathf.Sin(t * 5.2f);
            float flash = Mathf.Max(V(C.FlashA), V(C.FlashB));
            PaddleAxes(out var nrm, out var side);
            float lh = data.head.Evaluate(t), le = data.entryArc;
            bool visible = lh > data.floorArc - .05f && lh < le + data.bodyLength + .05f;

            room.SetLighting(V(C.Room));
            room.SetWave(new Vector4(V(C.WaveR), V(C.WaveA), V(C.RingR), V(C.WarmA)));

            dragonRenderer.enabled = visible;
            dragonMaterial.SetVector(HeadId, new Vector4(lh, le, data.bodyLength, data.spiritScale));
            dragonMaterial.SetVector(PoseId, new Vector4(V(C.HeadUp), V(C.Jaw), V(C.Wiggle), t));
            dragonMaterial.SetFloat(HeatId, V(C.Heat));
            Vector3 mouth = Body(.035f, -.045f, 0, lh), neck = Body(.22f, 0, 0, lh);

            // fire ring (two layers) and the column at the floor point
            float ringR = V(C.RingR), ringH = V(C.RingH), ringI = V(C.RingI);
            SetFlame(flames[0], flameMaterials[0], ringR, ringH, ringI, t);
            SetFlame(flames[1], flameMaterials[1], ringR * .82f, ringH * .7f, ringI, t + 7);
            SetFlame(flames[2], flameMaterials[2], .13f, V(C.ColH), V(C.ColI), t * 1.6f, 4);

            if (dt > 0)
                Emit(dt, lh, visible, mouth, neck, nrm, side, ringR, ringH, ringI);
            SetShocks(visible, mouth, (mouth - neck).normalized);
            SetFlash(flash, data.entryPoint + nrm * .03f);

            // lights (one fire light for ring and column, one on the dragon that moves to its mouth for the roar, one at the face)
            float lRing = V(C.LRing), lCol = V(C.LCol), lDragon = V(C.LDragon), lMouth = V(C.LMouth);
            float lFlash = Mathf.Max(V(C.LFlashA), V(C.LFlashB)), lFace = V(C.LFace) * facePulse;
            var ringPos = new Vector3(0, .14f, 0);
            var colPos = data.floorPoint + new Vector3(0, .25f, 0);
            var dragonPos = DragonLightPoint(lh);
            float fireW = lRing + lCol;
            SetLight(fireLight, fireW > 0 ? Vector3.Lerp(ringPos, colPos, lCol / Mathf.Max(fireW, 1e-3f)) : ringPos, new Color(1, .40f, .10f), fireW);
            // lights stay off the surfaces: a point light touching the body would burn it to orange-white
            var mouthPos = mouth + (mouth - neck).normalized * .3f;
            SetLight(dragonLight, lMouth > lDragon ? mouthPos : dragonPos, new Color(1, .30f, .08f), visible ? lDragon + lMouth : 0);
            SetLight(flashLight, data.entryPoint + nrm * .5f, Color.Lerp(new Color(1, .28f, .06f), new Color(1, .75f, .5f), lFlash / Mathf.Max(lFlash + lFace, 1e-3f)), lFlash + lFace);
            // the fire's light bounced around the dark room (the demo's walls glow warm brown, the stage grade would turn them cold)
            var fill = new Color(1, .5f, .2f) * (.06f * Mathf.Clamp01((fireW + lDragon) / 20) * (1 - V(C.Room)));
            room.SetFill(fill);
            dragonMaterial.SetColor(FillId, fill);
            room.SetFire(0, ringPos, new Color(1, .40f, .10f), lRing);
            room.SetFire(1, colPos, new Color(1, .45f, .12f), lCol);
            room.SetFire(2, dragonPos, new Color(1, .30f, .08f), visible ? lDragon + lMouth : 0);
            room.SetFire(3, data.entryPoint + nrm * .5f, new Color(1, .6f, .3f), lFlash + lFace);

            revealSweep = V(C.SweepR);
            revealBand = V(C.Band) * 1.2f;
            revealGlow = V(C.Glow) * glowPulse * 1.35f;
        }

        void Emit(float dt, float lh, bool visible, Vector3 mouth, Vector3 neck, Vector3 nrm, Vector3 side, float ringR, float ringH, float ringI)
        {
            float rate = dt * 60;
            var up = Vector3.up;
            if (ringI > .05f)
            {
                int m = Poisson((2 * ringI + 6 * ringH) * rate);
                for (int i = 0; i < m; i++)
                {
                    float a = Rand() * 6.2831853f, r = ringR * (.85f + .2f * Rand());
                    var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Spawn(embers, new Vector3(dir.x * r, .01f, dir.z * r), dir * .1f + up * (.4f + .6f * Rand()) + RandDir() * .08f, .7f + .7f * Rand(), .0016f + .0016f * Rand());
                }
            }
            if (t > .5f && t < .95f)                       // the dragon breaks through the floor
            {
                var f = data.floorPoint;
                int m = Poisson(20 * rate);
                for (int i = 0; i < m; i++)
                    Spawn(embers, f + new Vector3(Gauss() * .06f, .02f, Gauss() * .06f), RandDir() * .7f + up * 1.6f * (.6f + .8f * Rand()), .5f + .7f * Rand(), .002f + .002f * Rand());
                m = Poisson(1.2f * rate);
                for (int i = 0; i < m; i++)
                    Spawn(puffs, f + new Vector3(Gauss() * .05f, .03f, Gauss() * .05f), RandDir() * .25f + up * 1.1f, .4f + .3f * Rand(), .03f + .02f * Rand());
            }
            if (visible)
            {
                int m = Poisson(4 * V(C.Heat) * rate);
                for (int i = 0; i < m; i++)
                {
                    float s = Mathf.Lerp(.3f, 3.45f, Rand());
                    float arc = lh - s * data.spiritScale;
                    if (arc > data.entryArc - .05f)
                        continue;
                    var p = data.PathPoint(arc, out _, out var back, out var lateral);
                    float a = Rand() * 6.2831853f, r = TrunkRadius(s) * data.spiritScale;
                    p += (back * Mathf.Cos(a) + lateral * Mathf.Sin(a)) * r;
                    if (p.y > .02f)
                        Spawn(embers, p, RandDir() * .12f + up * .15f, .45f + .6f * Rand(), .0014f + .0014f * Rand());
                }
                if (t > data.roarTime + .1f && t < data.roarTime + .55f)       // roar: fire breath, mostly upward and past the camera
                {
                    var d = ((mouth - neck).normalized + up * .8f).normalized;
                    int m2 = Poisson(.35f * rate);
                    for (int i = 0; i < m2; i++)
                        Spawn(puffs, mouth + d * .03f, d * (1.3f + .8f * Rand()) + RandDir() * .3f, .3f + .3f * Rand(), .016f + .012f * Rand());
                    m2 = Poisson(2 * rate);
                    for (int i = 0; i < m2; i++)
                        Spawn(embers, mouth, d * (1.8f + 1.4f * Rand()) + RandDir() * .5f, .4f + .5f * Rand(), .002f + .0015f * Rand());
                }
            }
            if (t > data.entryTime - .02f && t < data.entryTime + .09f)        // impact sparks across the face and toward the camera
            {
                int m = Poisson(70 * rate);
                for (int i = 0; i < m; i++)
                {
                    float a = Rand() * 6.2831853f;
                    var dir = side * Mathf.Cos(a) + up * Mathf.Sin(a) + nrm * (.2f + .6f * Rand());
                    Spawn(sparks, data.entryPoint + nrm * .015f, dir * (1.4f + 2.2f * Rand()), .3f + .5f * Rand(), .0012f + .001f * Rand());
                }
            }
            if (t > data.manifestTime && t < data.manifestTime + 1.3f)         // fire spreading over the floor
            {
                int m = Poisson(26 * rate);
                for (int i = 0; i < m; i++)
                {
                    float a = Rand() * 6.2831853f, r = ringR * (.9f + .15f * Rand());
                    var p = new Vector3(r * Mathf.Cos(a), .01f, r * Mathf.Sin(a));
                    if (Mathf.Abs(p.x) < PaddlePreviewRoom.HalfSize - .05f && Mathf.Abs(p.z) < PaddlePreviewRoom.HalfSize - .05f && p.z > -1)
                        Spawn(embers, p, RandDir() * .1f + up * .7f, .6f + .7f * Rand(), .0018f + .0018f * Rand());
                }
            }
            if (t > data.entryTime + .1f)                                      // the paddle smoulders
            {
                int m = Poisson(1.6f * rate);
                for (int i = 0; i < m; i++)
                    Spawn(embers, FaceCentre + side * (Rand() * .16f - .08f) + up * (Rand() * .2f - .1f) + nrm * .012f, RandDir() * .05f + up * .15f, .9f + .8f * Rand(), .0012f + .001f * Rand());
            }
        }

        /// <summary>A point of the dragon in stage metres (same pose as the shader), from its straight sculpt coordinates.</summary>
        Vector3 Body(float s0, float up0, float lat, float lh)
        {
            float k = data.spiritScale;
            s0 *= k;
            up0 *= k;
            lat *= k;
            float s = s0, up = up0;
            Turn(ref s, ref up, .24f * k, 0, Ease(.30f * k, .16f * k, s0) * V(C.HeadUp));
            Turn(ref s, ref up, .17f * k, -.035f * k, -Ease(-.040f * k, -.060f * k, up0) * Ease(.17f * k, .12f * k, s0) * V(C.Jaw));
            float arc = lh - s;
            float swallow = Ease(data.entryArc, data.entryArc - .07f, arc);
            arc = Mathf.Min(arc, data.entryArc);
            var p = data.PathPoint(arc, out _, out var back, out var lateral);
            float ph = 6.2831853f * (s0 / .55f - 1.15f * t);
            float amp = V(C.Wiggle) * Ease(.12f, .55f, s0 / data.bodyLength);
            return p + (back * (up + amp * .5f * Mathf.Cos(ph)) + lateral * (lat + amp * Mathf.Sin(ph))) * swallow;
        }

        Vector3 DragonLightPoint(float lh)
        {
            var p = data.PathPoint(Mathf.Min(lh - .45f, data.entryArc), out _, out var back, out _) + back * .35f;
            p.y = Mathf.Max(p.y, .12f);
            return p;
        }

        static float TrunkRadius(float s)
        {
            if (s <= TrunkS[0])
                return TrunkR[0];
            for (int i = 1; i < TrunkS.Length; i++)
                if (s <= TrunkS[i])
                    return Mathf.Lerp(TrunkR[i - 1], TrunkR[i], (s - TrunkS[i - 1]) / (TrunkS[i] - TrunkS[i - 1]));
            return TrunkR[TrunkR.Length - 1];
        }

        protected override Gradient EmberColors => Ember;
        protected override Gradient PuffColors => Puff;

        static readonly Gradient Ember = MakeEmber(), Puff = MakePuff();

        static Gradient MakeEmber()
        {
            // colour of the demo's embers (white-yellow, orange, red, dark) times their fading brightness, normalised to the peak
            var g = new Gradient();
            g.SetKeys(new[]
            {
                new GradientColorKey(new Color(1, .85f, .45f), 0), new GradientColorKey(new Color(1, .48f, .07f) * (1.18f / 1.4f), .22f),
                new GradientColorKey(new Color(.95f, .18f, .02f) * (.85f / 1.4f), .55f), new GradientColorKey(new Color(.5f, .04f, .01f) * (.55f / 1.4f), .85f),
                new GradientColorKey(new Color(.15f, .01f, 0) * (.4f / 1.4f), 1),
            }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            return g;
        }

        static Gradient MakePuff()
        {
            var g = new Gradient();
            g.SetKeys(new[]
            {
                new GradientColorKey(new Color(1, .85f, .45f), 0), new GradientColorKey(new Color(1, .48f, .07f) * .86f, .19f),
                new GradientColorKey(new Color(.95f, .18f, .02f) * .6f, .48f), new GradientColorKey(new Color(.5f, .04f, .01f) * .34f, .74f),
                new GradientColorKey(new Color(.15f, .01f, 0) * .25f, 1),
            }, new[] { new GradientAlphaKey(.6f, 0), new GradientAlphaKey(.33f, .35f), new GradientAlphaKey(.12f, .7f), new GradientAlphaKey(0, 1) });
            return g;
        }
    }
}
