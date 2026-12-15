// Mục đích tệp: công cụ dựng vợt K18 (vật liệu, prefab cửa hàng/thi đấu/replay, thumbnail, mục catalog).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.IO;
using System.Linq;
using PickleVerse.Shop;
using UnityEditor;
using UnityEngine;

namespace PickleVerse.VFX.Editor
{
    /// <summary>
    /// Assembles the K18 paddle from its Blender export (ArtSource/Paddles/K18): textures, materials, the shop, match and replay prefabs,
    /// and its offer in the shop catalogue. Menu: PickleVerse/Shop/Rebuild K18 paddle. The paddle honours the four university years of
    /// class K18 at FPT University. The offer is only the game's copy: the shop sells it once an admin publishes it (web admin, shop items).
    /// </summary>
    public static class K18PaddleBuilder
    {
        public const string Id = "paddle.k18";
        const string Models = "Assets/Models/Paddle/K18", Materials = "Assets/ShopContent/Materials", Prefabs = "Assets/ShopContent/Prefabs",
            Thumbnail = "Assets/ShopContent/Thumbnails/paddle.k18.png", Replay = "Assets/Resources/ReplayEquipment/paddle.k18.prefab",
            CatalogPath = "Assets/Resources/Shop/Shop Catalog.asset";
        /// <summary>Height of the model in metres and of every shop model in preview units.</summary>
        const float ModelHeight = .4118f, PreviewHeight = 2f;
        /// <summary>The Blender front (-y) arrives as +z; the shop camera looks along +z, so the paddle turns to face it.</summary>
        const float FrontYaw = 180;
        public const string Description = "Tri ân bốn năm đại học của khóa K18 tại Trường Đại học FPT. Mặt carbon đen chạm nổi linh vật cóc FPT, chữ K18 " +
            "và đường bo mạch phát sáng cam, xanh lá, xanh dương; viền neon ba màu, cán quấn dây ba màu, đuôi vợt gắn logo FPT.";
        public const string EffectTitle = "BA NGUỒN NĂNG LƯỢNG FPT";
        public const string EffectDetails = "Đánh trúng bóng, một chớp sáng trắng và tia lửa ba màu bung ra tại điểm chạm.\n" +
            "Ba dải sáng cam, xanh lá, xanh dương bện quanh đường bay, uốn lượn rộng dần sau bóng; cuối dải vỡ thành tia sáng rồi tắt dần.\n" +
            "Khi mở xem vợt trong Cửa hàng hoặc Bộ sưu tập: lăng đá thắp 18 ngọn đuốc, tượng cóc FPT thức giấc, vỡ đá và đúc nên chiếc vợt.\n" +
            "Chỉ xuất hiện sau cú đánh của người cầm vợt này, khi thi đấu và luyện tập. Đối thủ đánh trả, bóng trở về vệt thường.";

        /// <summary>Build the K18 paddle: materials, prefabs, thumbnail and offer.</summary>
        [MenuItem("PickleVerse/Shop/Rebuild K18 paddle")]
        public static string Build()
        {
            var face = Material("K18 Face", "Face");
            var grip = Material("K18 Grip", "Grip");
            var model = Model();
            var preview = Preview(model, face, grip);
            var gameplay = Gameplay(preview);
            SaveReplay(gameplay);
            var sprite = ThumbnailSprite();
            Offer(preview, gameplay, sprite);
            AssetDatabase.SaveAssets();
            return "K18: " + AssetDatabase.GetAssetPath(preview) + ", thumbnail " + (sprite ? "ok" : "missing");
        }

        /// <summary>The paddle, its ball effect and its shop reveal in one go (batch: -executeMethod ...K18PaddleBuilder.BuildWithEffect).</summary>
        [MenuItem("PickleVerse/Shop/Rebuild K18 paddle, effect and reveal")]
        public static void BuildWithEffect()
        {
            Debug.Log("[K18] " + Build());
            Debug.Log("[K18] " + PaddleSkinVfxBuilder.BuildK18Effect());
            Debug.Log("[K18] " + SkinRevealBuilder.Build(RevealKind.K18));
        }

        /// <summary>A paddle map with its import settings (reimported only when they differ: a reimport is heavy on a small machine).</summary>
        static Texture2D Texture(string name, bool normal, bool linear, int max)
        {
            string path = Models + "/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var current = importer.GetPlatformTextureSettings("Android");
            if (importer.textureType == (normal ? TextureImporterType.NormalMap : TextureImporterType.Default) && importer.sRGBTexture == (!normal && !linear) &&
                importer.maxTextureSize == max && importer.streamingMipmaps && importer.textureCompression == TextureImporterCompression.CompressedHQ &&
                current.overridden && current.maxTextureSize == max / 2)
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal && !linear;
            importer.alphaSource = linear ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = max;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = max / 2;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// The reveal map: part ids must stay exact, so it is read without filtering or mipmaps and kept uncompressed in two channels
        /// (1024 x 1024 x 2 bytes on every platform).
        /// </summary>
        static Texture2D RevealMap(string name)
        {
            string path = Models + "/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var desktop = importer.GetPlatformTextureSettings("Standalone");
            var android = importer.GetPlatformTextureSettings("Android");
            if (importer.filterMode == FilterMode.Point && !importer.mipmapEnabled && !importer.sRGBTexture && desktop.overridden && desktop.format == TextureImporterFormat.RG16 &&
                android.overridden && android.format == TextureImporterFormat.RG16)
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            foreach (var platform in new[] { "Standalone", "Android" })
            {
                var s = importer.GetPlatformTextureSettings(platform);
                s.overridden = true;
                s.maxTextureSize = 1024;
                s.format = TextureImporterFormat.RG16;
                importer.SetPlatformTextureSettings(s);
            }
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>The face or grip material on the K18 paddle shader.</summary>
        static Material Material(string name, string part)
        {
            string path = Materials + "/" + name + ".mat";
            var shader = Shader.Find("PickleVerse/Paddle/K18");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            // the face carries the toad and the letters (2048); the cords repeat small patterns, so the grip set is enough at 1024
            int size = part == "Face" ? 2048 : 1024;
            material.SetTexture("_BaseMap", Texture("T_K18_" + part + "_BaseColor", false, false, size));
            material.SetTexture("_BumpMap", Texture("T_K18_" + part + "_Normal", true, true, size));
            material.SetTexture("_MaskMap", Texture("T_K18_" + part + "_Mask", false, true, 1024));
            material.SetTexture("_RevealMap", RevealMap("T_K18_" + part + "_Reveal"));
            material.SetFloat("_BumpScale", 1);
            // only the head has the second UV set that lets the relief lie flat while the paddle is still black
            material.SetFloat("_Flatten", part == "Face" ? 1 : 0);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The paddle model: geometry only, compressed; the head keeps its second UV set (where the relief may lie flat).</summary>
        static GameObject Model()
        {
            string path = Models + "/K18Paddle.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.meshCompression == ModelImporterMeshCompression.Low && importer.materialImportMode == ModelImporterMaterialImportMode.None &&
                !importer.importAnimation && !importer.isReadable && importer.importTangents == ModelImporterTangents.CalculateMikk && !importer.generateSecondaryUV)
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            importer.meshCompression = ModelImporterMeshCompression.Low;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = importer.importLights = importer.importBlendShapes = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.generateSecondaryUV = false;
            importer.isReadable = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>Upright, centred, two units tall, the painted front towards the shop camera.</summary>
        static GameObject Preview(GameObject model, Material face, Material grip)
        {
            var root = new GameObject("K18");
            float scale = PreviewHeight / ModelHeight;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var part = new GameObject(filter.name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = new Vector3(0, -PreviewHeight / 2, 0);
                part.transform.localRotation = Quaternion.Euler(0, FrontYaw, 0);
                part.transform.localScale = Vector3.one * scale;
                part.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                part.GetComponent<MeshRenderer>().sharedMaterial = filter.name.Contains("Grip") ? grip : face;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/K18.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Same fit as the other skins: the head covers the standard contact surface and the grip sits in the hand.</summary>
        static GameObject Gameplay(GameObject preview)
        {
            var root = new GameObject("K18Gameplay");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(preview, root.transform);
            instance.transform.localScale = Vector3.one * 1.21f;
            instance.transform.localPosition = new Vector3(0, 0, -.12f);
            instance.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/K18Gameplay.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void SaveReplay(GameObject gameplay)
        {
            var clone = Object.Instantiate(gameplay);
            clone.name = Id;
            PrefabUtility.SaveAsPrefabAsset(clone, Replay);
            Object.DestroyImmediate(clone);
        }

        /// <summary>The shop thumbnail, imported like the other paddles'.</summary>
        static Sprite ThumbnailSprite()
        {
            if (!File.Exists(Thumbnail))
                return null;
            var importer = (TextureImporter)AssetImporter.GetAtPath(Thumbnail);
            var reference = (TextureImporter)AssetImporter.GetAtPath("Assets/ShopContent/Thumbnails/paddle.gemstone.png");
            EditorUtility.CopySerializedIfDifferent(reference, importer);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(Thumbnail).OfType<Sprite>().FirstOrDefault();
        }

        /// <summary>The offer in the shop catalogue (the game's copy; the shop sells it once an admin publishes it).</summary>
        static void Offer(GameObject preview, GameObject gameplay, Sprite sprite)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(CatalogPath);
            var offer = catalog.paddles.FirstOrDefault(p => p.id == Id);
            if (offer == null)
            {
                offer = new PaddleOffer { id = Id };
                catalog.paddles = catalog.paddles.Append(offer).ToArray();
            }
            offer.title = "K18";
            offer.collection = "ELITE COLLECTION";
            offer.description = Description;
            offer.tokenpadPrice = 0;
            offer.elitePrice = 900;
            offer.gemstone = true;
            offer.releaseOrder = 6;
            offer.previewPrefab = preview;
            offer.gameplayPrefab = gameplay;
            offer.thumbnail = sprite;
            offer.effectTitle = EffectTitle;
            offer.effectDetails = EffectDetails;
            EditorUtility.SetDirty(catalog);
        }
    }
}
