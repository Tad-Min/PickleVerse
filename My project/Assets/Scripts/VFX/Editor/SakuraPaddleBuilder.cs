// Mục đích tệp: công cụ dựng vợt Sakura (vật liệu, prefab cửa hàng/thi đấu/replay, thumbnail, mục catalog).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.IO;
using System.Linq;
using PickleVerse.Shop;
using UnityEditor;
using UnityEngine;

namespace PickleVerse.VFX.Editor
{
    /// <summary>
    /// Assembles the Sakura paddle from its Blender export (ArtSource/Paddles/Sakura): textures, materials, the shop, match and replay
    /// prefabs, and its offer in the shop catalogue. Menu: PickleVerse/Shop/Rebuild Sakura paddle.
    /// The offer is only the game's copy: the shop sells it once an admin publishes it (web admin, shop items).
    /// </summary>
    public static class SakuraPaddleBuilder
    {
        public const string Id = "paddle.sakura";
        const string Models = "Assets/Models/Paddle/Sakura", Materials = "Assets/ShopContent/Materials", Prefabs = "Assets/ShopContent/Prefabs",
            Thumbnail = "Assets/ShopContent/Thumbnails/paddle.sakura.png", Replay = "Assets/Resources/ReplayEquipment/paddle.sakura.prefab",
            CatalogPath = "Assets/Resources/Shop/Shop Catalog.asset";
        /// <summary>Height of the model in metres and of every shop model in preview units.</summary>
        const float ModelHeight = .4118f, PreviewHeight = 2f;
        /// <summary>The Blender front (-y) arrives as +z; the shop camera looks along +z, so the paddle turns to face it.</summary>
        const float FrontYaw = 180;
        public const string Description = "Cây anh đào nở rộ chạm nổi trên mặt vợt, trăng tròn và núi tuyết giữa sóng mây xanh hồng. Khung hồng bóng, cán quấn lụa hồng trắng điểm hoa nhỏ, chuôi kết chùm hoa anh đào.";
        public const string EffectTitle = "ANH ĐÀO THEO GIÓ";
        public const string EffectDetails = "Đánh trúng bóng, một làn hoa anh đào bung ra cùng ánh sáng hồng tại điểm chạm.\n" +
            "Bóng phát sáng hồng, kéo theo dải sáng hồng; cánh hoa rơi sau đuôi bóng, xoay và chao nhẹ rồi rơi xuống sân.\n" +
            "Khi mở xem vợt trong Cửa hàng hoặc Bộ sưu tập: cây anh đào trên mỏm đá rụng hoa thành lốc xoáy, vợt hiện ra trong lốc.\n" +
            "Chỉ xuất hiện sau cú đánh của người cầm vợt này, khi thi đấu và luyện tập. Đối thủ đánh trả, bóng trở về vệt thường.";

        /// <summary>Build the Sakura paddle: materials, prefabs, thumbnail and offer.</summary>
        [MenuItem("PickleVerse/Shop/Rebuild Sakura paddle")]
        public static string Build()
        {
            var face = Material("Sakura Face", "Face");
            var grip = Material("Sakura Grip", "Grip");
            var model = Model();
            var preview = Preview(model, face, grip);
            var gameplay = Gameplay(preview);
            SaveReplay(gameplay);
            var sprite = ThumbnailSprite();
            Offer(preview, gameplay, sprite);
            AssetDatabase.SaveAssets();
            return "Sakura: " + AssetDatabase.GetAssetPath(preview) + ", thumbnail " + (sprite ? "ok" : "missing");
        }

        /// <summary>The paddle, its ball effect and its shop reveal in one go (batch: -executeMethod ...SakuraPaddleBuilder.BuildWithEffect).</summary>
        [MenuItem("PickleVerse/Shop/Rebuild Sakura paddle, effect and reveal")]
        public static void BuildWithEffect()
        {
            Debug.Log("[Sakura] " + Build());
            Debug.Log("[Sakura] " + PaddleSkinVfxBuilder.BuildSakuraEffect());
            Debug.Log("[Sakura] " + SkinRevealBuilder.Build(RevealKind.Sakura));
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

        /// <summary>The face or grip material on the Sakura paddle shader.</summary>
        static Material Material(string name, string part)
        {
            string path = Materials + "/" + name + ".mat";
            var shader = Shader.Find("PickleVerse/Paddle/Sakura");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            // the face carries the painting (2048); the wrap repeats small patterns, so the grip set is enough at 1024
            int size = part == "Face" ? 2048 : 1024;
            material.SetTexture("_BaseMap", Texture("T_Sakura_" + part + "_BaseColor", false, false, size));
            material.SetTexture("_BumpMap", Texture("T_Sakura_" + part + "_Normal", true, true, size));
            material.SetTexture("_MaskMap", Texture("T_Sakura_" + part + "_Mask", false, true, 1024));
            material.SetFloat("_BumpScale", 1);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The paddle model: geometry only, compressed.</summary>
        static GameObject Model()
        {
            string path = Models + "/SakuraPaddle.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.meshCompression == ModelImporterMeshCompression.Low && importer.materialImportMode == ModelImporterMaterialImportMode.None &&
                !importer.importAnimation && !importer.isReadable && importer.importTangents == ModelImporterTangents.CalculateMikk)
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            importer.meshCompression = ModelImporterMeshCompression.Low;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = importer.importLights = importer.importBlendShapes = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.isReadable = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>Upright, centred, two units tall, painted front and blossom pommel towards the shop camera.</summary>
        static GameObject Preview(GameObject model, Material face, Material grip)
        {
            var root = new GameObject("Sakura");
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
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/Sakura.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Same fit as the other skins: the head covers the standard contact surface and the grip sits in the hand.</summary>
        static GameObject Gameplay(GameObject preview)
        {
            var root = new GameObject("SAKURAGameplay");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(preview, root.transform);
            instance.transform.localScale = Vector3.one * 1.21f;
            instance.transform.localPosition = new Vector3(0, 0, -.12f);
            instance.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/SAKURAGameplay.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Save the replay.</summary>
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
            offer.title = "SAKURA";
            offer.collection = "ELITE COLLECTION";
            offer.description = Description;
            offer.tokenpadPrice = 0;
            offer.elitePrice = 850;
            offer.gemstone = true;
            offer.releaseOrder = 5;
            offer.previewPrefab = preview;
            offer.gameplayPrefab = gameplay;
            offer.thumbnail = sprite;
            offer.effectTitle = EffectTitle;
            offer.effectDetails = EffectDetails;
            EditorUtility.SetDirty(catalog);
        }
    }
}
