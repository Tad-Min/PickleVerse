using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using PickleVerse.Multiplayer;
using PickleVerse.Multiplayer.UI;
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
        /// <summary>Synchronize the HUD from bot match.</summary>
        [MenuItem("PickleVerse/Multiplayer/Sync all HUD from BotMatch")]
        public static void SyncHudFromBotMatch()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            var active=SceneManager.GetActiveScene();
            bool sourceLoaded=SceneManager.GetSceneByPath("Assets/Scenes/BotMatch.unity").isLoaded;
            bool courtLoaded=SceneManager.GetSceneByPath(MultiplayerSceneConfiguration.CourtPath).isLoaded;
            var source=Open("Assets/Scenes/BotMatch.unity");var court=Open(MultiplayerSceneConfiguration.CourtPath);
            string backup="Temp/MultiplayerHudSync/"+DateTime.Now.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
            EditorSceneManager.SaveScene(court,backup+"/MultiplayerCourt.unity",true);
            try
            {
                SyncHud(source,court);EditorSceneManager.MarkSceneDirty(court);EditorSceneManager.SaveScene(court);
                ConfigureBuildScenes();AssetDatabase.SaveAssets();
                Debug.Log("All BotMatch HUD synchronized for multiplayer. Backup: "+backup);
            }
            finally
            {
                if(active.IsValid() && active.isLoaded)SceneManager.SetActiveScene(active);
                if(!sourceLoaded)EditorSceneManager.CloseScene(source,true);
                if(!courtLoaded)EditorSceneManager.CloseScene(court,true);
            }
        }
        /// <summary>Synchronize the HUD.</summary>
        static void SyncHud(Scene source,Scene court)
        {
            var original=source.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MatchHud>(true)).Single();
            SceneManager.SetActiveScene(court);
            var canvas=court.GetRootGameObjects().SingleOrDefault(g=>g.name=="BotMatchHUD");
            if(!canvas){canvas=new GameObject("BotMatchHUD",typeof(RectTransform));SceneManager.MoveGameObjectToScene(canvas,court);}
            var ui=canvas.GetComponent<MultiplayerCourtUI>();if(!ui)ui=canvas.AddComponent<MultiplayerCourtUI>();
            var objects=new Dictionary<Object,Object>();
            CopyHudNode(original.transform,canvas.transform,objects);canvas.name="BotMatchHUD";
            objects[original]=ui;
            var camera=court.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).First(c=>c.gameObject.activeInHierarchy);
            canvas.GetComponent<Canvas>().worldCamera=camera;
            var sourceAnnouncements=original.announcements;
            var announcements=canvas.GetComponent<MatchAnnouncements>();if(!announcements)announcements=canvas.AddComponent<MatchAnnouncements>();
            EditorUtility.CopySerialized(sourceAnnouncements,announcements);objects[sourceAnnouncements]=announcements;
            foreach(var component in canvas.GetComponentsInChildren<Component>(true))
            {
                if(!component || component==ui)continue;
                var serialized=new SerializedObject(component);var property=serialized.GetIterator();
                while(property.Next(true))
                {
                    if(property.propertyPath=="m_GameObject" || property.propertyPath=="m_Script")continue;
                    if(property.propertyType!=SerializedPropertyType.ObjectReference || !property.objectReferenceValue)continue;
                    var reference=property.objectReferenceValue;
                    if(objects.TryGetValue(reference,out var mapped))property.objectReferenceValue=mapped;
                    else if(reference is Component c && c.gameObject.scene==source || reference is GameObject g && g.scene==source)property.objectReferenceValue=null;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            canvas.GetComponent<Canvas>().worldCamera=camera;announcements.match=null;
            ui.score=Find<TMP_Text>(canvas.transform,"Scoreboard/Score");ui.status=Find<TMP_Text>(canvas.transform,"RefereeNotice/RefereeText");ui.server=Find<TMP_Text>(canvas.transform,"ServeClock");
            ui.broadcast=canvas.transform.Find("Scoreboard").GetComponent<PickleVerse.Settings.MatchScoreboard>();ui.layout=canvas.GetComponent<PickleVerse.Settings.MatchHudLayout>();
            ui.selection=Find<TMP_Text>(canvas.transform,"TechniqueBar/Selection");ui.timing=Find<TMP_Text>(canvas.transform,"TechniqueBar/ContactFeedback");ui.modeLabel=Find<TMP_Text>(canvas.transform,"Difficulty");
            ui.shotPanel=canvas.transform.Find("TechniqueBar").gameObject;ui.help=canvas.transform.Find("ControlsHelp").gameObject;ui.touchControls=canvas.transform.Find("TouchControls").gameObject;
            ui.modal=canvas.transform.Find("MatchDialog").gameObject;ui.modalTitle=Find<TMP_Text>(canvas.transform,"MatchDialog/Title");ui.modalBody=Find<TMP_Text>(canvas.transform,"MatchDialog/Body");
            ui.resultActions=canvas.transform.Find("MatchResultActions").gameObject;ui.resultSummary=Find<TMP_Text>(canvas.transform,"MatchResultActions/Summary");
            ui.intro=canvas.transform.Find("CinematicIntro").gameObject;ui.introCaption=Find<TMP_Text>(canvas.transform,"CinematicIntro/EntranceCaption");ui.announcements=announcements;
            var oldContinue = canvas.transform.Find("MatchDialog/Continue");
            if (oldContinue) Object.DestroyImmediate(oldContinue.gameObject);
            ui.restartButton=Find<UnityEngine.UI.Button>(canvas.transform,"MatchDialog/Restart");ui.modeButton=Find<UnityEngine.UI.Button>(canvas.transform,"MatchDialog/ChooseMode");
            foreach(var b in canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true))ClearCalls(b);
            // Wire the path.
            void Wire(string path,UnityEngine.Events.UnityAction action){UnityEditor.Events.UnityEventTools.AddPersistentListener(Find<UnityEngine.UI.Button>(canvas.transform,path).onClick,action);}
            Wire("Settings",ui.OpenSettings);Wire("Help",ui.ToggleHelp);Wire("ControlsHelp/CloseHelp",ui.ToggleHelp);
            Wire("MatchDialog/Restart",ui.ReturnToRoom);Wire("MatchDialog/ChooseMode",ui.ChooseMode);
            Wire("MatchResultActions/Replay",ui.ReturnToRoom);Wire("MatchResultActions/ChooseMode",ui.ChooseMode);Wire("CinematicIntro/SkipIntro",ui.SkipIntro);
            var waitButton=Find<UnityEngine.UI.Button>(canvas.transform,"CinematicIntro/SkipIntro");waitButton.interactable=false;
            waitButton.GetComponentInChildren<TMP_Text>().text="Chờ vào sân";
            foreach(var control in canvas.GetComponentsInChildren<TouchControl>(true))control.match=null;
            ui.score.text="<color=#83E6CD>ĐỘI A</color>  0   :   0  <color=#F9BC7A>ĐỘI B</color>\n<size=17>GAME 1    •    Số game thắng 0–0    •    Multiplayer</size>";
            ui.modeLabel.text="Multiplayer";
            Find<TMP_Text>(canvas.transform,"MatchDialog/Restart/Label").text="Về phòng";Find<TMP_Text>(canvas.transform,"MatchResultActions/Replay/Label").text="VỀ PHÒNG";
            ui.modal.SetActive(false);ui.help.SetActive(false);ui.intro.SetActive(false);ui.shotPanel.SetActive(false);ui.resultActions.SetActive(false);ui.touchControls.SetActive(false);announcements.Clear();
            var buttonTemplate=canvas.transform.Find("Settings").GetComponent<UnityEngine.UI.Button>();
            if(!ui.leave){ui.leave=Object.Instantiate(buttonTemplate,canvas.transform);ui.leave.name="Leave";ClearCalls(ui.leave);}
            if(!ui.returnToRoom){ui.returnToRoom=Object.Instantiate(buttonTemplate,canvas.transform);ui.returnToRoom.name="ReturnToRoom";ClearCalls(ui.returnToRoom);}
            foreach(var button in new[]{ui.leave,ui.returnToRoom})
            {
                var rect=(RectTransform)button.transform;rect.anchorMin=rect.anchorMax=Vector2.one;rect.pivot=Vector2.one;rect.anchoredPosition=new Vector2(-15,-188);
                button.GetComponentInChildren<TMP_Text>().text=button==ui.leave?SurrenderText.Button:"Về phòng";
                var cap=button.transform.Find("ShortcutCap");if(cap)cap.gameObject.SetActive(false);
                var symbol = button.GetComponentsInChildren<UnityEngine.UI.Image>(true).FirstOrDefault(image => image.name == "Symbol");
                if (symbol)
                {
                    symbol.sprite = Resources.Load<Sprite>(button == ui.leave ? "UiSprites/Close" : "UiSprites/Arrow");
                    symbol.preserveAspect = true;
                }
            }
            if(ui.layout){ui.layout.leave=(RectTransform)ui.leave.transform;ui.layout.returnToRoom=(RectTransform)ui.returnToRoom.transform;ui.layout.ApplyInsets(0,0,0,0);}
            ui.leave.gameObject.SetActive(true);ui.returnToRoom.gameObject.SetActive(false);
            if (!ui.resultScreen)
                ui.resultScreen = MultiplayerResultScreen.CreateTemplate(ui.transform, ui);
            EditorUtility.SetDirty(ui.resultScreen);
            EditorUtility.SetDirty(ui);EditorUtility.SetDirty(announcements);
        }
        /// <summary>Copy the HUD node.</summary>
        static void CopyHudNode(Transform source,Transform target,Dictionary<Object,Object> objects)
        {
            target.name=source.name;target.gameObject.SetActive(source.gameObject.activeSelf);
            objects[source]=target;objects[source.gameObject]=target.gameObject;
            foreach(var component in source.GetComponents<Component>())
            {
                if(!component || component is MatchHud || component is MatchAnnouncements)continue;
                var copy=target.GetComponent(component.GetType());if(!copy)copy=target.gameObject.AddComponent(component.GetType());
                if(component is RectTransform rect && copy is RectTransform targetRect)
                {
                    targetRect.anchorMin=rect.anchorMin;targetRect.anchorMax=rect.anchorMax;targetRect.pivot=rect.pivot;targetRect.sizeDelta=rect.sizeDelta;
                    targetRect.anchoredPosition3D=rect.anchoredPosition3D;targetRect.localRotation=rect.localRotation;targetRect.localScale=rect.localScale;
                    objects[component]=copy;continue;
                }
                if(component is CanvasRenderer renderer && copy is CanvasRenderer targetRenderer)
                {targetRenderer.cullTransparentMesh=renderer.cullTransparentMesh;objects[component]=copy;continue;}
                EditorUtility.CopySerialized(component,copy);objects[component]=copy;
            }
            int index=0;
            foreach(Transform child in source)
            {
                // Authored touch button names contain '/' characters. Find treats
                // those as path separators and would create duplicates on resync.
                var siblings=target.Cast<Transform>().Where(t=>t.name==child.name).ToArray();
                var copy=siblings.FirstOrDefault();
                foreach(var duplicate in siblings.Skip(1))Object.DestroyImmediate(duplicate.gameObject);
                if(!copy){copy=new GameObject(child.name,typeof(RectTransform)).transform;copy.SetParent(target,false);}
                CopyHudNode(child,copy,objects);copy.SetSiblingIndex(index++);
            }
        }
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
            WireRoom(room);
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
            Debug.Log("PlayMultiplayer wired; BotMatch actors/court shared; multiplayer build scenes synchronized.");
        }
        /// <summary>Open the path.</summary>
        static Scene Open(string path)
        { var scene = SceneManager.GetSceneByPath(path); return scene.IsValid() && scene.isLoaded ? scene : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); }
        /// <summary>Find the root.</summary>
        static T Find<T>(Transform root, string path) where T : Component
        { var t = root.Find(path); if (!t || !t.GetComponent<T>()) throw new InvalidOperationException("Missing " + path + " / " + typeof(T).Name); return t.GetComponent<T>(); }
        /// <summary>Wire the room.</summary>
        static void WireRoom(Scene scene)
        {
            var canvas = scene.GetRootGameObjects().Single(g => g.name == "Canvas").transform;
            var p = canvas.GetComponent<PlayMultiplayerPresenter>() ?? canvas.gameObject.AddComponent<PlayMultiplayerPresenter>();
            // The refreshed room keeps its serialized bindings under a safe-area root.
            // Do not reapply the legacy root paths or recreate its removed Custom tab.
            if(canvas.Find("Room Safe Area")&&p.joinCode&&p.roomType&&p.join&&p.customSlots?.Length==4)return;
            p.joinCode = Find<TMP_InputField>(canvas, "NavPanel/TxtJoinID");
            p.roomType = Find<TMP_Text>(canvas, "TxtRoomType"); p.matchTime = Find<TMP_Text>(canvas, "TxtMatchTime");
            p.roomCode = Find<TMP_Text>(canvas, "NavPanel/TxtRoomId");
            p.join = Find<UnityEngine.UI.Button>(canvas, "NavPanel/BtnJoin"); p.singles = Find<UnityEngine.UI.Button>(canvas, "NavPanel/Btn1Vs1");
            p.doubles = Find<UnityEngine.UI.Button>(canvas, "NavPanel/Btn2Vs2"); p.custom = Find<UnityEngine.UI.Button>(canvas, "NavPanel/BtnCustom");
            p.copy = Find<UnityEngine.UI.Button>(canvas, "NavPanel/BtnCopy"); p.play = Find<UnityEngine.UI.Button>(canvas, "BtnPlay");
            p.singlesPanel = canvas.Find("TeamPanel/1Vs1Panel").gameObject; p.doublesPanel = canvas.Find("TeamPanel/2Vs2Panel").gameObject;
            p.customPanel = canvas.Find("TeamPanel/CustomPanel").gameObject; p.customMode = PlayMode.Doubles;
            var teams = p.customPanel.transform.Cast<Transform>().Where(t => t.name == "TeamAPanel" || t.name == "TeamBPanel").ToArray();
            if (teams.Length != 2) throw new InvalidOperationException("Custom needs two team panels.");
            teams[0].name = "TeamAPanel"; teams[1].name = "TeamBPanel"; foreach (var team in teams) team.gameObject.SetActive(true);
            var nameTemplate = p.singlesPanel.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == "TxtName");
            p.singleSlot = Slot(p.singlesPanel.transform.Find("Player1Panel"), nameTemplate, null);
            p.duoSlots = new[] { Slot(p.doublesPanel.transform.Find("Player1Panel"), nameTemplate, null), Slot(p.doublesPanel.transform.Find("Player2Panel"), nameTemplate, null) };
            var kickTemplate = p.customPanel.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b => b.name == "BtnKick");
            var customNameTemplate=Find<TMP_Text>(teams[0],"Player1Panel/TxtName");
            p.customSlots = teams.SelectMany(team => team.Cast<Transform>().Where(t => t.name.StartsWith("Player")).OrderBy(t => t.name).Select(t => Slot(t, customNameTemplate, kickTemplate))).ToArray();
            LocalFeaturesSetup.ConfigureRoom(scene);
            if (p.customSlots.Length != 4) throw new InvalidOperationException("Custom needs four player slots.");
            foreach(var slot in p.customSlots)
            {
                if(slot.name==customNameTemplate) continue;
                var rect=slot.name.rectTransform; var templateRect=customNameTemplate.rectTransform;
                rect.anchorMin=templateRect.anchorMin; rect.anchorMax=templateRect.anchorMax; rect.pivot=templateRect.pivot;
                rect.anchoredPosition=templateRect.anchoredPosition; rect.sizeDelta=templateRect.sizeDelta;
                rect.localScale=templateRect.localScale; rect.localRotation=templateRect.localRotation;
                slot.name.fontSize=customNameTemplate.fontSize; slot.name.alignment=customNameTemplate.alignment;
            }
            foreach (var button in new[] { p.join, p.singles, p.doubles, p.custom, p.copy, p.play }.Concat(p.customSlots.Select(s => s.kick))) ClearCalls(button);
            p.singlesPanel.SetActive(true); p.doublesPanel.SetActive(false); p.customPanel.SetActive(false);
            p.roomCode.gameObject.SetActive(false); p.copy.gameObject.SetActive(false); p.matchTime.text = "00:00";
            EditorUtility.SetDirty(p); EditorSceneManager.MarkSceneDirty(scene);
        }
        /// <summary>Return the slot for play multiplayer integration.</summary>
        static RoomPlayerSlot Slot(Transform root, TMP_Text template, UnityEngine.UI.Button kickTemplate)
        {
            var name = root.Find("TxtName")?.GetComponent<TMP_Text>();
            if (!name) { name = Object.Instantiate(template, root); name.name = "TxtName"; }
            name.text = ""; name.richText = false; name.raycastTarget = false;
            var kick = root.Find("BtnKick")?.GetComponent<UnityEngine.UI.Button>();
            if (!kick && kickTemplate) { kick = Object.Instantiate(kickTemplate, root); kick.name = "BtnKick"; }
            if (kick) kick.gameObject.SetActive(false);
            return new RoomPlayerSlot { name = name, kick = kick };
        }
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
            SyncHud(source,court);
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
