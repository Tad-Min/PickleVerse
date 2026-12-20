using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using PickleVerse.Multiplayer;
using PickleVerse.Multiplayer.Services;
using PickleVerse.LocalMatch;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;
using PlayMode = PickleVerse.Multiplayer.PlayMode;

namespace PickleVerse.EditorTools
{
    public static class PlayMultiplayerIntegration
    {
        const string Folder = "Assets/Prefabs/Multiplayer/BotMatch";
        /// <summary>Synchronize the court and players.</summary>
        [MenuItem("PickleVerse/Multiplayer/Sync court and players from BotMatch")]
        public static void SyncCourtAndPlayers()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var active = SceneManager.GetActiveScene();
            bool sourceWasLoaded = SceneManager.GetSceneByPath("Assets/Scenes/BotMatch.unity").isLoaded;
            bool courtWasLoaded = SceneManager.GetSceneByPath(MultiplayerSceneConfiguration.CourtPath).isLoaded;
            var source = Open("Assets/Scenes/BotMatch.unity");
            var court = Open(MultiplayerSceneConfiguration.CourtPath);
            string backup = "Temp/MultiplayerCourtSync/" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Directory.CreateDirectory(backup);
            EditorSceneManager.SaveScene(court, backup + "/MultiplayerCourt.unity", true);
            foreach (var path in new[] { Folder + "/FemaleActor.prefab", Folder + "/MaleActor.prefab", Folder + "/BallVisual.prefab", Folder + "/IncomingLanding.prefab", Folder + "/ShotAim.prefab", "Assets/Resources/MultiplayerSettings.asset" })
                if (File.Exists(path)) File.Copy(path, backup + "/" + Path.GetFileName(path));
            try
            {
                var bot = source.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BotMatch>(true)).Single();
                var settings = AssetDatabase.LoadAssetAtPath<MultiplayerSettings>("Assets/Resources/MultiplayerSettings.asset");
                settings.femaleActorPrefab = SaveActor(bot.human, "FemaleActor");
                settings.maleActorPrefab = SaveActor(bot.bot, "MaleActor");
                settings.ballVisualPrefab = SaveObject(bot.ball.gameObject, "BallVisual");
                settings.landingMarkerPrefab = bot.landingMarker ? SaveObject(bot.landingMarker.gameObject, "IncomingLanding") : null;
                settings.aimMarkerPrefab = bot.aimMarker ? SaveObject(bot.aimMarker.gameObject, "ShotAim") : null;
                settings.contactAssistRadius = bot.contactAssistRadius;
                var camera = source.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MatchCamera>(true)).Single();
                settings.cameraHeight = camera.height; settings.cameraDistance = camera.followDistance;
                settings.cameraPitch = camera.pitch; settings.cameraFieldOfView = camera.fieldOfView;
                if (bot.ballTrail) settings.trailMaterial = bot.ballTrail.sharedMaterial;
                EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings);
                SyncEnvironment(source, court);
                EditorSceneManager.MarkSceneDirty(court); EditorSceneManager.SaveScene(court);
                Debug.Log("MultiplayerCourt environment, actors and ball synchronized from BotMatch. Backup: " + backup);
            }
            finally
            {
                if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
                if (!sourceWasLoaded) EditorSceneManager.CloseScene(source, true);
                if (!courtWasLoaded) EditorSceneManager.CloseScene(court, true);
            }
        }

        /// <summary>Synchronize the environment.</summary>
        static void SyncEnvironment(Scene source, Scene court)
        {
            SceneManager.SetActiveScene(source);
            var renderProperties = typeof(RenderSettings).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .Where(p => p.CanRead && p.CanWrite && p.Name != "sun" && p.Name != "customReflection" &&
                    !p.IsDefined(typeof(ObsoleteAttribute), true) && p.GetIndexParameters().Length == 0)
                .Select(p => (property: p, value: p.GetValue(null))).ToArray();
            var sourceCamera = source.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MatchCamera>(true)).Single().GetComponent<Camera>();
            var lighting = source.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MatchEnvironmentLighting>(true)).SingleOrDefault();
            SceneManager.SetActiveScene(court);
            var previous = court.GetRootGameObjects().SingleOrDefault(g => g.name == "BotMatchArena");
            if (previous) Object.DestroyImmediate(previous);
            var arena = new GameObject("BotMatchArena"); SceneManager.MoveGameObjectToScene(arena, court);
            var objects = new Dictionary<Object, Object>();
            foreach (var root in source.GetRootGameObjects().Where(g => g.name == "Arena" || g.GetComponent<Light>()))
            {
                var clone = Object.Instantiate(root, arena.transform); clone.name = root.name;
                var originals = root.GetComponentsInChildren<Transform>(true);
                var copies = clone.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < originals.Length; i++)
                {
                    objects[originals[i].gameObject] = copies[i].gameObject;
                    var components = originals[i].GetComponents<Component>();
                    var copied = copies[i].GetComponents<Component>();
                    for (int j = 0; j < components.Length; j++) if (components[j]) objects[components[j]] = copied[j];
                }
            }
            // Ball flight and faults are simulated by NetworkMatch, independently of PhysX.
            foreach (var collider in arena.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var property in renderProperties) property.property.SetValue(null, property.value);
            var camera = court.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).First(c => c.gameObject.activeInHierarchy);
            EditorUtility.CopySerialized(sourceCamera, camera);
            camera.transform.SetPositionAndRotation(sourceCamera.transform.position, sourceCamera.transform.rotation);
            objects[sourceCamera] = camera;
            if (lighting)
            {
                var target = arena.AddComponent<MatchEnvironmentLighting>();
                EditorUtility.CopySerialized(lighting, target);
                target.matchCamera = camera;
                target.sun = lighting.sun && objects.TryGetValue(lighting.sun, out var sun) ? (Light)sun : null;
                target.floodlights = lighting.floodlights?.Select(l => l && objects.TryGetValue(l, out var copy) ? (Light)copy : null).ToArray();
                target.lampFaces = lighting.lampFaces?.Select(r => r && objects.TryGetValue(r, out var copy) ? (Renderer)copy : null).ToArray();
                // Every peer uses the scene's authored mode; BotMatch preferences are local.
                target.useLocalLaunchSettings = false;
                target.Apply(target.selectedNight);
            }
            else RenderSettings.sun = arena.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.type == LightType.Directional);
        }

        /// <summary>Integrate the play multiplayer integration and save the scene.</summary>
        [MenuItem("PickleVerse/Multiplayer/Integrate PlayMultiplayer and BotMatch")]
        public static void Integrate()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            Directory.CreateDirectory("Temp/MultiplayerUpgrade");
            var room = Open(MultiplayerSceneConfiguration.RoomPath);
            if (!File.Exists("Temp/MultiplayerUpgrade/PlayMultiplayer-before.unity")) EditorSceneManager.SaveScene(room, "Temp/MultiplayerUpgrade/PlayMultiplayer-before.unity", true);
            var botScene = Open("Assets/Scenes/BotMatch.unity");
            var bot = botScene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BotMatch>(true)).Single();
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            var settings = AssetDatabase.LoadAssetAtPath<MultiplayerSettings>("Assets/Resources/MultiplayerSettings.asset");
            settings.femaleActorPrefab = SaveActor(bot.human, "FemaleActor");
            settings.maleActorPrefab = SaveActor(bot.bot, "MaleActor");
            settings.ballVisualPrefab = SaveObject(bot.ball.gameObject, "BallVisual");
            settings.contactAssistRadius = bot.contactAssistRadius;
            var camera = botScene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MatchCamera>(true)).Single();
            settings.cameraHeight = camera.height; settings.cameraDistance = camera.followDistance;
            settings.cameraPitch = camera.pitch; settings.cameraFieldOfView = camera.fieldOfView;
            EditorUtility.SetDirty(settings);
            IntegrateCourt(botScene, bot);
            EditorSceneManager.CloseScene(botScene, true);
            ConfigureBuildScenes(); WireMenu();
            EditorSceneManager.SaveScene(room); AssetDatabase.SaveAssets();
            SceneManager.SetActiveScene(room);
            Debug.Log("BotMatch actors/court shared; multiplayer build scenes synchronized.");
        }
        /// <summary>Open the path.</summary>
        static Scene Open(string path)
        { var scene = SceneManager.GetSceneByPath(path); return scene.IsValid() && scene.isLoaded ? scene : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); }
        /// <summary>Find the root.</summary>
        static T Find<T>(Transform root, string path) where T : Component
        { var t = root.Find(path); if (!t || !t.GetComponent<T>()) throw new InvalidOperationException("Missing " + path + " / " + typeof(T).Name); return t.GetComponent<T>(); }
        /// <summary>Clear the calls.</summary>
        static void ClearCalls(UnityEngine.UI.Button button)
        { if (!button) return; while (button.onClick.GetPersistentEventCount() > 0) UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick, 0); }
        /// <summary>Save the actor.</summary>
        static GameObject SaveActor(MatchActor actor, string name)
        {
            var clone = Object.Instantiate(actor.gameObject); clone.name = name;
            clone.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var result = PrefabUtility.SaveAsPrefabAsset(clone, Folder + "/" + name + ".prefab"); Object.DestroyImmediate(clone); return result;
        }
        /// <summary>Save the object.</summary>
        static GameObject SaveObject(GameObject source, string name)
        {
            var clone = Object.Instantiate(source); clone.name = name; clone.transform.position = Vector3.zero;
            var result = PrefabUtility.SaveAsPrefabAsset(clone, Folder + "/" + name + ".prefab"); Object.DestroyImmediate(clone); return result;
        }
        /// <summary>Integrate the court.</summary>
        static void IntegrateCourt(Scene source, BotMatch bot)
        {
            var court = Open(MultiplayerSceneConfiguration.CourtPath);
            if (!File.Exists("Temp/MultiplayerUpgrade/MultiplayerCourt-before.unity")) EditorSceneManager.SaveScene(court, "Temp/MultiplayerUpgrade/MultiplayerCourt-before.unity", true);
            SceneManager.SetActiveScene(court);
            foreach (var root in court.GetRootGameObjects())
            {
                if (root.GetComponent<Camera>() || root.GetComponent<EventSystem>() || root.GetComponent<CourtBootstrap>() || root.name=="BotMatchArena" || root.name=="BotMatchHUD") continue;
                root.SetActive(false);
            }
            SyncEnvironment(source, court);
            EditorSceneManager.SaveScene(court); EditorSceneManager.CloseScene(court, true);
        }
        /// <summary>Configure the build scenes.</summary>
        public static void ConfigureBuildScenes()
        {
            var required = new[] { MultiplayerSceneConfiguration.RoomPath, MultiplayerSceneConfiguration.CourtPath, "Assets/Scenes/UI/Menu.unity", "Assets/Scenes/BotMatch.unity", "Assets/Scenes/UI/Settings.unity", "Assets/Scenes/UI/ModeSelection.unity" };
            var paths = required.Concat(EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path)).Distinct().Where(File.Exists).ToArray();
            var scenes = paths.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>("Assets/Settings/BuildProfiles/MultiplayerWindows.asset");
            if (!profile) throw new InvalidOperationException("Missing MultiplayerWindows profile.");
            profile.overrideGlobalScenes = true; profile.scenes = scenes; EditorUtility.SetDirty(profile);
            BuildProfile.SetActiveBuildProfile(profile);
            MultiplayerSceneSetup.ConfigureScenes();
            PlayerSettings.runInBackground = true;
        }
        /// <summary>Wire the menu.</summary>
        static void WireMenu()
        {
            var scene = Open("Assets/Scenes/UI/Menu.unity");
            var button = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<UnityEngine.UI.Button>(true)).FirstOrDefault(b => b.name == "BtnPlay");
            if (button)
            {
                var handler = button.GetComponent<MenuPlayMultiplayer>() ?? button.gameObject.AddComponent<MenuPlayMultiplayer>();
                ClearCalls(button); UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, handler.Play);
                EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
