using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using PickleVerse.LocalMatch;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit Editor commands only (no menu hooks, no runtime code). Installs the street around the courts: meshes with baked
// day and night colours, baked light textures, materials, the street prefab, both court prefabs and the seated crowd.
// Sources: ArtSource/Stadiums/SanPho (Blender scripts; README there lists the steps that write the export folder).
public static class StreetInstaller
{
    public const string Folder = "Assets/EnvironmentContent/SanPho";
    const string Tex = Folder + "/Textures", Mats = Folder + "/Materials", PrefabPath = Folder + "/SanPho.prefab", MeshPath = Folder + "/SanPhoMeshes.asset";
    static string Export => Environment.GetEnvironmentVariable("PKV_STREET_EXPORT") ?? Path.GetFullPath("../BlenderWork/san_pho/work/xuat");
    static readonly string[] Keys = { "Professional", "LowPoly" };
    // The outdoor court lies almost level with the square; the professional court stands 0.45 m above it.
    static float Lift(string key) => key == "LowPoly" ? .29f : 0;

    // ------------------------------------------------------------------ textures
    /// <summary>Copy the exported pictures into the project and set how each one is imported.</summary>
    public static void Textures()
    {
        Directory.CreateDirectory(Tex);
        foreach (string file in Directory.GetFiles(Path.Combine(Export, "anh")))
        {
            string target = Tex + "/" + Path.GetFileName(file);
            if (!File.Exists(target) || !File.ReadAllBytes(target).SequenceEqual(File.ReadAllBytes(file))) File.Copy(file, target, true);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string path in Directory.GetFiles(Tex).Where(p => !p.EndsWith(".meta")).Select(p => p.Replace('\\', '/'))) Configure(path);
    }

    static void Configure(string path)
    {
        string n = Path.GetFileNameWithoutExtension(path); bool hdr = path.EndsWith(".exr"), normal = n.EndsWith("_N");
        bool table = n.StartsWith("SP_Sky"), linear = hdr || n.StartsWith("SP_CourtMask") || n is "SP_GlassMask" or "SP_Wet" or "SP_Clouds" or "SP_HighClouds" or "SP_Moon" or "SP_Grain";
        bool repeat = n.StartsWith("SP_Tile") || n is "SP_Grain" or "SP_Ripple_N" or "SP_Clouds";
        var t = (TextureImporter)AssetImporter.GetAtPath(path);
        t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.sRGBTexture = !linear && !normal;
        t.alphaSource = n is "SP_Leaves" or "SP_Clouds" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        t.alphaIsTransparency = false;
        t.mipmapEnabled = !table && n is not ("SP_Clouds" or "SP_HighClouds" or "SP_Moon");
        t.mipMapsPreserveCoverage = n == "SP_Leaves"; t.alphaTestReferenceValue = .42f;
        t.isReadable = false; t.npotScale = TextureImporterNPOTScale.None;
        t.wrapModeU = repeat || n.StartsWith("SP_Pano") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.wrapModeV = repeat && n != "SP_Clouds" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.filterMode = table ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.anisoLevel = n.StartsWith("SP_Tile") ? 8 : n.StartsWith("SP_Ground") || n.StartsWith("SP_Colour") ? 4 : 1;
        t.GetSourceTextureWidthAndHeight(out int w, out int h); int size = Mathf.Max(w, h);
        t.maxTextureSize = size; t.textureCompression = TextureImporterCompression.CompressedHQ;
        var pc = t.GetPlatformTextureSettings("Standalone"); pc.name = "Standalone"; pc.overridden = true; pc.maxTextureSize = size;
        pc.format = table ? TextureImporterFormat.RGBAHalf : hdr ? TextureImporterFormat.BC6H : normal ? TextureImporterFormat.BC5 :
            n is "SP_GlassMask" or "SP_Wet" or "SP_Grain" or "SP_Moon" ? TextureImporterFormat.BC4 : n.StartsWith("SP_CourtMask") ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7;
        pc.compressionQuality = 60; t.SetPlatformTextureSettings(pc);
        var a = t.GetPlatformTextureSettings("Android"); a.name = "Android"; a.overridden = true; a.maxTextureSize = table ? size : Mathf.Min(size, n.StartsWith("SP_Colour") || n == "SP_Clouds" ? 2048 : 1024);
        a.format = table ? TextureImporterFormat.RGBAHalf : hdr ? TextureImporterFormat.ASTC_HDR_6x6 : n == "SP_Leaves" ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
        a.compressionQuality = 60; t.SetPlatformTextureSettings(a);
        t.SaveAndReimport();
    }

    static Texture2D T(string n)
    {
        foreach (string e in new[] { ".exr", ".png", ".jpg" }) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "/" + n + e); if (t) return t; }
        throw new Exception("Missing street texture " + n);
    }

    // ------------------------------------------------------------------ materials
    static Material Mat(string name, string shader, Action<Material> setup)
    {
        Directory.CreateDirectory(Mats); string path = Mats + "/" + name + ".mat"; var s = Shader.Find("PickleVerse/Environment/" + shader); if (!s) throw new Exception("Missing shader " + shader);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(s) { name = name }; AssetDatabase.CreateAsset(m, path); }
        m.shader = s; m.renderQueue = -1; setup(m); EditorUtility.SetDirty(m); return m;
    }

    static Dictionary<string, Material> Materials()
    {
        Action<Material> atlas(string k) => m => { m.SetTexture("_BaseMap", T("SP_Colour" + k)); m.SetTexture("_LightDay", T("SP_Light" + k + "_Day")); m.SetTexture("_LightNight", T("SP_Light" + k + "_Night")); m.SetTexture("_GrainMap", T("SP_Grain")); };
        var d = new Dictionary<string, Material>
        {
            ["A0"] = Mat("SP_HousesNorth", "Street Surface", atlas("A")), ["A1"] = Mat("SP_CourtSide", "Street Surface", atlas("B")), ["A2"] = Mat("SP_TempleAndFlats", "Street Surface", atlas("C")),
            ["K"] = Mat("SP_Windows", "Street Surface", m => { m.SetTexture("_BaseMap", T("SP_GlassMask")); m.SetTexture("_LightDay", T("SP_Glass_Day")); m.SetTexture("_LightNight", T("SP_Glass_Night")); m.SetFloat("_Glass", 1); m.EnableKeyword("_STREET_GLASS"); }),
            ["V"] = Mat("SP_SmallThings", "Street Vertex", m => { }),
            ["L"] = Mat("SP_Leaves", "Street Foliage", m => m.SetTexture("_BaseMap", T("SP_Leaves"))),
            ["N"] = Mat("SP_Pond", "Street Water", m => m.SetTexture("_BumpMap", T("SP_Ripple_N"))),
            ["Non"] = Mat("SP_Beams", "Street Beam", m => { }),
        };
        var tiles = new[] { ("SP_Pavement", 3.2f, .4f), ("SP_RedBrick", 4f, .45f), ("SP_TempleYard", 4f, .4f), ("SP_CementTiles", 3f, .5f), ("SP_Asphalt", 4f, .6f), ("SP_Grass", 4f, .02f) };
        for (int i = 0; i < tiles.Length; i++)
        {
            int k = i;
            d["G" + i] = Mat(tiles[i].Item1, "Street Ground", m =>
            {
                m.SetTexture("_BaseMap", T("SP_Tile" + k)); m.SetTexture("_BumpMap", T("SP_Tile" + k + "_N")); m.SetFloat("_TileSize", tiles[k].Item2); m.SetFloat("_Sheen", tiles[k].Item3);
                m.SetTexture("_NearDay", T("SP_GroundNear_Day")); m.SetTexture("_NearNight", T("SP_GroundNear_Night")); m.SetTexture("_FarDay", T("SP_GroundFar_Day")); m.SetTexture("_FarNight", T("SP_GroundFar_Night")); m.SetTexture("_Wet", T("SP_Wet"));
            });
        }
        d["Sky"] = Mat("SP_Sky", "Street Sky", m => { m.SetTexture("_SkyDay", T("SP_Sky_Day")); m.SetTexture("_SkyNight", T("SP_Sky_Night")); m.SetTexture("_Heaps", T("SP_Clouds")); m.SetTexture("_High", T("SP_HighClouds")); m.SetTexture("_Moon", T("SP_Moon")); });
        AssetDatabase.SaveAssets(); return d;
    }

    // ------------------------------------------------------------------ meshes
    static Mesh[] Meshes()
    {
        var list = JArray.Parse(File.ReadAllText(Path.Combine(Export, "luoi.json"))); byte[] raw = File.ReadAllBytes(Path.Combine(Export, "luoi.bin"));
        var store = AssetDatabase.LoadAssetAtPath<StreetMeshes>(MeshPath); if (!store) { store = ScriptableObject.CreateInstance<StreetMeshes>(); AssetDatabase.CreateAsset(store, MeshPath); }
        var old = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().ToDictionary(m => m.name); var result = new List<Mesh>();
        foreach (var e in list)
        {
            string name = (string)e["ten"]; int count = (int)e["dinh"], triangles = (int)e["tam"], at = (int)e["o"];
            float[] read(int n) { var f = new float[n]; Buffer.BlockCopy(raw, at, f, 0, n * 4); at += n * 4; return f; }
            var p = read(count * 3); var cols = ((JArray)e["cot"]).ToDictionary(c => (string)c[0], c => (width: (int)c[1], data: read(count * (int)c[1]))); var index = new int[triangles * 3]; Buffer.BlockCopy(raw, at, index, 0, index.Length * 4);
            var layout = new List<VertexAttributeDescriptor> { new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3) };
            if (cols.ContainsKey("n")) layout.Add(new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4));
            if (cols.ContainsKey("uv")) layout.Add(new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2));
            if (cols.ContainsKey("ngay")) layout.Add(new(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4));
            if (cols.ContainsKey("dem")) layout.Add(new(VertexAttribute.TexCoord2, VertexAttributeFormat.Float16, 4));
            int stride = 12 + (cols.ContainsKey("n") ? 4 : 0) + (cols.ContainsKey("uv") ? 4 : 0) + (cols.ContainsKey("ngay") ? 8 : 0) + (cols.ContainsKey("dem") ? 8 : 0);
            var bytes = new byte[count * stride]; var ms = new BinaryWriter(new MemoryStream(bytes));
            for (int v = 0; v < count; v++)
            {
                for (int k = 0; k < 3; k++) ms.Write(p[v * 3 + k]);
                if (cols.TryGetValue("n", out var n)) { for (int k = 0; k < 3; k++) ms.Write((sbyte)Mathf.RoundToInt(Mathf.Clamp(n.data[v * 3 + k], -1, 1) * 127)); ms.Write((sbyte)0); }
                if (cols.TryGetValue("uv", out var uv)) for (int k = 0; k < 2; k++) ms.Write((ushort)Mathf.RoundToInt(Mathf.Clamp01(uv.data[v * 2 + k]) * 65535));
                foreach (string c in new[] { "ngay", "dem" }) if (cols.TryGetValue(c, out var q)) for (int k = 0; k < 4; k++) ms.Write(Mathf.FloatToHalf(q.data[v * 4 + k]));
            }
            bool isNew = !old.TryGetValue(name, out var mesh); if (isNew) mesh = new Mesh { name = name }; else mesh.Clear(); old.Remove(name);
            mesh.SetVertexBufferParams(count, layout.ToArray()); mesh.SetVertexBufferData(bytes, 0, 0, bytes.Length);
            mesh.indexFormat = count < 65536 ? IndexFormat.UInt16 : IndexFormat.UInt32; mesh.SetIndices(index, MeshTopology.Triangles, 0, true); mesh.RecalculateBounds(); mesh.UploadMeshData(false);
            if (name.StartsWith("L_")) { var b = mesh.bounds; b.Expand(.4f); mesh.bounds = b; }
            var so = new SerializedObject(mesh); so.FindProperty("m_IsReadable").boolValue = false; so.ApplyModifiedPropertiesWithoutUndo();
            if (isNew) AssetDatabase.AddObjectToAsset(mesh, store); EditorUtility.SetDirty(mesh); result.Add(mesh);
        }
        foreach (var m in old.Values) UnityEngine.Object.DestroyImmediate(m, true);
        store.meshes = result.ToArray(); EditorUtility.SetDirty(store); AssetDatabase.SaveAssets(); return store.meshes;
    }

    // ------------------------------------------------------------------ prefabs
    /// <summary>One object per material and part of the street; nothing here casts or receives realtime shadows.</summary>
    static GameObject Street(Mesh[] meshes, Dictionary<string, Material> mats)
    {
        var kinds = JArray.Parse(File.ReadAllText(Path.Combine(Export, "luoi.json"))).ToDictionary(e => (string)e["ten"], e => (string)e["loai"]); var root = new GameObject("San Pho");
        try
        {
            foreach (var mesh in meshes)
            {
                var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(root.transform, false); go.GetComponent<MeshFilter>().sharedMesh = mesh; var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = mats[kinds[mesh.name]]; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    /// <summary>Court surface, lines, net, colliders, anchors and camera limits stay; the old surroundings make way for the street.</summary>
    static string Venue(string key, Material sky, GameObject street)
    {
        string path = "Assets/Resources/Courts/" + key + ".prefab"; var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var e = root.GetComponent<StadiumEnvironment>(); var removed = new List<string>(); var extra = JObject.Parse(File.ReadAllText(Path.Combine(Export, "them.json")));
            foreach (string n in new[] { "Sunset District", "San Pho", "Surrounding Ground", "Floodlight Halos" }) { var t = root.transform.Find(n); if (t) { removed.Add(n); UnityEngine.Object.DestroyImmediate(t.gameObject); } }
            foreach (Transform t in root.transform.Cast<Transform>().Where(t => t.name.StartsWith("Floodlight Pole") || t.name.StartsWith("White LED Fixture")).ToArray()) { removed.Add(t.name); UnityEngine.Object.DestroyImmediate(t.gameObject); }
            var visual = root.transform.Find("Venue Visual");
            if (key == "Professional")
                foreach (var f in visual.GetComponentsInChildren<MeshFilter>(true)) if (f.name.StartsWith("Refined_Venue")) { removed.Add(f.name); UnityEngine.Object.DestroyImmediate(f.gameObject); }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(street, root.transform); go.name = "San Pho"; go.transform.SetAsFirstSibling(); go.transform.localPosition = Vector3.up * Lift(key);
            // Benches and coolers of the street stand on the raised court, and its name boards hang right behind the outdoor
            // court's own one: the outdoor court keeps its own benches and board.
            if (key == "LowPoly") foreach (Transform t in go.transform) if (t.name.EndsWith("_ghe") || t.name.EndsWith("_chu")) t.gameObject.SetActive(false);
            // The realtime floodlights move to the luminaires that stand outside the barrier.
            var heads = extra["den"].Select(h => new Vector3((float)h[0], (float)h[1] + Lift(key), (float)h[2])).ToArray();
            foreach (var l in e.poleLights.Where(l => l))
            {
                var p = l.transform.position; var h = heads.OrderBy(q => Mathf.Sign(q.x) == Mathf.Sign(p.x) && Mathf.Sign(q.z) == Mathf.Sign(p.z) ? 0 : 1).First(); l.transform.position = h;
                l.transform.rotation = Quaternion.LookRotation(new Vector3(h.x * .06f, .4f, h.z * .22f) - h); l.range = 46; l.spotAngle = 74; l.innerSpotAngle = 46;
            }
            // The crowd is lit live: four soft lights stand in for the bulb strings over the stands (on at night only, no shadows).
            foreach (Transform t in root.transform.Cast<Transform>().Where(t => t.name.StartsWith("Stand Light")).ToArray()) UnityEngine.Object.DestroyImmediate(t.gameObject);
            e.standIllumination = new[] { (-1, -4.2f), (-1, 4.2f), (1, -4.2f), (1, 4.2f) }.Select((q, i) =>
            {
                var go2 = new GameObject("Stand Light " + i); go2.transform.SetParent(root.transform, false); go2.transform.localPosition = new Vector3(q.Item1 * 11.2f, 3.1f + Lift(key), q.Item2); var l = go2.AddComponent<Light>();
                l.type = LightType.Point; l.range = 8; l.shadows = LightShadows.None; l.enabled = false; l.intensity = 0; return l;
            }).ToArray();
            e.standNightIntensity = 5;
            e.poleEmitters = Array.Empty<Renderer>(); e.roofEmitters = e.roofEmitters?.Where(r => r).ToArray() ?? Array.Empty<Renderer>(); e.decorEmitters = e.decorEmitters?.Where(r => r).ToArray() ?? Array.Empty<Renderer>();
            e.poleNightIntensity = 150; e.sunShadowMask = T(key == "LowPoly" ? "SP_CourtMaskOutdoor" : "SP_CourtMask"); e.sunMaskSpan = 30; e.sunMaskGroundY = Lift(key) - .45f;
            e.streetSky = sky; e.streetPanoDay = T("SP_Pano_Day"); e.streetPanoNight = T("SP_Pano_Night"); e.streetExposure = new Vector2(.86f, 1.02f);
            e.ApplyNight(0, true); PrefabUtility.SaveAsPrefabAsset(root, path); return key + " removed: " + string.Join(", ", removed);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>Moves the spectators that the game already has onto the new seats, close together near the net.</summary>
    static string Crowd(string key)
    {
        string path = "Assets/Resources/Audience/" + key + ".prefab"; var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var seats = JObject.Parse(File.ReadAllText(Path.Combine(Export, "them.json")))["ghe"].Select(s => (p: new Vector3((float)s[0], (float)s[1] + Lift(key), (float)s[2]), yaw: (float)s[3])).ToArray(); var fans = root.GetComponentsInChildren<AudienceSpectator>(true); var random = new System.Random(key == "Professional" ? 20831 : 20832);
            var chosen = seats.Select(s => (s, rank: random.NextDouble() / (.25 + .75 * Math.Max(0, Math.Cos(s.p.z * .63 + Math.Sign(s.p.x) * 1.9))))).OrderBy(s => s.rank).Take(fans.Length).Select(s => s.s).OrderBy(s => s.p.x).ThenBy(s => s.p.z).ToArray();
            for (int i = 0; i < fans.Length; i++)
            {
                var t = fans[i].transform; var forward = Quaternion.Euler(0, chosen[i].yaw, 0) * Vector3.forward; t.position = chosen[i].p - forward * .045f; t.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0, (float)(random.NextDouble() - .5) * 20, 0);
                bool west = chosen[i].p.x < 0; fans[i].supportedTeam = random.NextDouble() < .23 ? (west ? 1 : 0) : (west ? 0 : 1); PrefabUtility.RecordPrefabInstancePropertyModifications(t); PrefabUtility.RecordPrefabInstancePropertyModifications(fans[i]);
            }
            var stands = root.transform.Find("Authored side bleachers"); if (stands) UnityEngine.Object.DestroyImmediate(stands.gameObject);
            PrefabUtility.SaveAsPrefabAsset(root, path); return key + " " + fans.Length + " spectators on " + seats.Length + " seats";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>Full install; safe to run again after a new export.</summary>
    public static void Install()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit mode only");
        Textures(); var mats = Materials(); var meshes = Meshes(); var street = Street(meshes, mats);
        foreach (string k in Keys) { Debug.Log("STREET " + Venue(k, mats["Sky"], street)); Debug.Log("STREET " + Crowd(k)); }
        // The approved court is matt: under low sun and floodlights a glossy coat turns whole corners white and hides the ball.
        var acrylic = AssetDatabase.LoadAssetAtPath<Material>("Assets/EnvironmentContent/SunsetDistrict/Materials/SD_Acrylic.mat"); acrylic.SetFloat("_Smoothness", .46f); acrylic.SetFloat("_SpecularScale", 0); acrylic.SetColor("_BaseColor", new Color(1.12f, 1.24f, 1.62f).gamma); acrylic.SetColor("_SurroundTint", new Color(.15f, .385f, .47f, 1)); EditorUtility.SetDirty(acrylic);
        AssetDatabase.DeleteAsset(Mats + "/SP_Neighbourhood.mat"); AssetDatabase.SaveAssets(); Debug.Log("STREET installed: " + meshes.Length + " meshes, " + meshes.Sum(m => (long)m.GetIndexCount(0) / 3) + " triangles");
    }

    /// <summary>Command-line entry: install, then quit.</summary>
    public static void InstallAndQuit()
    {
        try { Install(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
