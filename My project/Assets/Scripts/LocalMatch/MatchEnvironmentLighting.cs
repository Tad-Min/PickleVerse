// Mục đích tệp: thành phần trận đấu môi trường Lighting.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.Rendering;

namespace PickleVerse.LocalMatch
{
    // The mode-selection scene selects the sky. Points and games keep this choice.
    [DefaultExecutionOrder(-300)]
    public sealed class MatchEnvironmentLighting : MonoBehaviour
    {
        public Material daySky, nightSky;
        public Camera matchCamera;
        public Light sun;
        public Light[] floodlights;
        public Renderer[] lampFaces;
        public Material lampsOff, lampsOn;
        public StadiumEnvironment stadium;
        public bool selectedNight;
        public bool useLocalLaunchSettings = true;
        [Tooltip("Minimum indoor court floodlight level, independent of the shared day/night sky.")]
        [Range(0, 1)]
        public float minimumCourtIllumination;
        public bool IsNight { get; private set; }
        public static readonly Color NightAmbientSky = new Color(.070f, .078f, .090f);
        public static readonly Color NightAmbientEquator = new Color(.050f, .057f, .065f);
        public static readonly Color NightAmbientGround = new Color(.035f, .040f, .045f);

        // Day matches are played at golden hour: a warm sun 21 degrees above the horizon, behind-left of the
        // near-end camera, so faces are lit and long shadows rake across the court. The district's baked
        // ground shadows (StadiumEnvironment.sunShadowMask) were rendered for exactly this direction.
        public static readonly Quaternion GoldenHourSun = Quaternion.Euler(21f, 62f, 0f);
        // Art Bible §03: warm key ("Key nắng chiều" #FFBD85), strong enough that the play area is the brightest,
        // warmest plane under Neutral tonemapping; ambient stays cool so shadows read blue but keep detail.
        public static readonly Color GoldenHourSunColor = new Color(1f, .76f, .54f);
        public const float GoldenHourSunIntensity = 2.25f;
        // Academy arena (no baked district mask): a high, warm skylight through the translucent membrane roof so the court
        // reads as a lit stage, with a cool sky fill and a warm wooden-floor bounce from below.
        public static readonly Quaternion ArenaSkylight = Quaternion.Euler(62f, 35f, 0f);
        public static readonly Color ArenaSkylightColor = new Color(1f, .86f, .70f);
        public const float ArenaSkylightIntensity = 2.0f;
        public static readonly Color ArenaAmbientSky = new Color(.42f, .50f, .66f);
        public static readonly Color ArenaAmbientEquator = new Color(.55f, .47f, .40f);
        public static readonly Color ArenaAmbientGround = new Color(.26f, .21f, .17f);
        public static readonly Color GoldenAmbientSky = new Color(.40f, .47f, .62f);
        public static readonly Color GoldenAmbientEquator = new Color(.58f, .47f, .40f);
        public static readonly Color GoldenAmbientGround = new Color(.22f, .19f, .16f);
        public static readonly Color GoldenHaze = new Color(.80f, .62f, .50f);
        // Street venue: the surroundings carry baked light, so the live light on the court, players and crowd repeats what was
        // measured on the baked pavement beside the court (open sky by day, dusk sky and bulb strings at night).
        public const float StreetSunIntensity = 1.95f;
        public static readonly Color StreetSunColor = new Color(1f, .75f, .50f);
        public static readonly Color StreetDaySky = new Color(.78f, .74f, .94f), StreetDayEquator = new Color(.60f, .53f, .58f), StreetDayGround = new Color(.36f, .28f, .24f);
        public static readonly Color StreetNightSky = new Color(.11f, .15f, .34f), StreetNightEquator = new Color(.12f, .125f, .22f), StreetNightGround = new Color(.07f, .065f, .10f);
        /// <summary>Far enough for the limestone hills behind the street.</summary>
        public const float StreetFarClip = 1100f;
        const float DistrictFarClip = 460f;
        static readonly int SunMaskOnId = Shader.PropertyToID("_PV_SunMaskOn");
        static Material goldenHourSky;
        /// <summary>Procedural golden-hour sky (Resources/Lighting). Falls back to the authored day sky.</summary>
        public static Material GoldenHourSky => goldenHourSky ? goldenHourSky : goldenHourSky = Resources.Load<Material>("Lighting/GoldenHourSky");

        /// <summary>Resolve the scene lighting references needed to apply court lighting.</summary>
        void Awake()
        {
            if (stadium && !GetComponent<PickleVerse.Settings.MatchRenderBudget>())
                gameObject.AddComponent<PickleVerse.Settings.MatchRenderBudget>();
            if (useLocalLaunchSettings)
                selectedNight = BotMatchLaunchSettings.Night;
            Apply(selectedNight);
        }

        /// <summary>Sky light of the street venue for a night weight (0 day, 1 night), shared by matches and the lobby.</summary>
        public static void ApplyStreetAmbient(float night)
        {
            RenderSettings.ambientSkyColor = Color.Lerp(StreetDaySky, StreetNightSky, night);
            RenderSettings.ambientEquatorColor = Color.Lerp(StreetDayEquator, StreetNightEquator, night);
            RenderSettings.ambientGroundColor = Color.Lerp(StreetDayGround, StreetNightGround, night);
        }

        /// <summary>Select the for match.</summary>
        public void SelectForMatch(bool night)
        {
            selectedNight = night;
            Apply(night);
        }

        /// <summary>Apply the night.</summary>
        public void Apply(bool night)
        {
            IsNight = night;
            var golden = GoldenHourSky;
            // The street sky follows the same day/night weight as the street itself.
            RenderSettings.skybox = stadium && stadium.HasStreet ? stadium.streetSky : night ? nightSky : golden ? golden : daySky;
            if (matchCamera)
            {
                matchCamera.clearFlags = CameraClearFlags.Skybox;
                // The surrounding district and skyline reach ~210 m; fog hides everything beyond.
                matchCamera.farClipPlane = Mathf.Max(matchCamera.farClipPlane, stadium && stadium.HasStreet ? StreetFarClip : DistrictFarClip);
            }
            bool arena = stadium && !stadium.sunShadowMask;
            if (sun)
            {
                sun.enabled = !night;
                if (!night)
                {
                    sun.transform.rotation = arena ? ArenaSkylight : GoldenHourSun;
                    sun.useColorTemperature = false;
                    sun.color = arena ? ArenaSkylightColor : GoldenHourSunColor;
                    sun.intensity = arena ? ArenaSkylightIntensity : GoldenHourSunIntensity;
                    sun.shadowStrength = arena ? .7f : .82f;
                    if (stadium && stadium.HasStreet)
                    {
                        sun.color = StreetSunColor;
                        sun.intensity = StreetSunIntensity;
                        sun.shadowStrength = .95f;
                    }
                }
            }
            RenderSettings.sun = night ? null : sun;
            if (floodlights != null)
                foreach (var light in floodlights)
                    if (light)
                    {
                        light.enabled = night;
                        light.color = StadiumEnvironment.FloodlightColor;
                    }
            if (lampFaces != null)
                foreach (var face in lampFaces)
                    if (face && lampsOn && lampsOff)
                        face.sharedMaterial = night ? lampsOn : lampsOff;
            if (stadium)
                stadium.ApplyNight(night ? 1 : 0, true, minimumCourtIllumination);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = night ? NightAmbientSky : arena ? ArenaAmbientSky : GoldenAmbientSky;
            RenderSettings.ambientEquatorColor = night ? NightAmbientEquator : arena ? ArenaAmbientEquator : GoldenAmbientEquator;
            RenderSettings.ambientGroundColor = night ? NightAmbientGround : arena ? ArenaAmbientGround : GoldenAmbientGround;
            if (stadium && stadium.HasStreet)
                ApplyStreetAmbient(night ? 1 : 0);
            RenderSettings.ambientIntensity = 1;
            RenderSettings.reflectionIntensity = night ? .20f : .55f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = night ? new Color(.025f, .040f, .070f) : GoldenHaze;
            RenderSettings.fogStartDistance = night ? 38 : 55;
            // A longer night haze keeps the lit city silhouette visible behind the court.
            RenderSettings.fogEndDistance = night ? 210 : 330;
            // Lamp/window glow, lamp pools and sky reflections were published by stadium.ApplyNight above
            // (shared with the Menu's day/night cycle). The baked golden-hour ground shadows are valid only
            // under this scene's sun, so only the match lighting switches them on.
            if (!stadium)
                StadiumEnvironment.PublishEnvironmentGlobals(null, night ? 1 : 0);
            Shader.SetGlobalFloat(SunMaskOnId, !night && stadium && stadium.sunShadowMask ? 1 : 0);
            if (Application.isPlaying)
                DynamicGI.UpdateEnvironment();
        }
    }
}
