using System;
using System.Collections.Generic;
using System.IO;
using Fungus;
using QFramework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace Holygrail.EditorTools
{
    public static class DemoBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainGame.unity";
        private const string EnvironmentPrefabPath = "Assets/Art/Prefab/Environment_Prefab.prefab";
        private const string RobotPrefabPath = "Assets/Art/Prefab/RobotPlayer_QFramework.prefab";
        private const string FontPath = "Assets/Fonts/NotoSansSC-VF.ttf";
        private const string SkyboxPath = "Assets/Art/Environment/Skybox/SkyboxLiteWarm.mat";
        private const string VolumeProfilePath = "Assets/Settings/SampleSceneProfile.asset";
        private const string BuildPath = "Builds/CUSGA_EchoStation.exe";
        private const string DebugBuildPath = "Builds/EntityDebug/CUSGA_EchoStation.exe";
        private const string EntityInfoFontPath = "Assets/Fonts/EntityInfo SDF.asset";

        private const string MatOrangeCapsule = "Assets/Art/Materials/Capsule_Orange.mat";
        private const string MatTealCapsule = "Assets/Art/Materials/Capsule_Teal.mat";
        private const string MatBeaconCapsule = "Assets/Art/Materials/Capsule_Beacon.mat";
        private const string MatPirateCapsule = "Assets/Art/Materials/Capsule_Pirate.mat";
        private const string PiratePrefabPath = "Assets/Art/Prefab/PirateEnemy.prefab";
        private const string NavMeshPath = "Assets/Scenes/StationNavMesh.asset";

        [MenuItem("CUSGA/Rebuild Demo Scene")]
        public static void BuildSceneMenu()
        {
            BuildScene();
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("CUSGA/Build Windows Demo")]
        public static void BuildWindowsMenu()
        {
            BuildWindows();
        }

        public static void BuildAll()
        {
            BuildScene();
            BuildWindows();
        }

        [MenuItem("CUSGA/Build Windows Debug Demo")]
        public static void BuildDebugDemo()
        {
            BuildWindows(DebugBuildPath, BuildOptions.Development);
        }

        public static void BuildAllDebug()
        {
            BuildScene();
            BuildDebugDemo();
        }

        public static void BuildScene()
        {
            AssetDatabase.Refresh();

            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;

            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null)
            {
                Debug.LogError("[CUSGA] Font not found: " + FontPath);
            }
            var entityInfoFont = BuildEntityInfoFont(font);

            Material orangeCapsule = CreateOrUpdateMaterial(MatOrangeCapsule, new Color(0.94f, 0.42f, 0.12f), new Color(0.14f, 0.045f, 0.006f), 0.42f, 0.05f);
            Material tealCapsule = CreateOrUpdateMaterial(MatTealCapsule, new Color(0.13f, 0.61f, 0.57f), new Color(0.015f, 0.09f, 0.075f), 0.45f, 0.05f);
            Material beaconCapsule = CreateOrUpdateMaterial(MatBeaconCapsule, new Color(0.37f, 0.34f, 0.65f), new Color(0.055f, 0.05f, 0.15f), 0.58f, 0.1f);
            Material pirateCapsule = CreateOrUpdateMaterial(MatPirateCapsule, new Color(0.46f, 0.23f, 0.31f),
                new Color(0.04f, 0.012f, 0.02f), 0.4f, 0.08f);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureLighting();
            CreateGlobalVolume();

            var environmentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentPrefabPath);
            if (environmentPrefab != null)
            {
                var environment = (GameObject)PrefabUtility.InstantiatePrefab(environmentPrefab);
                environment.name = "Environment";
            }
            else
            {
                CreateFallbackGround();
            }

            BakeStationNavigation();

            var robot = CreateRobotPlayer();
            robot.transform.position = new Vector3(4.27f, 0.05f, 2.2f);
            robot.transform.rotation = Quaternion.identity;
            var player = robot.AddComponent<Player>();
            var playerCombat = robot.AddComponent<PlayerCombat>();
            playerCombat.Configure(font);
            SetupView(player, "Player");
            var interactor = robot.AddComponent<InteractComponent>();
            SetupView(interactor, "InteractComponent");
            AddOtherBind(robot, "Controller", robot.GetComponent<CharacterController>());
            AddOtherBind(robot, "AnimatorComponent", robot.GetComponent<Animator>());
            SetField(player, "Controller", robot.GetComponent<CharacterController>());
            SetField(player, "AnimatorComponent", robot.GetComponent<Animator>());
            AddEntityInfo(robot.transform, 1.85f, entityInfoFont);
            Character chanRobot = ConfigureCharacter(robot.AddComponent<Character>(), "小机器人", new Color(0.74f, 0.9f, 1f));

            var orange = CreateCapsuleCharacter("阿橙", "orange", "阿橙", "橙 · 维护员",
                new Color(1f, 0.61f, 0.31f), new Vector3(1.55f, 1.05f, 7.0f), 1.1f, 1.05f, 1.1f, orangeCapsule);
            var teal = CreateCapsuleCharacter("阿青", "teal", "阿青", "青 · 监听员",
                new Color(0.35f, 0.9f, 0.84f), new Vector3(7.0f, 1.05f, 7.0f), 1.1f, 1.05f, 1.1f, tealCapsule);
            var beacon = CreateCapsuleCharacter("回响", "beacon", "回响", "中央信标",
                new Color(0.76f, 0.72f, 1f), new Vector3(4.27f, 1.5f, 12.0f), 1.25f, 1.5f, 1.25f, beaconCapsule);

            Character chanOrange = orange.GetComponent<Character>();
            Character chanTeal = teal.GetComponent<Character>();
            Character chanEcho = beacon.GetComponent<Character>();
            var behaviours = BuildCombatBehaviours();
            AddNpcTree(orange, behaviours, 1.25f);
            AddNpcTree(teal, behaviours, 0.85f);
            AddEntityInfo(orange.transform, 2.7f, entityInfoFont);
            AddEntityInfo(teal.transform, 2.7f, entityInfoFont);
            var piratePrefab = BuildPiratePrefab(pirateCapsule, behaviours, entityInfoFont);

            var dialogueGo = new GameObject("Dialogue");
            var dialogue = dialogueGo.AddComponent<DialogueController>();
            SetupView(dialogue, "DialogueController");
            var flowchart = BuildFlowchart(chanOrange, chanTeal, chanEcho, chanRobot);
            flowchart.transform.SetParent(dialogueGo.transform, false);
            AddBind(flowchart.gameObject, typeof(Flowchart).FullName);
            AddOtherBind(dialogueGo, "DialogueFont", font);
            SetField(dialogue, "Flowchart", flowchart);
            SetField(dialogue, "DialogueFont", font);

            var directorGo = new GameObject("StationDirector");
            directorGo.transform.position = new Vector3(4.27f, 0.05f, 9.9f);
            var director = directorGo.AddComponent<DirectorController>();
            director.Configure(playerCombat, orange, teal, piratePrefab, font);
            var cameraController = CreateCamera(player);
            cameraController.UnlockCursorOnStart = true;
            directorGo.AddComponent<DirectorDebugUI>().Configure(director, font, cameraController);
            AddOtherBind(cameraController.gameObject, "Player", player);
            SetField(cameraController, "Player", player);

            var uiGo = new GameObject("GameUI");
            var gameUI = uiGo.AddComponent<GameUI>();
            SetupView(gameUI, "GameUI");
            AddOtherBind(uiGo, "UIFont", font);
            SetField(gameUI, "UIFont", font);

            robot.AddComponent<DemoAutopilot>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();

            Debug.Log("[CUSGA] Scene built: " + ScenePath + " | Blocks=" + flowchart.GetComponents<Block>().Length);
        }

        private static void BakeStationNavigation()
        {
            var sources = new List<NavMeshBuildSource>();
            var bounds = new Bounds(new Vector3(4f, 4f, 10f), new Vector3(120f, 45f, 120f));
            NavMeshBuilder.CollectSources(bounds, 1 << 0, NavMeshCollectGeometry.PhysicsColliders, 0,
                new List<NavMeshBuildMarkup>(), sources);
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.45f;
            settings.agentHeight = 1.9f;
            settings.agentClimb = 0.55f;
            settings.agentSlope = 48f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.08f;
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath);
            if (data == null)
            {
                data = new NavMeshData(settings.agentTypeID);
                AssetDatabase.CreateAsset(data, NavMeshPath);
            }
            if (!NavMeshBuilder.UpdateNavMeshData(data, settings, sources, bounds))
            {
                throw new InvalidOperationException("Station NavMesh bake failed.");
            }
            EditorUtility.SetDirty(data);
            new GameObject("Station Navigation").AddComponent<StationNavMesh>().Configure(data);
            Debug.Log($"[CUSGA] Station NavMesh: {sources.Count} collider sources.");
        }

        public static void BuildWindows() => BuildWindows(BuildPath, BuildOptions.None);

        private static void BuildWindows(string path, BuildOptions buildOptions)
        {
            if (!File.Exists(ScenePath))
            {
                BuildScene();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = buildOptions
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[CUSGA] Build result: " + report.summary.result +
                      " | errors=" + report.summary.totalErrors +
                      " | size=" + report.summary.totalSize +
                      " | output=" + path);

            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new Exception("Windows build failed: " + report.summary.result);
            }
        }

        private static void SetupView(ViewController view, string scriptName)
        {
            view.Namespace = "Holygrail";
            view.ScriptName = scriptName;
            view.ScriptsFolder = "Assets/Scripts/Game";
            view.ArchitectureFullTypeName = "Holygrail.Global";
        }

        private static void AddBind(GameObject go, string componentFullName)
        {
            var bind = go.AddComponent<Bind>();
            var serialized = new SerializedObject(bind);
            var componentName = serialized.FindProperty("mComponentName");
            if (componentName == null)
            {
                throw new Exception("Bind.mComponentName not found.");
            }

            componentName.stringValue = componentFullName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddOtherBind(GameObject go, string memberName, Object target)
        {
            var otherBinds = go.GetComponent<OtherBinds>();
            if (otherBinds == null)
            {
                otherBinds = go.AddComponent<OtherBinds>();
            }

            otherBinds.Binds.Add(new OtherBind
            {
                MemberName = memberName,
                Object = target
            });
            EditorUtility.SetDirty(otherBinds);
        }

        private static void SetField(Object target, string fieldName, Object value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(fieldName);
            if (field == null)
            {
                throw new Exception("Field not found: " + target.GetType().Name + "." + fieldName);
            }

            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureLighting()
        {
            var skybox = AssetDatabase.LoadAssetAtPath<Material>(SkyboxPath);
            if (skybox != null)
            {
                RenderSettings.skybox = skybox;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.65f, 0.7f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.4f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.11f, 0.1f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.58f, 0.55f, 0.62f);
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 140f;

            var sunGo = new GameObject("Sun (Directional Light)");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.85f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
            RenderSettings.sun = sun;
        }

        private static void CreateFallbackGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Fallback Ground";
            ground.transform.position = new Vector3(4.27f, -0.25f, 8f);
            ground.transform.localScale = new Vector3(40f, 0.5f, 40f);
        }

        private static void CreateGlobalVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                return;
            }

            var go = new GameObject("Global Volume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static GameObject CreateRobotPlayer()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RobotPrefabPath);
            if (prefab == null)
            {
                throw new Exception("Robot prefab not found: " + RobotPrefabPath);
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = "Player";
            instance.tag = "Player";
            instance.layer = 6;
            return instance;
        }

        private static NpcInteractable CreateCapsuleCharacter(string objectName, string npcId, string displayName,
            string roleText, Color labelColor, Vector3 position, float scaleX, float scaleY, float scaleZ,
            Material bodyMaterial, bool interactive = true)
        {
            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = objectName;
            capsule.layer = 7;
            capsule.transform.position = position;
            capsule.transform.localScale = new Vector3(scaleX, scaleY, scaleZ);
            capsule.GetComponent<Renderer>().sharedMaterial = bodyMaterial;

            var interactable = capsule.AddComponent<NpcInteractable>();
            interactable.NpcId = npcId;
            interactable.DisplayName = displayName;
            interactable.RoleText = roleText;
            interactable.LabelColor = labelColor;
            interactable.PromptFormat = "[E] 与{0}交谈";
            interactable.LabelHeight = npcId == "beacon" ? 1.95f : 2.45f;

            if (interactive)
            {
                var areaObject = new GameObject("InteractArea");
                areaObject.layer = 7;
                areaObject.transform.SetParent(capsule.transform, false);
                var area = areaObject.AddComponent<InteractArea>();
                area.Configure(interactable);
                area.Bounds.isTrigger = true;
                area.Bounds.center = new Vector3(0f, (0.39f - position.y) / scaleY, 0f);
                area.Bounds.size = new Vector3(4.5f / scaleX, 1f / scaleY, 4.5f / scaleZ);
                ConfigureCharacter(capsule.AddComponent<Character>(), displayName, labelColor);
            }
            return interactable;
        }

        private static PirateEnemy BuildPiratePrefab(Material material, Behaviour[] behaviours, TMP_FontAsset entityInfoFont)
        {
            var npc = CreateCapsuleCharacter("PirateEnemy", "pirate", "海盗", "", Color.white,
                Vector3.zero, 1f, 1f, 1f, material, false);
            var enemy = npc.gameObject.AddComponent<PirateEnemy>();
            var agent = npc.gameObject.AddComponent<NavMeshAgent>();
            agent.radius = 0.45f;
            agent.height = 1.9f;
            agent.baseOffset = 1f;
            agent.acceleration = 16f;
            agent.stoppingDistance = 1.35f;
            agent.updateRotation = false;
            enemy.Configure(AddNpcTree(npc, behaviours, 1f));
            AddEntityInfo(npc.transform, 1.3f, entityInfoFont);
            var prefab = PrefabUtility.SaveAsPrefabAsset(npc.gameObject, PiratePrefabPath);
            Object.DestroyImmediate(npc.gameObject);
            return prefab.GetComponent<PirateEnemy>();
        }

        private static void AddEntityInfo(Transform entity, float height, TMP_FontAsset font)
        {
            var display = new GameObject("EntityInfoDisplay");
            display.transform.SetParent(entity, false);
            display.AddComponent<EntityInfoDisplay>().Configure(entity, font, height);
        }

        private static TMP_FontAsset BuildEntityInfoFont(Font source)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(EntityInfoFontPath);
            if (font != null || source == null) return font;

            font = TMP_FontAsset.CreateFontAsset(source, 48, 6, GlyphRenderMode.SDFAA, 512, 512,
                AtlasPopulationMode.Dynamic, false);
            if (font == null) throw new InvalidOperationException("Entity Info TMP font creation failed.");
            font.name = "EntityInfo SDF";
            font.atlasTexture.name = "EntityInfo Atlas";
            font.material.name = "EntityInfo Material";
            AssetDatabase.CreateAsset(font, EntityInfoFontPath);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            if (!font.TryAddCharacters("血量攻击力速度行为待机追击前摇收招绕行防御失衡撤退恢复 ·0123456789/.-?"))
            {
                throw new InvalidOperationException("Entity Info TMP font is missing required glyphs.");
            }
            EditorUtility.SetDirty(font);
            return font;
        }

        private static NpcBehaviourTree AddNpcTree(NpcInteractable npc, Behaviour[] behaviours, float aggression)
        {
            var child = new GameObject("BehaviourTree");
            child.transform.SetParent(npc.transform, false);
            var tree = child.AddComponent<NpcBehaviourTree>();
            tree.Configure(npc, behaviours, aggression);
            return tree;
        }

        private static Behaviour[] BuildCombatBehaviours()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Behaviours"))
                AssetDatabase.CreateFolder("Assets/Resources", "Behaviours");

            return new[]
            {
                LoadBehaviour(DirectorBehavior.Hunt, 2.65f, 1.65f),
                LoadBehaviour(DirectorBehavior.Attack, 0f, 1.85f, 0.75f, 30f),
                LoadBehaviour(DirectorBehavior.Guard, 0f, 0f),
                LoadBehaviour(DirectorBehavior.Strafe, 1.8f, 0f),
                LoadBehaviour(DirectorBehavior.Retreat, 2.1f, 3.2f),
                LoadBehaviour(DirectorBehavior.Recover, 38f, 3.2f),
                LoadBehaviour(DirectorBehavior.Stagger, 0f, 0f),
                LoadBehaviour(DirectorBehavior.Wait, 0f, 0f)
            };
        }

        private static Behaviour LoadBehaviour(DirectorBehavior action, float speed, float range,
            float duration = 0.5f, float staminaCost = 0f)
        {
            var path = $"Assets/Resources/Behaviours/{action}.asset";
            var behaviour = AssetDatabase.LoadAssetAtPath<Behaviour>(path);
            if (behaviour != null)
            {
                return behaviour;
            }
            behaviour = ScriptableObject.CreateInstance<Behaviour>();
            behaviour.Action = action;
            behaviour.Speed = speed;
            behaviour.Range = range;
            behaviour.Duration = duration;
            behaviour.StaminaCost = staminaCost;
            AssetDatabase.CreateAsset(behaviour, path);
            return behaviour;
        }

        private static Character ConfigureCharacter(Character character, string displayName, Color nameColor)
        {
            var serialized = new SerializedObject(character);
            var nameText = serialized.FindProperty("nameText");
            var color = serialized.FindProperty("nameColor");
            if (nameText != null)
            {
                nameText.stringValue = displayName;
            }
            if (color != null)
            {
                color.colorValue = nameColor;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return character;
        }

        private static CameraController CreateCamera(Player player)
        {
            var go = new GameObject("MainCamera");
            go.tag = "MainCamera";
            go.transform.position = player.transform.position + new Vector3(0f, 3.4f, -4.6f);
            go.transform.rotation = Quaternion.Euler(14f, 0f, 0f);

            var camera = go.AddComponent<Camera>();
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            camera.clearFlags = CameraClearFlags.Skybox;

            var extra = go.AddComponent<UniversalAdditionalCameraData>();
            extra.renderPostProcessing = true;
            go.AddComponent<AudioListener>();

            var controller = go.AddComponent<CameraController>();
            SetupView(controller, "CameraController");
            controller.CollisionMask = 1;
            return controller;
        }

        private static Flowchart BuildFlowchart(Character orange, Character teal, Character echo, Character robot)
        {
            var go = new GameObject("Flowchart");
            var flowchart = go.AddComponent<Flowchart>();

            var blocks = new Dictionary<string, Block>();
            var orderedNames = new List<string>
            {
                "orange_intro", "orange_accept", "orange_wait", "orange_decline", "orange_repeat",
                "teal_intro", "teal_accept", "teal_decline", "teal_wait", "teal_repeat",
                "beacon_locked", "finale_best", "finale_normal",
                "ending_best", "ending_broadcast", "ending_silence", "after_ending",
                DirectorController.OrangeInvitation, DirectorController.TealInvitation,
                "director_orange_accept", "director_orange_decline", "director_teal_accept", "director_teal_decline"
            };

            for (int i = 0; i < orderedNames.Count; i++)
            {
                int col = i % 4;
                int row = i / 4;
                var block = flowchart.CreateBlock(new Vector2(col * 430f, row * 300f));
                block.BlockName = orderedNames[i];
                blocks[orderedNames[i]] = block;
            }

            var orangeIntro = blocks["orange_intro"];
            AddSay(flowchart, orangeIntro, orange, "小机器人，你来得正好！北岸救援站发来了求救信号，他们的飞船坏了。");
            AddSay(flowchart, orangeIntro, orange, "快帮我打开信标，把我们的坐标发过去！");
            AddMenu(flowchart, orangeIntro, "我帮你。", blocks["orange_accept"]);
            AddMenu(flowchart, orangeIntro, "我先去听听阿青的意见。", blocks["orange_wait"]);
            AddMenu(flowchart, orangeIntro, "我不太想参与。", blocks["orange_decline"]);

            var orangeAccept = blocks["orange_accept"];
            AddTrust(flowchart, orangeAccept, "orange", 1, "答应帮助阿橙");
            AddSay(flowchart, orangeAccept, orange, "谢谢你！不过，开信标之前，最好还是听听阿青怎么说。她负责监听信号。");
            AddEnd(flowchart, orangeAccept, "", "", "", false);

            var orangeWait = blocks["orange_wait"];
            AddSay(flowchart, orangeWait, orange, "去吧，她就在那边青色胶囊里。");
            AddEnd(flowchart, orangeWait, "", "", "", false);

            var orangeDecline = blocks["orange_decline"];
            AddSay(flowchart, orangeDecline, orange, "……好吧。至少别乱碰信标。");
            AddEnd(flowchart, orangeDecline, "", "", "", false);

            var orangeRepeat = blocks["orange_repeat"];
            AddSay(flowchart, orangeRepeat, orange, "想好了就去站中央的信标，回响会给出方案。");
            AddEnd(flowchart, orangeRepeat, "", "", "", false);

            var tealIntro = blocks["teal_intro"];
            AddSay(flowchart, tealIntro, teal, "你是新来的小机器人？别急着帮阿橙开信标。");
            AddSay(flowchart, tealIntro, teal, "那段信号里有杂音，像是海盗的干扰码。全功率回复会把我们的位置也暴露出去。");
            AddMenu(flowchart, tealIntro, "我帮你确认信号。", blocks["teal_accept"]);
            AddMenu(flowchart, tealIntro, "我只想尽快求救。", blocks["teal_decline"]);
            AddMenu(flowchart, tealIntro, "我要再想想。", blocks["teal_wait"]);

            var tealAccept = blocks["teal_accept"];
            AddTrust(flowchart, tealAccept, "teal", 1, "答应帮阿青确认信号");
            AddSay(flowchart, tealAccept, teal, "谢谢你。如果能只发送坐标、不全功率广播，就不会暴露位置。");
            AddSay(flowchart, tealAccept, teal, "去问问阿橙吧，信标由他控制。");
            AddEnd(flowchart, tealAccept, "", "", "", false);

            var tealDecline = blocks["teal_decline"];
            AddSay(flowchart, tealDecline, teal, "那你去信标那边吧。回响会记录我们两个人的意见。");
            AddEnd(flowchart, tealDecline, "", "", "", false);

            var tealWait = blocks["teal_wait"];
            AddSay(flowchart, tealWait, teal, "别想太久。救援队等不了太久。");
            AddEnd(flowchart, tealWait, "", "", "", false);

            var tealRepeat = blocks["teal_repeat"];
            AddSay(flowchart, tealRepeat, teal, "去信标那边吧。回响会记录我们的意见。");
            AddEnd(flowchart, tealRepeat, "", "", "", false);

            var beaconLocked = blocks["beacon_locked"];
            AddSay(flowchart, beaconLocked, echo, "信息不足。请先和阿橙、阿青各谈一次。");
            AddEnd(flowchart, beaconLocked, "", "", "", false);

            var finaleBest = blocks["finale_best"];
            AddSay(flowchart, finaleBest, echo, "信号确认来自北岸救援站。同时检测到海盗的监听信号。");
            AddSay(flowchart, finaleBest, echo, "可以只发送坐标，这样既能求救，又不会暴露位置。");
            AddMenu(flowchart, finaleBest, "只发送坐标。", blocks["ending_best"]);
            AddMenu(flowchart, finaleBest, "全功率广播。", blocks["ending_broadcast"]);
            AddMenu(flowchart, finaleBest, "保持静默。", blocks["ending_silence"]);

            var finaleNormal = blocks["finale_normal"];
            AddSay(flowchart, finaleNormal, echo, "信号来自北岸救援站，但可能有海盗在监听。");
            AddSay(flowchart, finaleNormal, echo, "请选择：全功率广播，或保持静默。");
            AddMenu(flowchart, finaleNormal, "全功率广播。", blocks["ending_broadcast"]);
            AddMenu(flowchart, finaleNormal, "保持静默。", blocks["ending_silence"]);

            var endingBest = blocks["ending_best"];
            AddSay(flowchart, endingBest, echo, "已用低功率发送坐标。北岸救援站收到，海盗没有发现。");
            AddSay(flowchart, endingBest, orange, "太好了！你居然还留了一手！");
            AddSay(flowchart, endingBest, teal, "谢谢你听了我们两个人的话。");
            AddSay(flowchart, endingBest, robot, "太好了。这样大家都能得救了。");
            AddEnd(flowchart, endingBest, "best", "两全的办法", "你只发送了坐标，没有暴露位置。北岸救援站收到了信息，大家都安全。", true);

            var endingBroadcast = blocks["ending_broadcast"];
            AddSay(flowchart, endingBroadcast, echo, "全功率广播已启动。北岸救援站收到坐标，救援队正在赶来。");
            AddSay(flowchart, endingBroadcast, teal, "但是海盗的监听站也收到信号了。");
            AddSay(flowchart, endingBroadcast, echo, "远处的雷达上出现了未识别的船只。");
            AddEnd(flowchart, endingBroadcast, "broadcast", "全功率广播", "救援队收到了坐标，但海盗也发现了你们。", true);

            var endingSilence = blocks["ending_silence"];
            AddSay(flowchart, endingSilence, echo, "保持静默。北岸救援站没有收到回复。");
            AddSay(flowchart, endingSilence, orange, "也许他们还能再撑一会儿……对吧？");
            AddSay(flowchart, endingSilence, teal, "我不知道。但我们还活着。");
            AddEnd(flowchart, endingSilence, "silence", "保持静默", "信号在第二天消失了。救援队没有等到坐标。", true);

            var afterEnding = blocks["after_ending"];
            AddSay(flowchart, afterEnding, echo, "本轮对话已经结束。");
            AddEnd(flowchart, afterEnding, "", "", "", false);

            AddInvitation(flowchart, blocks[DirectorController.OrangeInvitation], blocks["director_orange_accept"],
                blocks["director_orange_decline"], orange,
                "信标前只能留两个人。让我跟你一起查北岸的求救信号吧。我懂设备，你帮我留意周围。");
            AddInvitation(flowchart, blocks[DirectorController.TealInvitation], blocks["director_teal_accept"],
                blocks["director_teal_decline"], teal,
                "那段求救信号每隔几分钟就重复一次。和我结盟吧，我们先弄清楚是谁在发信号。");


            foreach (var block in blocks.Values)
            {
                block.UpdateIndentLevels();
            }

            return flowchart;
        }

        private static void AddInvitation(Flowchart flowchart, Block entry, Block accept, Block decline,
            Character speaker, string invitation)
        {
            AddSay(flowchart, entry, speaker, invitation);
            AddMenu(flowchart, entry, "好，我们一起查。", accept);
            AddMenu(flowchart, entry, "我想先单独行动。", decline);
            AddSay(flowchart, accept, speaker, "说定了。查到线索就互相通报。");
            AddCommand<FungusEndConversation>(flowchart, accept).directorChoiceId = "accept";
            AddSay(flowchart, decline, speaker, "明白。我会在附近继续查，有线索再告诉你。");
            AddCommand<FungusEndConversation>(flowchart, decline).directorChoiceId = "decline";
        }

        private static T AddCommand<T>(Flowchart flowchart, Block block) where T : Command
        {
            var command = flowchart.gameObject.AddComponent<T>();
            command.ItemId = flowchart.NextItemId();
            command.ParentBlock = block;
            command.CommandIndex = block.CommandList.Count;
            block.CommandList.Add(command);
            return command;
        }

        private static Say AddSay(Flowchart flowchart, Block block, Character speaker, string text)
        {
            var say = AddCommand<Say>(flowchart, block);
            var serialized = new SerializedObject(say);
            var storyText = serialized.FindProperty("storyText");
            var character = serialized.FindProperty("character");
            var waitForClick = serialized.FindProperty("waitForClick");
            var fadeWhenDone = serialized.FindProperty("fadeWhenDone");
            if (storyText != null)
            {
                storyText.stringValue = text;
            }
            if (character != null)
            {
                character.objectReferenceValue = speaker;
            }
            if (waitForClick != null)
            {
                waitForClick.boolValue = true;
            }
            if (fadeWhenDone != null)
            {
                fadeWhenDone.boolValue = true;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return say;
        }

        private static Fungus.Menu AddMenu(Flowchart flowchart, Block block, string text, Block target)
        {
            var menu = AddCommand<Fungus.Menu>(flowchart, block);
            var serialized = new SerializedObject(menu);
            var textProperty = serialized.FindProperty("text");
            var targetProperty = serialized.FindProperty("targetBlock");
            if (textProperty != null)
            {
                textProperty.stringValue = text;
            }
            if (targetProperty != null)
            {
                targetProperty.objectReferenceValue = target;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return menu;
        }

        private static void AddTrust(Flowchart flowchart, Block block, string speakerId, int delta, string label)
        {
            var command = AddCommand<FungusTrustChoice>(flowchart, block);
            command.speakerId = speakerId;
            command.trustDelta = delta;
            command.choiceLabel = label;
            EditorUtility.SetDirty(command);
        }

        private static void AddEnd(Flowchart flowchart, Block block, string endingId, string title, string summary, bool isEnding)
        {
            var command = AddCommand<FungusEndConversation>(flowchart, block);
            command.endingId = endingId;
            command.endingTitle = title;
            command.endingSummary = summary;
            command.isEnding = isEnding;
            EditorUtility.SetDirty(command);
        }

        private static Material CreateOrUpdateMaterial(string path, Color baseColor, Color emission, float smoothness, float metallic)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }
                if (shader == null)
                {
                    shader = Shader.Find("Diffuse");
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", baseColor);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", baseColor);
            }
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }
            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", smoothness);
            }
            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }
            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", emission);
                if (emission.maxColorComponent > 0.001f)
                {
                    material.EnableKeyword("_EMISSION");
                }
            }

            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
