// Mục đích tệp: dựng màn trình diễn Dragon Ruby "Hỏa Long Xuất Thế" (phim, âm thanh của người dùng, cảnh cuối) từ dữ liệu xuất của Blender.
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

namespace PickleVerse.VFX.Editor
{
    /// <summary>
    /// Builds the Dragon Ruby reveal from the film and the user's sound in Assets/VFX/PaddleSkins/DragonRuby/Reveal and the timing of the
    /// Blender scene (ArtSource/VFX/DragonRuby/EpicReveal, export_unity.py): the reveal data and the import settings. Called by
    /// <see cref="SkinRevealBuilder"/>.
    /// </summary>
    static class DragonRubyFilmBuilder
    {
        [Serializable]
        class Bake
        {
            public string skinId;
            public float length, roar, entry, manifest, floorBreaks, paddleRises, blast, room, fadeFrom, fadeTo, handBack, lens, paddleCentre, faceCentre;
            public Channel yaw;
            public float[] cameraT, cameraV;
        }

        [Serializable]
        class Channel
        {
            public string name;
            public float[] t, v;
        }

        public static string Build(string source, string dataPath, string shared, string folder)
        {
            var bake = JsonUtility.FromJson<Bake>(File.ReadAllText(source));
            string film = folder + "/Film/PKV_DragonRuby_Reveal.mp4", sound = folder + "/Audio/SFX_DragonRuby_Reveal.ogg";
            if (AssetImporter.GetAtPath(film) is VideoClipImporter video && (video.importAudio || !video.sRGBClip))
            {
                video.importAudio = false;
                video.sRGBClip = true;
                video.SaveAndReimport();
            }
            SkinRevealBuilder.Sound(sound, AudioClipLoadType.CompressedInMemory, .75f, false);

            var data = AssetDatabase.LoadAssetAtPath<SkinRevealData>(dataPath);
            if (!data)
            {
                data = ScriptableObject.CreateInstance<SkinRevealData>();
                AssetDatabase.CreateAsset(data, dataPath);
            }
            else
            {
                var fresh = ScriptableObject.CreateInstance<SkinRevealData>();
                fresh.name = data.name;
                EditorUtility.CopySerialized(fresh, data);           // nothing of an older reveal stays behind
                UnityEngine.Object.DestroyImmediate(fresh);
            }
            data.skinId = bake.skinId;
            data.kind = RevealKind.DragonRuby;
            data.length = bake.length;
            data.roarTime = bake.roar;
            data.entryTime = bake.entry;
            data.manifestTime = bake.manifest;
            data.spinFrom = bake.length;
            data.handBack = bake.handBack;
            data.paddleCentre = bake.paddleCentre;
            data.faceCentre = bake.faceCentre;
            data.restYaw = bake.yaw.v[0];
            data.entryPoint = new Vector3(0, bake.paddleCentre - .206f + bake.faceCentre, 0);
            data.eggHeight = data.eggRadius = 0;
            data.camera = SkinRevealBuilder.Camera(bake.cameraT, bake.cameraV, null);
            data.channels = new[] { new SkinRevealData.Channel { name = bake.yaw.name, curve = Smooth(bake.yaw.t, bake.yaw.v) } };
            data.film = new FilmStage
            {
                clip = AssetDatabase.LoadAssetAtPath<VideoClip>(film),
                material = SkinRevealBuilder.Material(folder, "M_Reveal_Film", "PickleVerse/VFX/Reveal Film", null),
                fadeFrom = bake.fadeFrom,
                fadeTo = bake.fadeTo,
                lens = bake.lens,
                floorBreaks = bake.floorBreaks,
                paddleRises = bake.paddleRises,
                blast = bake.blast,
                room = bake.room,
            };
            SkinRevealBuilder.SharedMaterials(data);
            data.sounds = new[] { SkinRevealBuilder.Cue(sound, 0, 1) };
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            var clip = data.film.clip;
            return string.Format("Reveal {0}: {1:0.0} s, film {2}, sound {3}", data.skinId, data.length,
                clip ? clip.width + " x " + clip.height + " at " + clip.frameRate.ToString("0.##") + ", " + clip.length.ToString("0.00") + " s" : "missing",
                data.sounds[0].clip ? data.sounds[0].clip.length.ToString("0.00") + " s" : "missing");
        }

        /// <summary>A curve through dense samples, with the slope of their neighbours.</summary>
        static AnimationCurve Smooth(float[] t, float[] v)
        {
            var keys = new Keyframe[t.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                int a = Mathf.Max(i - 1, 0), b = Mathf.Min(i + 1, keys.Length - 1);
                float slope = (v[b] - v[a]) / Mathf.Max(t[b] - t[a], 1e-6f);
                keys[i] = new Keyframe(t[i], v[i], slope, slope);
            }
            return new AnimationCurve(keys);
        }
    }
}
