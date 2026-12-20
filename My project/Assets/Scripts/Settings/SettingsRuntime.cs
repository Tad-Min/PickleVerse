// Mục đích tệp: thành phần cài đặt thời gian chạy.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PickleVerse.Settings
{
    // Budget the 3D view in pixels rather than treating a high-DPI phone like a desktop GPU.
    public static class MobileRenderPolicy
    {
#if UNITY_EDITOR
        public static bool Preview;
#endif
        public static bool Enabled => Application.isMobilePlatform
#if UNITY_EDITOR
            || Preview
#endif
            ;
        /// <summary>Scale the ceiling.</summary>
        public static float ScaleCeiling(int width, int height)
        {
            return Mathf.Min(1, 1280f / Mathf.Max(1, Mathf.Max(width, height)), 720f / Mathf.Max(1, Mathf.Min(width, height)));
        }
        /// <summary>Calculate the frame rate from the supplied state.</summary>
        public static int FrameRate(int requested) => Enabled ? Mathf.Min(60, requested) : requested;
        /// <summary>Configure the p.</summary>
        public static void Configure(UniversalRenderPipelineAsset p)
        {
            // 2x MSAA resolves on-tile on mobile GPUs; it keeps court lines, fences and the net crisp and
            // drives alpha-to-coverage on leaves. Lower user choices (off) are respected.
            p.msaaSampleCount = Mathf.Clamp(p.msaaSampleCount, 1, 2);
            p.supportsHDR = false;
            p.supportsCameraOpaqueTexture = false;
            SetShadowFeatures(p, false, false);
            p.shadowCascadeCount = 1;
            p.shadowDistance = Mathf.Min(p.shadowDistance, 16);
            p.mainLightShadowmapResolution = Mathf.Min(p.mainLightShadowmapResolution, 1024);
            p.additionalLightsShadowmapResolution = 256;
            // Keep the authored white stadium illumination; only extra shadow passes are removed.
            p.maxAdditionalLightsCount = Mathf.Min(p.maxAdditionalLightsCount, 4);
        }
        /// <summary>Set the shadow features.</summary>
        internal static void SetShadowFeatures(UniversalRenderPipelineAsset p, bool soft, bool additional)
        {
            if (p.supportsSoftShadows == soft && p.supportsAdditionalLightShadows == additional)
                return;
            // Unity 6.6 exposes these flags with internal setters. Only overwrite the runtime copy.
            JsonUtility.FromJsonOverwrite("{\"m_SoftShadowsSupported\":" + (soft ? "true" : "false") + ",\"m_AdditionalLightShadowsSupported\":" + (additional ? "true" : "false") + "}", p);
        }
    }

    public sealed class SettingsRuntime : MonoBehaviour
    {
        public static event System.Action<float, float, float> AudioLevelsChanged;
        public static float EffectsVolume { get; private set; } = 1;
        static SettingsRuntime instance;
        static Object presentationOwner;
        static float presentationScale = 1;
        static int presentationMsaa;
        static bool backgroundThrottle;
        RenderPipelineAsset originalPipeline;
        UniversalRenderPipelineAsset runtimePipeline;
        int originalFps, originalVsync, originalMaximumLOD;
        float originalVolume;

        /// <summary>Reset the settings runtime static state at the start of a new play session and update the instance.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            presentationOwner = null;
            presentationScale = 1;
            presentationMsaa = 0;
            backgroundThrottle = false;
            AudioLevelsChanged = null;
            GameSettings.Reload();
            EffectsVolume = GameSettings.Current.effects;
        }
        /// <summary>Attach the required component for settings runtime.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
#if !UNITY_SERVER
            if (instance)
                return;
            var go = new GameObject("Settings Runtime");
            go.AddComponent<SettingsRuntime>();
            DontDestroyOnLoad(go);
#endif
        }
        /// <summary>Initialize the settings runtime when Unity loads the component and release its Unity objects.</summary>
        void Awake()
        {
            if (instance && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            originalPipeline = QualitySettings.renderPipeline;
            originalFps = Application.targetFrameRate;
            originalVsync = QualitySettings.vSyncCount;
            originalVolume = AudioListener.volume;
            originalMaximumLOD = QualitySettings.maximumLODLevel;
            var source = (originalPipeline ? originalPipeline : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if (source)
            {
                runtimePipeline = Instantiate(source);
                runtimePipeline.name = "PickleVerse User Graphics";
                QualitySettings.renderPipeline = runtimePipeline;
            }
            Apply(GameSettings.Current);
        }
        /// <summary>Apply the data.</summary>
        public static void Apply(SettingsData data)
        {
            PreviewAudio(data);
            ApplyFrameRate(data);
            ApplyGraphics(data);
            DesktopWindow.Apply(data);
        }
        /// <summary>Apply only the volumes, for a slider that is being dragged.</summary>
        public static void PreviewAudio(SettingsData data)
        {
            AudioListener.volume = data.master;
            EffectsVolume = data.effects;
            AudioLevelsChanged?.Invoke(data.master, data.music, data.effects);
        }
        /// <summary>Apply the frame rate.</summary>
        public static void ApplyFrameRate(SettingsData data)
        {
            if (backgroundThrottle)
            {
                // Nothing is visible while minimised: keep the simulation ticking at a low rate instead of full speed.
                Application.targetFrameRate = 15;
                QualitySettings.vSyncCount = 0;
                return;
            }
            Application.targetFrameRate = MobileRenderPolicy.FrameRate(data.fps);
            QualitySettings.vSyncCount = data.vsync && !Application.isMobilePlatform ? 1 : 0;
        }
        /// <summary>Set the background throttle flag.</summary>
        public static void SetBackgroundThrottle(bool minimized)
        {
            if (backgroundThrottle == minimized)
                return;
            backgroundThrottle = minimized;
            ApplyFrameRate(GameSettings.Current);
        }
        /// <summary>Apply the graphics.</summary>
        static void ApplyGraphics(SettingsData data)
        {
            if (!instance || !instance.runtimePipeline)
                return;
            QualitySettings.maximumLODLevel = MobileRenderPolicy.Enabled ? Mathf.Max(1, instance.originalMaximumLOD) : instance.originalMaximumLOD;
            var p = instance.runtimePipeline;
            // Only phones have budgets. A PC draws every scene exactly as the player chose; GraphicsNotice advises one that is too slow.
            bool budget = MobileRenderPolicy.Enabled && presentationOwner;
            p.renderScale = budget ? Mathf.Min(data.renderScale, presentationScale) : data.renderScale;
            p.msaaSampleCount = budget && presentationMsaa > 0 ? Mathf.Min(data.msaa, presentationMsaa) : data.msaa;
            p.shadowDistance = data.shadows ? new[] { 12f, 25f, 45f }[data.graphics] : 0;
            p.mainLightShadowmapResolution = new[] { 1024, 2048, 4096 }[data.graphics];
            p.additionalLightsShadowmapResolution = new[] { 512, 1024, 2048 }[data.graphics];
            if (budget && presentationOwner is MatchRenderBudget)
            {
                p.shadowDistance = Mathf.Min(p.shadowDistance, 30);
                p.mainLightShadowmapResolution = Mathf.Min(p.mainLightShadowmapResolution, 2048);
                // Four authored 512px Y shadow maps fit the 1024px atlas.
                p.additionalLightsShadowmapResolution = Mathf.Min(p.additionalLightsShadowmapResolution, 1024);
            }
            if (MobileRenderPolicy.Enabled)
            {
                p.renderScale = Mathf.Min(p.renderScale, MobileRenderPolicy.ScaleCeiling(Screen.width, Screen.height));
                MobileRenderPolicy.Configure(p);
            }
            else
            {
                var source = (instance.originalPipeline ? instance.originalPipeline : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
                if (source)
                {
                    p.supportsHDR = source.supportsHDR;
                    p.supportsCameraOpaqueTexture = source.supportsCameraOpaqueTexture;
                    MobileRenderPolicy.SetShadowFeatures(p, source.supportsSoftShadows, source.supportsAdditionalLightShadows);
                    p.shadowCascadeCount = source.shadowCascadeCount;
                    p.maxAdditionalLightsCount = source.maxAdditionalLightsCount;
                }
            }
        }
        /// <summary>Lower the 3D view of a phone below the player's setting while the owner shows. A PC keeps the setting.</summary>
        public static void SetPresentationScale(Object owner, float scale, int msaaCeiling = 0)
        {
            if (!owner)
                return;
            presentationOwner = owner;
            presentationScale = Mathf.Clamp(scale, .25f, SettingsData.MaximumRenderScale);
            presentationMsaa = msaaCeiling;
            ApplyGraphics(GameSettings.Current);
        }
        /// <summary>Release the presentation scale.</summary>
        public static void ReleasePresentationScale(Object owner)
        {
            if (presentationOwner != owner)
                return;
            presentationOwner = null;
            presentationMsaa = 0;
            ApplyGraphics(GameSettings.Current);
        }
        /// <summary>Clean up the settings runtime when Unity destroys the component.</summary>
        void OnDestroy()
        {
            if (instance != this)
                return;
            if (QualitySettings.renderPipeline == runtimePipeline)
                QualitySettings.renderPipeline = originalPipeline;
            if (runtimePipeline)
                Destroy(runtimePipeline);
            Application.targetFrameRate = originalFps;
            QualitySettings.vSyncCount = originalVsync;
            AudioListener.volume = originalVolume;
            instance = null;
            QualitySettings.maximumLODLevel = originalMaximumLOD;
        }
    }
}
