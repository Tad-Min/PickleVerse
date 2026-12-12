// Mục đích tệp: dựng màn trình diễn K18 (lăng đá, tượng, cóc có xương và hoạt ảnh, vật liệu, dòng thời gian, âm thanh) từ dữ liệu xuất của Blender.
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PickleVerse.VFX.Editor
{
    /// <summary>
    /// Builds the K18 reveal from the Blender export in ArtSource/VFX/K18/Reveal (k18_reveal.py export: k18_reveal.json for the timeline, the
    /// camera and the staging, k18_tomb.bytes for the hall and the statue, k18_toad.bytes for the living toad) and the textures and the
    /// user's sound in Assets/VFX/PaddleSkins/K18/Reveal: meshes (compressed, not readable), the toad's skinned mesh and its animation clip,
    /// materials and the reveal data. Called by <see cref="SkinRevealBuilder"/>.
    /// </summary>
    static class K18RevealBuilder
    {
        [Serializable] class Bake
        {
            public string skinId;
            public float length, pk, paddleCentre, yaw, toadScale, eyeRadius, gravity;
            public Times times;
            public float[] seat, chest, core, eyes, key, warm, toadKey, tri, eyeLights, floor;
            public Torches torches;
            public Pads pad;
            public Shards shards;
            public BakeChannel[] channels;
        }
        [Serializable] class Times
        {
            public float[] torch;
            public float fly, eyes, back, circuits, stream, coreIn, medium, @break, forge, feed, close, grip, f, p, t, cover, swap;
        }
        [Serializable] class Torches { public int[] k, s; public float[] p, light; }
        [Serializable] class Pads { public float[] p, c, e; }
        [Serializable] class Shards { public float[] centre, velocity, axis, spin, delay, seed; public int[] eye; }
        [Serializable] class BakeChannel { public string name; public float[] t, v; }

        public static string Build(string source, string dataPath, string shared, string folder)
        {
            var bake = JsonUtility.FromJson<Bake>(File.ReadAllText(source));
            string textures = folder + "/Textures/", models = folder + "/Models/", dir = Path.GetDirectoryName(source);
            if (!AssetDatabase.IsValidFolder(folder + "/Models"))
                AssetDatabase.CreateFolder(folder, "Models");
            ImportSettings(textures, folder + "/Audio/SFX_K18_Intro.ogg");

            var data = AssetDatabase.LoadAssetAtPath<SkinRevealData>(dataPath);
            if (!data)
            {
                data = ScriptableObject.CreateInstance<SkinRevealData>();
                AssetDatabase.CreateAsset(data, dataPath);
            }
            data.skinId = bake.skinId;
            data.kind = RevealKind.K18;
            data.length = bake.length;
            data.roarTime = data.entryTime = bake.times.eyes;
            data.manifestTime = data.burstTime = bake.times.@break;
            data.spinFrom = bake.length + 10;
            data.shockTimes = Array.Empty<float>();
            data.handBack = .8f;
            data.paddleCentre = bake.paddleCentre;
            data.restYaw = bake.yaw;
            data.floorPoint = data.entryPoint = Vector3.zero;
            data.pathPosition = data.pathForward = data.pathBack = data.pathSide = Array.Empty<Vector3>();
            data.spiritMesh = null;
            data.spirit = data.flame = data.blackFlame = data.egg = data.smoke = null;
            data.beats = Array.Empty<Vector2>();
            data.channels = new SkinRevealData.Channel[bake.channels.Length];
            // the camera cuts to the medium shot, to the close-up and back to the room: those channels jump instead of sliding for a frame
            var cuts = new[] { bake.times.medium, bake.times.close, bake.times.swap };
            for (int i = 0; i < bake.channels.Length; i++)
            {
                var name = bake.channels[i].name;
                var curve = Linear(bake.channels[i].t, bake.channels[i].v);
                if (name.StartsWith("eye_") || name.StartsWith("look_") || name == "lens" || name == "focus" || name == "fstop")
                    foreach (var cut in cuts)
                        Cut(curve, cut);
                data.channels[i] = new SkinRevealData.Channel { name = name, curve = curve };
            }
            data.camera = new AnimationCurve[6];
            for (int i = 0; i < 6; i++)
                data.camera[i] = AnimationCurve.Constant(0, bake.length, 0);

            var st = data.k18 ?? new K18Stage();
            data.k18 = st;
            var tm = bake.times;
            st.torchTimes = tm.torch;
            st.flyTime = tm.fly; st.eyesTime = tm.eyes; st.backTime = tm.back; st.circuitTime = tm.circuits; st.streamTime = tm.stream; st.coreInTime = tm.coreIn;
            st.mediumTime = tm.medium; st.breakTime = tm.@break; st.forgeTime = tm.forge; st.feedTime = tm.feed; st.closeTime = tm.close; st.gripTime = tm.grip;
            st.fTime = tm.f; st.pTime = tm.p; st.tTime = tm.t; st.coverTime = tm.cover; st.swapTime = tm.swap;
            st.pk = bake.pk;
            st.yaw = bake.yaw;
            st.toadScale = bake.toadScale;
            st.eyeRadius = bake.eyeRadius;
            st.gravity = bake.gravity;
            st.seat = V(bake.seat, 0);
            st.chest = V(bake.chest, 0);
            st.core = V(bake.core, 0);
            st.eyeLeft = V(bake.eyes, 0);
            st.eyeRight = V(bake.eyes, 1);
            st.keyLight = V(bake.key, 0);
            st.keyTarget = V(bake.key, 1);
            st.warmLight = V(bake.warm, 0);
            st.toadKeyLight = V(bake.toadKey, 0);
            st.torches = Vectors(bake.torches.p);
            st.torchLights = Vectors(bake.torches.light);
            st.torchPair = bake.torches.k;
            st.torchSide = bake.torches.s;
            st.triLights = Vectors(bake.tri);
            st.eyeLights = Vectors(bake.eyeLights);
            st.padLights = Vectors(bake.pad.p);
            st.padColors = new Color[bake.pad.e.Length];
            for (int i = 0; i < st.padColors.Length; i++)
                st.padColors[i] = new Color(bake.pad.c[i * 3], bake.pad.c[i * 3 + 1], bake.pad.c[i * 3 + 2]);
            st.padPower = bake.pad.e;
            st.floorA = new Vector4(bake.floor[0], bake.floor[1], bake.floor[2], bake.floor[3]);
            st.floorB = new Vector4(bake.floor[4], bake.floor[5], bake.floor[6], bake.floor[7]);
            int shards = bake.shards.spin.Length;
            st.shardCentre = new Vector4[64];
            st.shardVelocity = new Vector4[64];
            st.shardAxis = new Vector4[64];
            for (int i = 0; i < shards && i < 64; i++)
            {
                st.shardCentre[i] = new Vector4(bake.shards.centre[i * 3], bake.shards.centre[i * 3 + 1], bake.shards.centre[i * 3 + 2], bake.shards.seed[i]);
                st.shardVelocity[i] = new Vector4(bake.shards.velocity[i * 3], bake.shards.velocity[i * 3 + 1], bake.shards.velocity[i * 3 + 2], bake.shards.spin[i]);
                st.shardAxis[i] = new Vector4(bake.shards.axis[i * 3], bake.shards.axis[i * 3 + 1], bake.shards.axis[i * 3 + 2], bake.shards.eye[i] != 0 ? -1 : bake.shards.delay[i]);
            }

            // the hall and the statue
            var tomb = SakuraRevealBuilder.ReadLand(Path.Combine(dir, "k18_tomb.bytes"));
            // the camera looks down the hall (+z) almost all the time: the opaque parts are drawn nearest first, the depth test skips the rest
            Mesh Save(string name) => SakuraRevealBuilder.SaveMesh(models + "SM_K18_" + name + ".asset", tomb.Find(x => x.name == name) ?? throw new InvalidDataException("Hall mesh missing: " + name),
                false, name != "Circuits");
            st.floorMesh = Save("Floor");
            st.masonryMesh = Save("Masonry");
            st.rockMesh = Save("Rock");
            st.mossMesh = Save("Moss");
            st.leafMesh = Save("Leaf");
            st.ironMesh = Save("Iron");
            st.circuitMesh = Save("Circuits");
            st.statueMesh = Save("Statue");

            // the living toad: skinned mesh, rig and animation
            ReadToad(Path.Combine(dir, "k18_toad.bytes"), models, st);

            // materials
            Texture2D T(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(textures + name + ".png");
            const string Tomb = "PickleVerse/VFX/K18 Tomb", Light = "PickleVerse/VFX/K18 Light";
            Material Stone(string name, string tex, float scale, float moss, float wet, Color tint, float bump, bool statue = false, float mossScale = -1) =>
                SkinRevealBuilder.Material(folder, name, Tomb, m =>
                {
                    m.SetTexture("_BaseMap", T("T_K18_" + tex + "_BaseColor"));
                    m.SetTexture("_BumpMap", T("T_K18_" + tex + "_Normal"));
                    m.SetTexture("_MossMap", T("T_K18_Moss"));
                    m.SetTexture("_MossNormal", T("T_K18_Moss_Normal"));
                    m.SetFloat("_Scale", scale);
                    m.SetFloat("_MossScale", mossScale > 0 ? mossScale : scale * 7.6f);
                    m.SetFloat("_Moss", moss);
                    m.SetFloat("_Wet", wet);
                    m.SetColor("_Tint", tint);
                    m.SetFloat("_BumpStrength", bump);
                    Keyword(m, "_K18_STATUE", statue);
                    Keyword(m, "_K18_FLAT", false);
                    m.SetFloat("_Statue", statue ? 1 : 0);
                    m.enableInstancing = false;
                });
            float pk = bake.pk;
            st.floorMaterial = Stone("M_K18_Floor", "Block", .30f * pk, .46f, .55f, new Color(.75f, .76f, .78f), 1.2f);
            st.masonryMaterial = Stone("M_K18_Masonry", "Block", .22f * pk, .52f, 0, Color.white, 1.2f);
            st.rockMaterial = Stone("M_K18_Rock", "Stone", .34f * pk, .47f, 0, Color.white, 1);
            st.mossMaterial = Stone("M_K18_Moss", "Stone", .5f * pk, .86f, 0, Color.white, 1);
            st.leafMaterial = Stone("M_K18_Leaf", "Stone", .8f * pk, 1.3f, 0, Color.white, 1);
            float perToad = 1 / bake.toadScale;                   // the statue's stone was mapped in the toad's own units
            st.statueMaterial = Stone("M_K18_Statue", "Stone", .62f * perToad, .50f, 0, new Color(1.45f, 1.42f, 1.34f), .8f, true, 2.6f * .62f * perToad);
            st.ironMaterial = SkinRevealBuilder.Material(folder, "M_K18_Iron", Tomb, m =>
            {
                Keyword(m, "_K18_FLAT", true);
                Keyword(m, "_K18_STATUE", false);
                m.SetFloat("_Flat", 1);
                m.SetColor("_Tint", new Color(.035f, .028f, .022f));
            });
            st.circuitMaterial = SkinRevealBuilder.Material(folder, "M_K18_Circuit", Light, m => { Keyword(m, "_K18_CIRCUIT", true); m.SetFloat("_Circuit", 1); });
            st.spriteMaterial = SkinRevealBuilder.Material(folder, "M_K18_Sprites", Light, m => { Keyword(m, "_K18_CIRCUIT", false); m.SetTexture("_BaseMap", T("T_K18_FX")); m.SetFloat("_Intensity", 1); });
            st.flameMaterial = SkinRevealBuilder.Material(folder, "M_K18_Flame", Light, m => { Keyword(m, "_K18_CIRCUIT", false); m.SetTexture("_BaseMap", T("T_K18_Flame")); m.SetFloat("_Intensity", 1); });
            st.energyMaterial = SkinRevealBuilder.Material(folder, "M_K18_Energy", Light, m => { Keyword(m, "_K18_CIRCUIT", false); m.SetTexture("_BaseMap", T("T_K18_Energy")); m.SetFloat("_Intensity", 1); });
            st.coverMaterial = SkinRevealBuilder.Material(folder, "M_K18_Cover", "PickleVerse/VFX/K18 Cover", m => m.SetTexture("_BaseMap", T("T_K18_Energy")));
            const string Toad = "PickleVerse/VFX/K18 Toad";
            Material ToadPart(string name, string part, Texture2D decal) => SkinRevealBuilder.Material(folder, name, Toad, m =>
            {
                foreach (var k in new[] { "_K18PART_BODY", "_K18PART_EYES", "_K18PART_DECAL" })
                    m.DisableKeyword(k);
                m.EnableKeyword("_K18PART_" + part.ToUpperInvariant());
                m.SetFloat("_K18Part", part == "Body" ? 0 : part == "Eyes" ? 1 : 2);
                m.SetTexture("_BaseMap", decal);
                m.SetTexture("_NoiseMap", T("T_K18_Stone_BaseColor"));
            });
            st.toadMaterials = new[] { ToadPart("M_K18_Toad", "Body", null), ToadPart("M_K18_ToadEyes", "Eyes", null), ToadPart("M_K18_ToadBand", "Decal", T("T_K18_FPT_Band")),
                ToadPart("M_K18_ToadLogo", "Decal", T("T_K18_FPT_Logo")) };

            // the shared reveal particles and glows the base needs, and the user's sound for the whole reveal
            data.ember = data.spark = SkinRevealBuilder.Material(shared, "M_Reveal_Ember", "PickleVerse/VFX/Reveal Particle", null);
            data.puff = SkinRevealBuilder.Material(shared, "M_Reveal_Puff", "PickleVerse/VFX/Reveal Particle", null);
            data.glow = data.ring = SkinRevealBuilder.Material(shared, "M_Reveal_Glow", "PickleVerse/VFX/Reveal Glow", null);
            data.sounds = new[] { SkinRevealBuilder.Cue(folder + "/Audio/SFX_K18_Intro.ogg", 0, 1) };

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            long tris = 0;
            foreach (var m in new[] { st.floorMesh, st.masonryMesh, st.rockMesh, st.mossMesh, st.leafMesh, st.ironMesh, st.circuitMesh, st.statueMesh, st.toadMesh })
                tris += m.GetIndexCount(0) / 3 + (m.subMeshCount > 1 ? Sub(m) : 0);
            return string.Format("Reveal {0}: {1} channels, hall and toad {2} tris, {3} bones, {4} shards, clip {5:0.0} s, sound {6}", data.skinId, data.channels.Length, tris,
                st.boneNames.Length, shards, st.toadClip ? st.toadClip.length : 0, data.sounds[0].clip ? data.sounds[0].clip.name : "missing");
        }

        static long Sub(Mesh m)
        {
            long n = 0;
            for (int i = 1; i < m.subMeshCount; i++)
                n += m.GetIndexCount(i) / 3;
            return n;
        }

        static void Keyword(Material m, string keyword, bool on)
        {
            if (on)
                m.EnableKeyword(keyword);
            else
                m.DisableKeyword(keyword);
        }

        /// <summary>Hold the last value before a cut of the camera, then jump.</summary>
        static void Cut(AnimationCurve curve, float time)
        {
            var keys = curve.keys;
            for (int i = 0; i + 1 < keys.Length; i++)
                if (keys[i].time < time - 1e-4f && keys[i + 1].time >= time - 1e-4f)
                {
                    keys[i].outTangent = float.PositiveInfinity;
                    keys[i + 1].inTangent = float.PositiveInfinity;
                    curve.keys = keys;
                    return;
                }
        }

        /// <summary>Samples of the demo (30 a second) joined by straight lines.</summary>
        static AnimationCurve Linear(float[] t, float[] v)
        {
            var keys = new Keyframe[t.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                float left = i > 0 ? (v[i] - v[i - 1]) / Mathf.Max(t[i] - t[i - 1], 1e-5f) : 0;
                float right = i + 1 < t.Length ? (v[i + 1] - v[i]) / Mathf.Max(t[i + 1] - t[i], 1e-5f) : 0;
                keys[i] = new Keyframe(t[i], v[i], left, right);
            }
            return new AnimationCurve(keys);
        }

        /// <summary>K18T v1: the toad's vertices (stage), skin weights, sub-meshes, bones and their poses (30 a second).</summary>
        static void ReadToad(string path, string models, K18Stage st)
        {
            using var r = new BinaryReader(File.OpenRead(path));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "K18T" || r.ReadInt32() != 1)
                throw new InvalidDataException("Not a K18 toad export: " + path);
            int nv = r.ReadInt32(), nb = r.ReadInt32(), ns = r.ReadInt32(), nf = r.ReadInt32();
            float fps = r.ReadSingle();
            float start = r.ReadSingle();
            Vector3[] V3() { var a = new Vector3[nv]; for (int i = 0; i < nv; i++) a[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return a; }
            Vector2[] V2() { var a = new Vector2[nv]; for (int i = 0; i < nv; i++) a[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); return a; }
            var pos = V3();
            var nrm = V3();
            var col = new Color[nv];
            for (int i = 0; i < nv; i++)
                col[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var uv0 = V2();
            var uv1 = V2();
            var w = new float[nv * 4];
            for (int i = 0; i < w.Length; i++)
                w[i] = r.ReadSingle();
            var idx = r.ReadBytes(nv * 4);
            var subs = new int[ns][];
            for (int s = 0; s < ns; s++)
            {
                subs[s] = new int[r.ReadInt32() * 3];
                for (int i = 0; i < subs[s].Length; i++)
                    subs[s][i] = (int)r.ReadUInt32();
            }
            st.boneNames = new string[nb];
            st.boneParents = new int[nb];
            st.boneRest = new Vector3[nb];
            for (int b = 0; b < nb; b++)
            {
                st.boneNames[b] = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                st.boneParents[b] = r.ReadInt32();
                st.boneRest[b] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            }
            var framePos = new Vector3[nf, nb];
            var frameRot = new Quaternion[nf, nb];
            for (int f = 0; f < nf; f++)
                for (int b = 0; b < nb; b++)
                {
                    framePos[f, b] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    var m = new float[9];
                    for (int i = 0; i < 9; i++)
                        m[i] = r.ReadSingle();
                    // the matrix maps the rest frame of the bone; its columns are where x, y and z go
                    var x = new Vector3(m[0], m[3], m[6]);
                    var y = new Vector3(m[1], m[4], m[7]);
                    var z = new Vector3(m[2], m[5], m[8]);
                    frameRot[f, b] = Quaternion.LookRotation(z, y);
                }

            // mesh: rest pose in stage space, the rest position again in uv2 for the eyes and the dissolve
            var meshPath = models + "SM_K18_Toad.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool created = !mesh;
            if (created)
                mesh = new Mesh();
            mesh.Clear();
            mesh.name = "SM_K18_Toad";
            mesh.indexFormat = nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = pos;
            mesh.normals = nrm;
            mesh.colors = col;
            mesh.uv = uv0;
            mesh.uv2 = uv1;
            mesh.SetUVs(2, pos);
            mesh.subMeshCount = ns;
            for (int s = 0; s < ns; s++)
                mesh.SetTriangles(subs[s], s);
            var weights = new BoneWeight[nv];
            for (int i = 0; i < nv; i++)
                weights[i] = new BoneWeight
                {
                    boneIndex0 = idx[i * 4], weight0 = w[i * 4], boneIndex1 = idx[i * 4 + 1], weight1 = w[i * 4 + 1],
                    boneIndex2 = idx[i * 4 + 2], weight2 = w[i * 4 + 2], boneIndex3 = idx[i * 4 + 3], weight3 = w[i * 4 + 3],
                };
            mesh.boneWeights = weights;
            var bind = new Matrix4x4[nb];
            for (int b = 0; b < nb; b++)
                bind[b] = Matrix4x4.Translate(-st.boneRest[b]);
            mesh.bindposes = bind;
            mesh.RecalculateBounds();
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Off);
            if (created)
                AssetDatabase.CreateAsset(mesh, meshPath);
            var so = new SerializedObject(mesh);
            var readable = so.FindProperty("m_IsReadable");
            if (readable != null)
            {
                readable.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(mesh);
            st.toadMesh = mesh;

            // animation: local position and rotation of every bone (paths from the toad's root), 30 a second
            var clipPath = models + "AN_K18_Toad_Awaken.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (!clip)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            clip.ClearCurves();
            clip.legacy = false;
            clip.frameRate = fps;
            for (int b = 0; b < nb; b++)
            {
                string bonePath = st.boneNames[b];
                for (int p = st.boneParents[b]; p >= 0; p = st.boneParents[p])
                    bonePath = st.boneNames[p] + "/" + bonePath;
                var keys = new Keyframe[7][];
                for (int c = 0; c < 7; c++)
                    keys[c] = new Keyframe[nf];
                var last = Quaternion.identity;
                for (int f = 0; f < nf; f++)
                {
                    float time = f / (float)fps;
                    int parent = st.boneParents[b];
                    var rotation = parent >= 0 ? Quaternion.Inverse(frameRot[f, parent]) * frameRot[f, b] : frameRot[f, b];
                    var position = parent >= 0 ? Quaternion.Inverse(frameRot[f, parent]) * (framePos[f, b] - framePos[f, parent]) : framePos[f, b];
                    if (f > 0 && Quaternion.Dot(last, rotation) < 0)
                        rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
                    last = rotation;
                    float[] values = { position.x, position.y, position.z, rotation.x, rotation.y, rotation.z, rotation.w };
                    for (int c = 0; c < 7; c++)
                        keys[c][f] = new Keyframe(time, values[c]);
                }
                string[] props = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
                for (int c = 0; c < 7; c++)
                {
                    var curve = new AnimationCurve(keys[c]);
                    for (int k = 0; k < curve.length; k++)
                    {
                        AnimationUtility.SetKeyLeftTangentMode(curve, k, AnimationUtility.TangentMode.Linear);
                        AnimationUtility.SetKeyRightTangentMode(curve, k, AnimationUtility.TangentMode.Linear);
                    }
                    clip.SetCurve(bonePath, typeof(Transform), props[c], curve);
                }
            }
            clip.EnsureQuaternionContinuity();
            EditorUtility.SetDirty(clip);
            st.toadClip = clip;
            st.toadClipStart = start;
        }

        static void ImportSettings(string textures, string intro)
        {
            SakuraRevealBuilder.Texture(textures + "T_K18_Stone_BaseColor.png", false, true, 1024, TextureWrapMode.Repeat, false);
            SakuraRevealBuilder.Texture(textures + "T_K18_Stone_Normal.png", true, false, 1024, TextureWrapMode.Repeat, false);
            SakuraRevealBuilder.Texture(textures + "T_K18_Block_BaseColor.png", false, true, 1024, TextureWrapMode.Repeat, false);
            SakuraRevealBuilder.Texture(textures + "T_K18_Block_Normal.png", true, false, 1024, TextureWrapMode.Repeat, false);
            SakuraRevealBuilder.Texture(textures + "T_K18_Moss.png", false, true, 512, TextureWrapMode.Repeat, false);
            SakuraRevealBuilder.Texture(textures + "T_K18_Moss_Normal.png", true, false, 512, TextureWrapMode.Repeat, false);
            SakuraRevealBuilder.Texture(textures + "T_K18_Flame.png", false, true, 1024, TextureWrapMode.Clamp, false);
            SakuraRevealBuilder.Texture(textures + "T_K18_FX.png", false, false, 512, TextureWrapMode.Clamp, false);
            SakuraRevealBuilder.Texture(textures + "T_K18_Energy.png", false, false, 512, TextureWrapMode.Repeat, false);
            SakuraRevealBuilder.Texture(textures + "T_K18_FPT_Band.png", false, true, 512, TextureWrapMode.Clamp, true);
            SakuraRevealBuilder.Texture(textures + "T_K18_FPT_Logo.png", false, true, 512, TextureWrapMode.Clamp, true);
            // the user's stereo sound for the whole reveal: kept stereo, decoded while it plays
            SkinRevealBuilder.Sound(intro, AudioClipLoadType.CompressedInMemory, .5f, false);
        }

        static Vector3 V(float[] a, int i) => new Vector3(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);

        static Vector3[] Vectors(float[] flat)
        {
            var v = new Vector3[flat.Length / 3];
            for (int i = 0; i < v.Length; i++)
                v[i] = V(flat, i);
            return v;
        }
    }
}
