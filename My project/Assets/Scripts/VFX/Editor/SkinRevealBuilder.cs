// Mục đích tệp: công cụ dựng các màn trình diễn skin vợt (Dragon Ruby, Blue Phoenix) trong Cửa hàng từ dữ liệu xuất của Blender.
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PickleVerse.VFX.Editor
{
    /// <summary>
    /// Builds the shop reveals from the Blender exports in ArtSource/VFX/&lt;Skin&gt;/Reveal (&lt;skin&gt;_reveal.json, written by the demo's bake
    /// mode): the data asset in Resources/VFX/Reveals, small texture-free materials, the sound cues and the import settings of the meshes
    /// and sounds (mono Vorbis). Menu: PickleVerse/VFX/Build skin reveals.
    /// </summary>
    public static class SkinRevealBuilder
    {
        const string Reveals = "Assets/Resources/VFX/Reveals/", Skins = "Assets/VFX/PaddleSkins/";
        const string Shared = Skins + "Shared", Dragon = Skins + "DragonRuby/Reveal", Phoenix = Skins + "BluePhoenix/Reveal";
        const string Fire = Shared + "/Audio/SFX_Reveal_Fire.ogg";
        const string DragonMesh = Dragon + "/Models/DragonRubyRevealSpirit.fbx", Roar = Dragon + "/Audio/SFX_DragonRuby_Roar.ogg";
        const string PhoenixMesh = Skins + "BluePhoenix/Models/BluePhoenixSpirit.fbx", Feathers = Skins + "BluePhoenix/Textures/T_BluePhoenix_Feathers.png";
        const string Crack = Phoenix + "/Audio/SFX_BluePhoenix_EggCrack.ogg", Cry = Phoenix + "/Audio/SFX_BluePhoenix_Cry.ogg";
        const string Sakura = Skins + "Sakura/Reveal", SakuraTex = Sakura + "/Textures/", SakuraModels = Sakura + "/Models/";
        const string Intro = Sakura + "/Audio/SFX_Sakura_Intro.ogg", Petals = Skins + "Sakura/Textures/T_Sakura_Petals.png";
        /// <summary>Largest camera error (stage m) allowed when thinning the baked camera samples.</summary>
        const float CameraTolerance = .0005f;

        [Serializable]
        class Bake
        {
            public string skinId;
            public float length, k, z0, faceC, yaw, body, lf, le, tr, te, tm, tb, tf, spinFrom, step, eggH, eggR;
            public float[] shocks, floor, entry, beats, pathP, pathT, pathD, pathB, headT, headV, headM, cameraT, cameraV, cameraM;
            public BakeChannel[] channels;
        }

        [Serializable]
        class BakeChannel
        {
            public string name;
            public float[] t, v;
        }

        public static string Source(RevealKind kind) => Path.GetFullPath(Path.Combine(Application.dataPath, kind == RevealKind.BluePhoenix
            ? "../../ArtSource/VFX/BluePhoenix/Reveal/bluephoenix_reveal.json" : kind == RevealKind.Sakura ? "../../ArtSource/VFX/Sakura/Reveal/sakura_reveal.json"
            : kind == RevealKind.K18 ? "../../ArtSource/VFX/K18/Reveal/k18_reveal.json"
            : "../../ArtSource/VFX/DragonRuby/Reveal/dragonruby_reveal.json"));

        [MenuItem("PickleVerse/VFX/Build skin reveals")]
        public static string BuildAll() => Build(RevealKind.DragonRuby) + "\n" + Build(RevealKind.BluePhoenix) + "\n" + Build(RevealKind.Sakura) + "\n" + Build(RevealKind.K18);

        /// <summary>Builds only the K18 reveal (batch: -executeMethod PickleVerse.VFX.Editor.SkinRevealBuilder.BuildK18Reveal).</summary>
        [MenuItem("PickleVerse/VFX/Build K18 reveal")]
        public static void BuildK18Reveal() => Debug.Log("[K18Reveal] " + Build(RevealKind.K18));

        /// <summary>Builds only the Sakura reveal (batch: -executeMethod PickleVerse.VFX.Editor.SkinRevealBuilder.BuildSakuraReveal).</summary>
        [MenuItem("PickleVerse/VFX/Build Sakura reveal")]
        public static void BuildSakuraReveal() => Debug.Log("[SakuraReveal] " + Build(RevealKind.Sakura));

        public static string Build(RevealKind kind)
        {
            var source = Source(kind);
            if (!File.Exists(source))
                throw new FileNotFoundException("Blender export missing", source);
            if (kind == RevealKind.Sakura)
                return SakuraRevealBuilder.Build(source, Reveals + "paddle.sakura.asset", Shared, Sakura, Intro, Petals);
            if (kind == RevealKind.K18)
                return K18RevealBuilder.Build(source, Reveals + "paddle.k18.asset", Shared, Skins + "K18/Reveal");
            var bake = JsonUtility.FromJson<Bake>(File.ReadAllText(source));
            ImportSettings();
            var path = Reveals + bake.skinId + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<SkinRevealData>(path);
            if (!data)
            {
                data = ScriptableObject.CreateInstance<SkinRevealData>();
                AssetDatabase.CreateAsset(data, path);
            }
            bool phoenix = kind == RevealKind.BluePhoenix;
            data.skinId = bake.skinId;
            data.kind = kind;
            data.length = bake.length;
            data.roarTime = bake.tr;
            data.entryTime = bake.te;
            data.manifestTime = phoenix ? bake.tf : bake.tm;
            data.burstTime = phoenix ? bake.tb : 0;
            data.spinFrom = bake.spinFrom;
            data.shockTimes = bake.shocks;
            data.handBack = 1.2f;
            data.paddleCentre = bake.z0 + .206f;
            data.faceCentre = bake.faceC;
            data.restYaw = bake.yaw;
            data.floorPoint = V(bake.floor, 0);
            data.entryPoint = V(bake.entry, 0);
            data.eggHeight = phoenix ? bake.eggH : 0;
            data.eggRadius = phoenix ? bake.eggR : 0;
            data.beats = new Vector2[phoenix && bake.beats != null ? bake.beats.Length / 2 : 0];
            for (int i = 0; i < data.beats.Length; i++)
                data.beats[i] = new Vector2(bake.beats[2 * i], bake.beats[2 * i + 1]);
            data.spiritScale = bake.k;
            data.bodyLength = bake.body;
            data.floorArc = bake.lf;
            data.entryArc = bake.le;
            data.pathStep = bake.step;
            data.pathPosition = Vectors(bake.pathP);
            data.pathForward = Vectors(bake.pathT);
            data.pathBack = Vectors(bake.pathD);
            data.pathSide = Vectors(bake.pathB);
            data.head = Hermite(bake.headT, bake.headV, bake.headM, 1, 0);
            data.camera = Camera(bake);
            data.channels = new SkinRevealData.Channel[bake.channels.Length];
            for (int i = 0; i < bake.channels.Length; i++)
            {
                // smoothstep between keys = Hermite with flat tangents, the same curve as the demo's env()
                var c = bake.channels[i];
                var keys = new Keyframe[c.t.Length];
                for (int j = 0; j < keys.Length; j++)
                    keys[j] = new Keyframe(c.t[j], c.v[j], 0, 0);
                data.channels[i] = new SkinRevealData.Channel { name = c.name, curve = new AnimationCurve(keys) };
            }

            // shared by both: embers and sparks (added), fire and smoke puffs (blended), glows and rings; colours come from the actor
            data.ember = data.spark = Material(Shared, "M_Reveal_Ember", "PickleVerse/VFX/Reveal Particle", m =>
            {
                m.SetFloat("_Intensity", 3.5f * 1.4f);
                m.SetFloat("_Soft", 0);
                m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.One);
            });
            data.puff = Material(Shared, "M_Reveal_Puff", "PickleVerse/VFX/Reveal Particle", m =>
            {
                m.SetFloat("_Intensity", 1.6f * 1.6f);
                m.SetFloat("_Soft", 1);
                m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            });
            data.glow = data.ring = Material(Shared, "M_Reveal_Glow", "PickleVerse/VFX/Reveal Glow", null);
            var fire = AssetDatabase.LoadAssetAtPath<AudioClip>(Fire);
            if (phoenix)
            {
                data.spiritMesh = FirstMesh(PhoenixMesh);
                var feathers = AssetDatabase.LoadAssetAtPath<Texture2D>(Feathers);
                data.spirit = Material(Phoenix, "M_Reveal_Phoenix", "PickleVerse/VFX/Reveal Phoenix", m => m.SetTexture("_MainTex", feathers));
                data.egg = Material(Phoenix, "M_Reveal_Egg", "PickleVerse/VFX/Reveal Egg", null);
                data.flame = Material(Phoenix, "M_Reveal_FlameBlue", "PickleVerse/VFX/Reveal Flame", m =>
                {
                    m.SetFloat("_Blue", 1);
                    m.SetFloat("_Black", 0);
                });
                data.blackFlame = Material(Phoenix, "M_Reveal_FlameBlack", "PickleVerse/VFX/Reveal Flame", m =>
                {
                    m.SetFloat("_Blue", 1);
                    m.SetFloat("_Black", 1);
                });
                data.smoke = data.puff;                  // black smoke off the feathers: the puff material with the smoke colours
                float tb = bake.tb, tf = bake.tf;
                data.sounds = new[]
                {
                    Cue(Crack, tb - .9f, 1),                                           // the shell gives, then bursts
                    Cue(fire, tb - .3f, .9f, tf - .8f, tf - .3f),                       // the column of fire, down before the ring
                    Cue(Cry, bake.tr, 1),                                              // the scream
                    Cue(fire, tf - .3f, 1, tf + 1.3f, tf + 2.0f),                       // the ring of fire around the paddle
                };
            }
            else
            {
                data.spiritMesh = FirstMesh(DragonMesh);
                data.spirit = Material(Dragon, "M_Reveal_Dragon", "PickleVerse/VFX/Reveal Dragon", null);
                data.flame = Material(Dragon, "M_Reveal_Flame", "PickleVerse/VFX/Reveal Flame", m =>
                {
                    m.SetFloat("_Blue", 0);
                    m.SetFloat("_Black", 0);
                });
                data.blackFlame = null;
                data.egg = null;
                data.smoke = null;
                float tm = bake.tm;
                data.sounds = new[]
                {
                    Cue(fire, .25f, .85f, tm - .6f, tm),                               // the dragon breaks out of the floor
                    Cue(fire, tm - .25f, 1, tm + 1.4f, tm + 2.2f),                      // the ring spreads over the room
                    Cue(Roar, bake.tr + .08f, 1),                                      // the roar
                };
            }
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            int cameraKeys = data.camera[0].length;
            return string.Format("Reveal {0}: path {1} samples, {2} channels, camera {3} keys, mesh {4}, {5} sound cues", data.skinId, data.pathPosition.Length,
                data.channels.Length, cameraKeys, data.spiritMesh ? data.spiritMesh.GetIndexCount(0) / 3 + " tris" : "missing", data.sounds.Length);
        }

        internal static SkinRevealData.SoundCue Cue(string clip, float time, float volume) => Cue(AssetDatabase.LoadAssetAtPath<AudioClip>(clip), time, volume, 0, 0);

        static SkinRevealData.SoundCue Cue(AudioClip clip, float time, float volume, float fadeFrom = 0, float fadeTo = 0) =>
            new SkinRevealData.SoundCue { clip = clip, time = time, volume = volume, fadeFrom = fadeFrom, fadeTo = fadeTo };

        static void ImportSettings()
        {
            // reimport only what changed: a model import is heavy on a small machine
            if (AssetImporter.GetAtPath(DragonMesh) is ModelImporter model && (model.materialImportMode != ModelImporterMaterialImportMode.None ||
                model.importAnimation || model.importBlendShapes || model.isReadable || model.meshCompression != ModelImporterMeshCompression.Medium ||
                model.importTangents != ModelImporterTangents.None))
            {
                model.materialImportMode = ModelImporterMaterialImportMode.None;
                model.animationType = ModelImporterAnimationType.None;
                model.importAnimation = false;
                model.importBlendShapes = false;
                model.importCameras = false;
                model.importLights = false;
                model.importVisibility = false;
                model.isReadable = false;
                model.meshCompression = ModelImporterMeshCompression.Medium;
                model.importNormals = ModelImporterNormals.Import;
                model.importTangents = ModelImporterTangents.None;
                model.optimizeMeshPolygons = true;
                model.optimizeMeshVertices = true;
                model.SaveAndReimport();
            }
            // the phoenix mesh and its feathers belong to the in-game skin: used as they are
            Sound(Fire, AudioClipLoadType.CompressedInMemory, .45f);
            Sound(Roar, AudioClipLoadType.DecompressOnLoad, .6f);
            Sound(Crack, AudioClipLoadType.DecompressOnLoad, .6f);
            Sound(Cry, AudioClipLoadType.DecompressOnLoad, .6f);
        }

        internal static void Sound(string path, AudioClipLoadType load, float quality, bool mono = true)
        {
            if (!(AssetImporter.GetAtPath(path) is AudioImporter audio))
                return;
            var s = audio.defaultSampleSettings;
            if (audio.forceToMono == mono && !audio.loadInBackground && s.loadType == load && s.compressionFormat == AudioCompressionFormat.Vorbis &&
                Mathf.Approximately(s.quality, quality) && s.sampleRateSetting == AudioSampleRateSetting.OptimizeSampleRate && s.preloadAudioData)
                return;
            audio.forceToMono = mono;
            audio.loadInBackground = false;
            s.loadType = load;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = quality;
            s.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
            s.preloadAudioData = true;
            audio.defaultSampleSettings = s;
            audio.SaveAndReimport();
        }

        internal static Material Material(string folder, string name, string shaderName, Action<Material> setup)
        {
            var path = folder + "/Materials/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            if (!shader)
                throw new InvalidOperationException("Shader missing: " + shaderName);
            if (!AssetDatabase.IsValidFolder(folder + "/Materials"))
                AssetDatabase.CreateFolder(folder, "Materials");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            setup?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Mesh FirstMesh(string path)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Mesh m)
                    return m;
            return null;
        }

        /// <summary>
        /// The camera (eye and target, six curves). Keyed bakes carry their slopes; sampled bakes get slopes from their neighbours and keep
        /// only the samples needed to stay within <see cref="CameraTolerance"/> of every sample (fast moves keep more).
        /// </summary>
        static AnimationCurve[] Camera(Bake bake)
        {
            var t = bake.cameraT;
            var v = bake.cameraV;
            var m = bake.cameraM;
            if (m == null || m.Length != v.Length)
            {
                m = new float[v.Length];
                for (int i = 0; i < t.Length; i++)
                {
                    int a = Mathf.Max(i - 1, 0), b = Mathf.Min(i + 1, t.Length - 1);
                    for (int c = 0; c < 6; c++)
                        m[i * 6 + c] = (v[b * 6 + c] - v[a * 6 + c]) / Mathf.Max(t[b] - t[a], 1e-6f);
                }
                var keep = new System.Collections.Generic.List<int> { 0 };
                for (int k = 0; k < t.Length - 1;)
                {
                    int j = k + 1;
                    while (j + 1 < t.Length && j + 1 - k <= 10 && Fits(t, v, m, k, j + 1))
                        j++;
                    keep.Add(j);
                    k = j;
                }
                var tt = new float[keep.Count];
                var vv = new float[keep.Count * 6];
                var mm = new float[keep.Count * 6];
                for (int k = 0; k < keep.Count; k++)
                {
                    tt[k] = t[keep[k]];
                    Array.Copy(v, keep[k] * 6, vv, k * 6, 6);
                    Array.Copy(m, keep[k] * 6, mm, k * 6, 6);
                }
                t = tt;
                v = vv;
                m = mm;
            }
            var curves = new AnimationCurve[6];
            for (int c = 0; c < 6; c++)
                curves[c] = Hermite(t, v, m, 6, c);
            return curves;
        }

        /// <summary>Whether one Hermite span from sample k to j passes within the tolerance of every sample between them.</summary>
        static bool Fits(float[] t, float[] v, float[] m, int k, int j)
        {
            float h = t[j] - t[k];
            for (int i = k + 1; i < j; i++)
            {
                float s = (t[i] - t[k]) / h, s2 = s * s, s3 = s2 * s;
                float h00 = 2 * s3 - 3 * s2 + 1, h10 = s3 - 2 * s2 + s, h01 = -2 * s3 + 3 * s2, h11 = s3 - s2;
                for (int c = 0; c < 6; c++)
                {
                    float p = h00 * v[k * 6 + c] + h10 * h * m[k * 6 + c] + h01 * v[j * 6 + c] + h11 * h * m[j * 6 + c];
                    if (Mathf.Abs(p - v[i * 6 + c]) > CameraTolerance)
                        return false;
                }
            }
            return true;
        }

        static AnimationCurve Hermite(float[] t, float[] v, float[] m, int stride, int index)
        {
            var keys = new Keyframe[t.Length];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = new Keyframe(t[i], v[i * stride + index], m[i * stride + index], m[i * stride + index]);
            return new AnimationCurve(keys);
        }

        static Vector3 V(float[] a, int i) => new Vector3(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);

        static Vector3[] Vectors(float[] flat)
        {
            var r = new Vector3[flat.Length / 3];
            for (int i = 0; i < r.Length; i++)
                r[i] = V(flat, i);
            return r;
        }
    }
}
