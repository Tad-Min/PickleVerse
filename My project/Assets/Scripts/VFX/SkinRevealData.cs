// Mục đích tệp: dữ liệu màn trình diễn khi mở xem một skin vợt (đường bay, dòng thời gian, tài nguyên).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace PickleVerse.VFX
{
    /// <summary>Which reveal plays the data (each kind has its own actors on top of <see cref="SkinReveal"/>).</summary>
    public enum RevealKind
    {
        DragonRuby,
        BluePhoenix,
    }

    /// <summary>
    /// A skin reveal, baked from the approved Blender demo (ArtSource/VFX/&lt;Skin&gt;/Reveal): the flight path of its spirit, every eased
    /// channel of the timeline, the camera and the assets it uses. Loaded on demand from Resources/VFX/Reveals/&lt;skin id&gt; when that skin
    /// is inspected. Stage space: metres of the real paddle, x right, y up, z away from the camera, origin on the floor below the paddle.
    /// </summary>
    public sealed class SkinRevealData : ScriptableObject
    {
        public const string ResourceFolder = "VFX/Reveals/";

        [Serializable]
        public struct Channel
        {
            public string name;
            public AnimationCurve curve;
        }

        /// <summary>A sound played once at a time of the reveal, optionally fading out over a window.</summary>
        [Serializable]
        public struct SoundCue
        {
            public AudioClip clip;
            public float time, volume;
            [Tooltip("Fade out between these times (no fade when equal).")]
            public float fadeFrom, fadeTo;
        }

        public string skinId = "paddle.dragonruby";
        public RevealKind kind;

        [Header("Timeline (s)")]
        public float length = 10;
        [Tooltip("Dragon: the roar. Phoenix: the scream.")]
        public float roarTime = 5.15f;
        [Tooltip("The spirit's head enters the paddle face.")]
        public float entryTime = 6.55f;
        [Tooltip("Dragon: the tail is in and the face lights up. Phoenix: the ring of fire flares.")]
        public float manifestTime = 7.1f;
        [Tooltip("Phoenix: the egg bursts.")]
        public float burstTime;
        public float spinFrom = 8.3f;
        public float[] shockTimes = Array.Empty<float>();
        [Tooltip("Seconds at the end that blend the camera and the paddle back to the default detail view.")]
        public float handBack = 1.2f;

        [Header("Stage (m)")]
        public float paddleCentre = .506f;
        public float faceCentre = .285f;
        [Tooltip("Paddle turn toward the camera during the reveal (rad, Blender sense).")]
        public float restYaw = .2618f;
        [Tooltip("Dragon: where it breaks through the floor. Phoenix: where the egg stands.")]
        public Vector3 floorPoint;
        public Vector3 entryPoint;

        [Header("Phoenix egg")]
        public float eggHeight = .30f;
        public float eggRadius = .105f;
        [Tooltip("Heartbeats: x time, y strength.")]
        public Vector2[] beats = Array.Empty<Vector2>();

        [Header("Spirit (dragon or phoenix)")]
        [FormerlySerializedAs("dragonScale")] public float spiritScale = .55f;
        public float bodyLength = 1.98f;
        [Tooltip("Arc of the head when it leaves the floor (dragon) or the egg (phoenix).")]
        public float floorArc;
        public float entryArc, pathStep = .01f;
        public Vector3[] pathPosition = Array.Empty<Vector3>(), pathForward = Array.Empty<Vector3>(), pathBack = Array.Empty<Vector3>(), pathSide = Array.Empty<Vector3>();
        [Tooltip("Arc length of the head along the path over time.")]
        public AnimationCurve head = new AnimationCurve();
        [Tooltip("Camera x, y, z, target x, y, z in stage metres.")]
        public AnimationCurve[] camera = new AnimationCurve[6];
        public Channel[] channels = Array.Empty<Channel>();

        [Header("Assets")]
        [FormerlySerializedAs("dragonMesh")] public Mesh spiritMesh;
        [FormerlySerializedAs("dragon")] public Material spirit;
        public Material flame, blackFlame, ember, spark, puff, smoke, glow, ring, egg;
        public SoundCue[] sounds = Array.Empty<SoundCue>();

        /// <summary>The curve of a channel, or null.</summary>
        public AnimationCurve Curve(string name)
        {
            foreach (var c in channels)
                if (c.name == name)
                    return c.curve;
            return null;
        }

        /// <summary>Position of a point on the path (stage metres); before the start the path continues straight.</summary>
        public Vector3 PathPoint(float arc, out Vector3 forward, out Vector3 back, out Vector3 side)
        {
            int n = pathPosition.Length;
            float f = arc / pathStep;
            int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, n - 2);
            float u = Mathf.Clamp01(f - i);
            forward = Vector3.Lerp(pathForward[i], pathForward[i + 1], u);
            back = Vector3.Lerp(pathBack[i], pathBack[i + 1], u);
            side = Vector3.Lerp(pathSide[i], pathSide[i + 1], u);
            return Vector3.Lerp(pathPosition[i], pathPosition[i + 1], u) + pathForward[0] * (Mathf.Min(f, 0) * pathStep);
        }
    }
}
