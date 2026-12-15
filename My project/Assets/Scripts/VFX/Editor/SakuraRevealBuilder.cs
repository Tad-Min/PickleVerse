// Mục đích tệp: dựng màn trình diễn Sakura (cảnh, mesh, vật liệu, dòng thời gian, âm thanh) từ dữ liệu xuất của Blender.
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
    /// Builds the Sakura reveal from the Blender export in ArtSource/VFX/Sakura/Reveal (sakura_export: sakura_reveal.json for the timeline,
    /// shots and staging, sakura_land.bytes for the land meshes) and the textures in Assets/VFX/PaddleSkins/Sakura: mesh assets
    /// (compressed in the build), materials, import settings and the reveal data. Called by <see cref="SkinRevealBuilder"/>.
    /// </summary>
    static class SakuraRevealBuilder
    {
        [Serializable]
        class Bake
        {
            public string skinId;
            public float length, z0, yaw, tg, ts, te, tb, tc, tw, endLens, sunRadius;
            public BakeChannel[] channels;
            public BakeShot[] shots;
            public float[] hero, rootsAt, rock, sun, flowers;
        }

        [Serializable]
        class BakeChannel
        {
            public string name;
            public float[] t, v;
        }

        [Serializable]
        class BakeShot
        {
            public float t0, t1, lens, fstop;
            public float[] e0, e1, g0, g1;
        }

        internal sealed class LandMesh
        {
            public string name;
            public Vector3[] positions, normals;
            public Vector2[] uv;
            public Color32[] colors;
            public int[] triangles;
        }

        public static string Build(string source, string dataPath, string shared, string folder, string intro, string petals)
        {
            var bake = JsonUtility.FromJson<Bake>(File.ReadAllText(source));
            string textures = folder + "/Textures/", models = folder + "/Models/";
            if (!AssetDatabase.IsValidFolder(folder + "/Models"))
                AssetDatabase.CreateFolder(folder, "Models");
            ImportSettings(textures, petals, intro);

            var land = ReadLand(Path.Combine(Path.GetDirectoryName(source), "sakura_land.bytes"));
            Mesh Save(string name, bool tangents)
            {
                var m = land.Find(x => x.name == name) ?? throw new InvalidDataException("Land mesh missing: " + name);
                return SaveMesh(models + "SM_Sakura_" + name + ".asset", m, tangents);
            }

            var data = AssetDatabase.LoadAssetAtPath<SkinRevealData>(dataPath);
            if (!data)
            {
                data = ScriptableObject.CreateInstance<SkinRevealData>();
                AssetDatabase.CreateAsset(data, dataPath);
            }
            data.skinId = bake.skinId;
            data.kind = RevealKind.Sakura;
            data.length = bake.length;
            data.roarTime = bake.te;
            data.entryTime = bake.te;
            data.manifestTime = bake.tb;
            data.burstTime = bake.tb;
            data.spinFrom = bake.length + 10;           // the paddle sways, it does not spin like the preview
            data.shockTimes = Array.Empty<float>();
            data.handBack = .8f;
            data.paddleCentre = bake.z0 + .206f;
            data.restYaw = bake.yaw;
            data.floorPoint = data.entryPoint = Vector3.zero;
            data.pathPosition = data.pathForward = data.pathBack = data.pathSide = Array.Empty<Vector3>();
            data.spiritMesh = null;
            data.spirit = data.flame = data.blackFlame = data.egg = data.smoke = null;
            data.beats = Array.Empty<Vector2>();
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
            // the base camera curves are not used by this kind: the shots below drive the camera
            data.camera = new AnimationCurve[6];
            for (int i = 0; i < 6; i++)
                data.camera[i] = AnimationCurve.Constant(0, bake.length, 0);

            var st = data.sakura ?? new SakuraStage();
            data.sakura = st;
            st.gatherTime = bake.tg;
            st.stormTime = bake.ts;
            st.eyeTime = bake.te;
            st.burstTime = bake.tb;
            st.calmTime = bake.tc;
            st.swapTime = bake.tw;
            st.yaw = bake.yaw;
            st.endLens = bake.endLens;
            st.shots = new SakuraStage.Shot[bake.shots.Length];
            for (int i = 0; i < bake.shots.Length; i++)
            {
                var s = bake.shots[i];
                st.shots[i] = new SakuraStage.Shot
                {
                    start = s.t0, end = s.t1, lens = s.lens,
                    eyeFrom = V(s.e0, 0), eyeTo = V(s.e1, 0), targetFrom = V(s.g0, 0), targetTo = V(s.g1, 0),
                };
            }
            st.hero = V(bake.hero, 0);
            st.rootsAt = V(bake.rootsAt, 0);
            st.rock = V(bake.rock, 0);
            st.sun = V(bake.sun, 0);
            st.sunRadius = bake.sunRadius;
            st.petalSources = new Vector3[bake.flowers.Length / 3];
            for (int i = 0; i < st.petalSources.Length; i++)
                st.petalSources[i] = V(bake.flowers, i);

            st.rockMesh = Save("Rock", true);
            st.woodMesh = Save("Wood", true);
            st.flowerMesh = Save("Flowers", false);
            st.heroMesh = Save("Hero", false);
            st.massMesh = Save("Masses", false);
            st.mountainMeshes = new[] { Save("Fuji", false), Save("RangeFar", false), Save("RangeMid", false), Save("Hills", false) };

            var noise = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "T_Sakura_Noise.png");
            Texture2D T(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(textures + name + ".png");
            const string Land = "PickleVerse/VFX/Sakura Land";
            st.rockMaterial = SkinRevealBuilder.Material(folder, "M_Sakura_Rock", Land, m => Surface(m, "_SK_ROCK", 2, T("T_Sakura_Rock_BaseColor"), T("T_Sakura_Rock_Normal"),
                noise, wrap: .2f, bump: 1.4f));
            st.woodMaterial = SkinRevealBuilder.Material(folder, "M_Sakura_Bark", Land, m => Surface(m, "_SK_BARK", 2, T("T_Sakura_Bark_BaseColor"), T("T_Sakura_Bark_Normal"),
                noise, wrap: .3f, bump: 1));
            st.flowerMaterial = SkinRevealBuilder.Material(folder, "M_Sakura_Flower", Land, m => Surface(m, "_SK_CARD", 0, T("T_Sakura_Flower"), null, noise,
                wrap: .5f, translucency: 1.5f, glow: .12f));
            st.blossomMaterial = SkinRevealBuilder.Material(folder, "M_Sakura_Blossom", Land, m => Surface(m, "_SK_VCOL", 0, null, null, noise,
                wrap: .5f, translucency: .9f, glow: 1));
            st.mountainMaterial = SkinRevealBuilder.Material(folder, "M_Sakura_Mountain", Land, m => Surface(m, "_SK_MOUNTAIN", 0, null, null, noise));
            st.meadowMaterial = SkinRevealBuilder.Material(folder, "M_Sakura_Meadow", Land, m =>
            {
                Surface(m, "_SK_MEADOW", 2, null, null, noise);
                m.SetVector("_Rock", new Vector4(st.rock.x, st.rock.z, 0, 0));
            });
            st.grassMaterial = SkinRevealBuilder.Material(folder, "M_Sakura_Grass", "PickleVerse/VFX/Sakura Grass", m => m.SetFloat("_Translucency", .6f));
            st.skyMaterial = SkinRevealBuilder.Material(folder, "M_Sakura_Sky", "PickleVerse/VFX/Sakura Sky", null);
            st.petalMaterial = SkinRevealBuilder.Material(folder, "M_Sakura_Petal", "PickleVerse/VFX/Sakura Petal", m =>
            {
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(petals));
                m.SetFloat("_Cutoff", .45f);
                m.SetFloat("_Translucency", .9f);
                m.SetFloat("_Glow", 1);
            });
            st.ribbonMaterial = SkinRevealBuilder.Material(folder, "M_Sakura_Ribbon", "PickleVerse/VFX/Sakura Ribbon", m => m.SetFloat("_Intensity", 4));

            // the shared reveal particles and glows (pink sparks, the halo and the burst flash take their colours from the actor)
            data.ember = data.spark = SkinRevealBuilder.Material(shared, "M_Reveal_Ember", "PickleVerse/VFX/Reveal Particle", null);
            data.puff = SkinRevealBuilder.Material(shared, "M_Reveal_Puff", "PickleVerse/VFX/Reveal Particle", null);
            data.glow = data.ring = SkinRevealBuilder.Material(shared, "M_Reveal_Glow", "PickleVerse/VFX/Reveal Glow", null);
            // the user's sound for the whole reveal, from the first frame
            data.sounds = new[] { SkinRevealBuilder.Cue(intro, 0, 1) };

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            int tris = 0;
            foreach (var m in new[] { st.rockMesh, st.woodMesh, st.flowerMesh, st.heroMesh, st.massMesh })
                tris += (int)(m.GetIndexCount(0) / 3);
            foreach (var m in st.mountainMeshes)
                tris += (int)(m.GetIndexCount(0) / 3);
            return string.Format("Reveal {0}: {1} shots, {2} channels, land {3} tris, {4} petal sources, sound {5}", data.skinId, st.shots.Length,
                data.channels.Length, tris, st.petalSources.Length, data.sounds[0].clip ? data.sounds[0].clip.name : "missing");
        }

        static void Surface(Material m, string keyword, int cull, Texture2D color, Texture2D normal, Texture2D noise, float wrap = .2f, float translucency = 0,
            float glow = 0, float bump = 1)
        {
            foreach (var k in new[] { "_SK_ROCK", "_SK_BARK", "_SK_CARD", "_SK_VCOL", "_SK_MEADOW", "_SK_MOUNTAIN" })
                m.DisableKeyword(k);
            m.EnableKeyword(keyword);
            m.SetFloat("_SK", Array.IndexOf(new[] { "_SK_ROCK", "_SK_BARK", "_SK_CARD", "_SK_VCOL", "_SK_MEADOW", "_SK_MOUNTAIN" }, keyword));
            m.SetFloat("_Cull", cull);
            m.SetTexture("_BaseMap", color);
            m.SetTexture("_BumpMap", normal);
            m.SetTexture("_Noise", noise);
            m.SetFloat("_Wrap", wrap);
            m.SetFloat("_Translucency", translucency);
            m.SetFloat("_Glow", glow);
            m.SetFloat("_BumpScale", bump);
            m.SetFloat("_Cutoff", .5f);
            m.enableInstancing = false;
        }

        static Vector3 V(float[] a, int i) => new Vector3(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);

        /// <summary>The land meshes of the export: SKLD, version, count, then per mesh its name, sizes, flags and float arrays.</summary>
        internal static List<LandMesh> ReadLand(string path)
        {
            var list = new List<LandMesh>();
            using var r = new BinaryReader(File.OpenRead(path));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "SKLD" || r.ReadInt32() != 1)
                throw new InvalidDataException("Not a Sakura land export: " + path);
            int count = r.ReadInt32();
            for (int k = 0; k < count; k++)
            {
                var m = new LandMesh { name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())) };
                int nv = r.ReadInt32(), nt = r.ReadInt32(), flags = r.ReadInt32();
                m.positions = Vectors(r, nv);
                m.normals = Vectors(r, nv);
                if ((flags & 1) != 0)
                {
                    m.uv = new Vector2[nv];
                    for (int i = 0; i < nv; i++)
                        m.uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                }
                if ((flags & 2) != 0)
                {
                    m.colors = new Color32[nv];
                    for (int i = 0; i < nv; i++)
                        m.colors[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                }
                m.triangles = new int[nt * 3];
                for (int i = 0; i < m.triangles.Length; i++)
                    m.triangles[i] = (int)r.ReadUInt32();
                list.Add(m);
            }
            return list;
        }

        static Vector3[] Vectors(BinaryReader r, int n)
        {
            var v = new Vector3[n];
            for (int i = 0; i < n; i++)
                v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            return v;
        }

        /// <summary>A mesh asset, kept at its GUID across rebuilds; compressed in the build and not readable at run time.</summary>
        /// <summary>
        /// Save a mesh of the export (compressed, not readable). nearFirst sorts its triangles by depth, nearest the entrance of the scene
        /// (smallest z) first, and keeps that order: one big mesh drawn front to back lets the depth test skip the hidden pixels.
        /// </summary>
        static int[] NearFirst(Vector3[] positions, int[] triangles)
        {
            int n = triangles.Length / 3;
            var depth = new float[n];
            var order = new int[n];
            for (int t = 0; t < n; t++)
            {
                depth[t] = positions[triangles[3 * t]].z + positions[triangles[3 * t + 1]].z + positions[triangles[3 * t + 2]].z;
                order[t] = t;
            }
            System.Array.Sort(depth, order);
            var sorted = new int[triangles.Length];
            for (int t = 0; t < n; t++)
                System.Array.Copy(triangles, 3 * order[t], sorted, 3 * t, 3);
            return sorted;
        }

        internal static Mesh SaveMesh(string path, LandMesh source, bool tangents, bool nearFirst = false)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = !mesh;
            if (created)
                mesh = new Mesh();
            mesh.Clear();
            mesh.name = Path.GetFileNameWithoutExtension(path);
            mesh.indexFormat = source.positions.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = source.positions;
            mesh.normals = source.normals;
            if (source.uv != null)
                mesh.uv = source.uv;
            if (source.colors != null)
                mesh.colors32 = source.colors;
            mesh.triangles = nearFirst ? NearFirst(source.positions, source.triangles) : source.triangles;
            if (tangents && source.uv != null)
                mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (nearFirst)
                mesh.OptimizeReorderVertexBuffer();     // the vertices follow the triangles; the triangle order stays
            else
                mesh.Optimize();
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
            if (created)
                AssetDatabase.CreateAsset(mesh, path);
            var so = new SerializedObject(mesh);
            var readable = so.FindProperty("m_IsReadable");
            if (readable != null)
            {
                readable.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static void ImportSettings(string textures, string petals, string intro)
        {
            Texture(textures + "T_Sakura_Rock_BaseColor.png", false, true, 2048, TextureWrapMode.Clamp, false);
            Texture(textures + "T_Sakura_Rock_Normal.png", true, false, 1024, TextureWrapMode.Clamp, false);
            Texture(textures + "T_Sakura_Bark_BaseColor.png", false, true, 1024, TextureWrapMode.Repeat, false);
            Texture(textures + "T_Sakura_Bark_Normal.png", true, false, 1024, TextureWrapMode.Repeat, false);
            Texture(textures + "T_Sakura_Flower.png", false, true, 512, TextureWrapMode.Clamp, true);
            Texture(textures + "T_Sakura_Noise.png", false, false, 256, TextureWrapMode.Repeat, false);
            Texture(petals, false, true, 512, TextureWrapMode.Clamp, true);
            // the user's stereo sound for the whole reveal: kept stereo, decoded while it plays
            SkinRevealBuilder.Sound(intro, AudioClipLoadType.CompressedInMemory, .5f, false);
        }

        /// <summary>Import settings, applied only when they differ (a reimport is heavy on a small machine).</summary>
        internal static Texture2D Texture(string path, bool normal, bool srgb, int max, TextureWrapMode wrap, bool cutout)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter t))
                throw new FileNotFoundException("Texture missing", path);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var android = t.GetPlatformTextureSettings("Android");
            // keep the alpha of every PNG that has one (cut petals, soft glows, the ribbon, the noise's fourth octave)
            bool alpha = !normal && t.DoesSourceTextureHaveAlpha();
            var alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            bool transparent = alpha && srgb;
            bool same = t.textureType == type && t.sRGBTexture == srgb && t.maxTextureSize == max && t.wrapMode == wrap && t.mipmapEnabled &&
                t.alphaSource == alphaSource && t.alphaIsTransparency == transparent && t.mipMapsPreserveCoverage == cutout &&
                t.textureCompression == TextureImporterCompression.Compressed && android.overridden && android.maxTextureSize == Mathf.Max(max / 2, 128) &&
                t.streamingMipmaps;
            if (same)
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            t.textureType = type;
            t.sRGBTexture = srgb;
            t.maxTextureSize = max;
            t.wrapMode = wrap;
            t.mipmapEnabled = true;
            t.streamingMipmaps = true;
            t.anisoLevel = normal || !cutout ? 4 : 1;
            t.alphaSource = alphaSource;
            t.alphaIsTransparency = transparent;
            t.mipMapsPreserveCoverage = cutout;
            t.alphaTestReferenceValue = .5f;
            t.textureCompression = TextureImporterCompression.Compressed;
            android.overridden = true;
            android.maxTextureSize = Mathf.Max(max / 2, 128);
            android.format = TextureImporterFormat.ASTC_6x6;
            t.SetPlatformTextureSettings(android);
            t.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
