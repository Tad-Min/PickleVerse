// Mục đích tệp: dữ liệu màn trình diễn khi mở xem một skin vợt (đường bay, dòng thời gian, tài nguyên).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Video;

namespace PickleVerse.VFX
{
    /// <summary>Which reveal plays the data (each kind has its own actors on top of <see cref="SkinReveal"/>).</summary>
    public enum RevealKind
    {
        DragonRuby,
        BluePhoenix,
        Sakura,
        K18,
    }

    /// <summary>
    /// What only the Sakura reveal needs: its shots (eye and target move from - to, lens per shot), the land it plays in (meshes and
    /// materials baked from the Blender scene), where the petals come from and the moments of its story. Stage space as in
    /// <see cref="SkinRevealData"/>.
    /// </summary>
    [Serializable]
    public sealed class SakuraStage
    {
        [Serializable]
        public struct Shot
        {
            public float start, end;
            public Vector3 eyeFrom, eyeTo, targetFrom, targetTo;
            [Tooltip("Focal length (mm, 36 mm sensor width).")]
            public float lens;
        }

        [Header("Story (s)")]
        public float gatherTime = 3.2f;
        public float stormTime = 4.6f, eyeTime = 6.9f, burstTime = 8.0f, calmTime = 9.3f;
        [Tooltip("The petals sweep across the lens and the land gives way to the white grid room.")]
        public float swapTime = 11f;
        [Tooltip("Paddle turn toward the camera (rad, Blender sense).")]
        public float yaw = .2618f;
        public Shot[] shots = Array.Empty<Shot>();
        public float endLens = 40;

        [Header("Land (stage m)")]
        public Vector3 hero, rootsAt, rock, sun;
        public float sunRadius = 9;
        [Tooltip("Blossoms the petals leave from.")]
        public Vector3[] petalSources = Array.Empty<Vector3>();
        public Mesh rockMesh, woodMesh, flowerMesh, heroMesh, massMesh;
        public Mesh[] mountainMeshes = Array.Empty<Mesh>();
        public Material rockMaterial, woodMaterial, flowerMaterial, blossomMaterial, mountainMaterial, meadowMaterial, grassMaterial, skyMaterial,
            petalMaterial, ribbonMaterial;
        [Tooltip("Grass blades round the rock and in the meadow in front.")]
        public int grassAroundRock = 9000, grassInFront = 15000;
    }

    /// <summary>
    /// What only the K18 reveal needs ("Lăng Cóc Thức Giấc", ArtSource/VFX/K18/Reveal): the moments of its story, the hall it plays in (the
    /// torches, the lights, the statue's 64 shards), the meshes, the toad's rig and animation and the materials. Stage space as in
    /// <see cref="SkinRevealData"/>; the camera, the paddle and every eased value come as channels.
    /// </summary>
    [Serializable]
    public sealed class K18Stage
    {
        [Header("Story (s)")]
        public float[] torchTimes = Array.Empty<float>();
        public float flyTime = 4.3f, eyesTime = 5.55f, backTime = 6.95f, circuitTime = 7.9f, streamTime = 9f, coreInTime = 10.75f, mediumTime = 11.2f,
            breakTime = 12f, forgeTime = 14.45f, feedTime = 15.4f, closeTime = 16.3f, gripTime = 20.35f, fTime = 21.75f, pTime = 22.1f, tTime = 22.45f,
            coverTime = 22.95f, swapTime = 23.8f;
        [Tooltip("Blender metres per stage metre (the demo's hall was built eight times the paddle's size).")]
        public float pk = 8;
        public float yaw = .2618f;

        [Header("Hall (stage m)")]
        public Vector3 seat, chest, core, eyeLeft, eyeRight, keyLight, keyTarget, warmLight, toadKeyLight;
        public float toadScale = .2375f, eyeRadius = .06f, gravity = 1.2f;
        public Vector3[] torches = Array.Empty<Vector3>(), torchLights = Array.Empty<Vector3>(), triLights = Array.Empty<Vector3>(), eyeLights = Array.Empty<Vector3>(),
            padLights = Array.Empty<Vector3>();
        public int[] torchPair = Array.Empty<int>(), torchSide = Array.Empty<int>();
        public Color[] padColors = Array.Empty<Color>();
        public float[] padPower = Array.Empty<float>();
        [Tooltip("The floor under the flying shards: (z, y) pairs.")]
        public Vector4 floorA, floorB;
        public Vector4[] shardCentre = Array.Empty<Vector4>(), shardVelocity = Array.Empty<Vector4>(), shardAxis = Array.Empty<Vector4>();

        [Header("Meshes")]
        public Mesh floorMesh, masonryMesh, rockMesh, mossMesh, leafMesh, ironMesh, circuitMesh, statueMesh, toadMesh;
        public string[] boneNames = Array.Empty<string>();
        public int[] boneParents = Array.Empty<int>();
        public Vector3[] boneRest = Array.Empty<Vector3>();
        [Tooltip("The toad's animation from the break to the close-up (generic, played by an Animator through a manual playable graph).")]
        public AnimationClip toadClip;
        public float toadClipStart;

        [Header("Materials")]
        public Material floorMaterial, masonryMaterial, rockMaterial, mossMaterial, leafMaterial, ironMaterial, statueMaterial, circuitMaterial,
            spriteMaterial, flameMaterial, energyMaterial, coverMaterial;
        [Tooltip("Body, eyes, headband lettering, shirt logo.")]
        public Material[] toadMaterials = Array.Empty<Material>();
    }

    /// <summary>
    /// What only the Dragon Ruby reveal needs ("Hỏa Long Xuất Thế", ArtSource/VFX/DragonRuby/EpicReveal): the film rendered in Blender and
    /// the moments at which the real room and paddle take over from its last shot. The camera of that shot is <see cref="SkinRevealData.camera"/>.
    /// </summary>
    [Serializable]
    public sealed class FilmStage
    {
        [Tooltip("1920 x 1080, 60 pictures a second, H.264, no sound; graded, so it is shown without the room's own grading.")]
        public VideoClip clip;
        [Tooltip("Shows the film: PickleVerse/VFX/Reveal Film.")]
        public Material material;
        [Tooltip("The film dissolves into the real room between these times (s).")]
        public float fadeFrom = 28.2f, fadeTo = 28.6f;
        [Tooltip("Focal length of the last shot (mm, 36 mm sensor width).")]
        public float lens = 43;
        [Header("Story (s)")]
        public float floorBreaks = 3.6f;
        public float paddleRises = 15.9f, blast = 25.95f, room = 27;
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

        [Header("Dragon Ruby")]
        public FilmStage film = new FilmStage();

        [Header("Sakura")]
        public SakuraStage sakura = new SakuraStage();

        [Header("K18")]
        public K18Stage k18 = new K18Stage();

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
