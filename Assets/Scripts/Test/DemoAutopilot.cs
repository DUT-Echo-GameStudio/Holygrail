#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Fungus;
using QFramework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Holygrail
{
    public class DemoAutopilot : MonoBehaviour
    {
        private string mScenario;
        private string mCaptureDir;
        private string mResultPath;
        private readonly List<string> mLog = new List<string>();
        private bool mFailed;

        private IStoryModel Story => Global.Interface.GetModel<IStoryModel>();
        private IStoryRuleSystem Rules => Global.Interface.GetSystem<IStoryRuleSystem>();

        public void Run(string scenario, string outputDirectory, Action<bool> completed)
        {
            mScenario = scenario;
            mCaptureDir = outputDirectory;
            mResultPath = Path.Combine(outputDirectory, "autopilot_" + scenario + ".txt");
            StartCoroutine(RunScenario(completed));
        }

        private IEnumerator RunScenario(Action<bool> completed)
        {
            Directory.CreateDirectory(mCaptureDir);
            yield return new WaitForSeconds(1.2f);
            yield return Capture("01_start");

            switch (mScenario)
            {
                case "best":
                    yield return RunBestScenario();
                    break;
                case "broadcast":
                    yield return RunBroadcastScenario();
                    break;
                case "silence":
                    yield return RunSilenceScenario();
                    break;
                case "interaction":
                    yield return RunInteractionProbe();
                    break;
                case "director_rules":
                    yield return RunDirectorRules();
                    break;
                case "director_combat":
                    yield return RunDirectorCombatScenario();
                    break;
                case "pirate_combat":
                    yield return RunPirateCombat();
                    break;
                case "skeleton_combat":
                    yield return RunSkeletonCombat();
                    break;
                case "pirate_pressure":
                    yield return RunPiratePressure();
                    break;
                case "pirate_stairs":
                    yield return RunPirateStairs();
                    break;
                case "pirate_group":
                    yield return RunPirateGroup();
                    break;
                case "entity_info":
                    yield return RunEntityInfoScenario();
                    break;
                default:
                    Fail("未知的 scenario: " + mScenario);
                    break;
            }

            yield return new WaitForSeconds(0.6f);

            if (mScenario == "best" && Story.StoryCompleted.Value)
            {
                yield return Capture("07_ending_best");
            }
            else if (Story.StoryCompleted.Value)
            {
                yield return Capture("05_" + mScenario + "_ending_card");
            }

            WriteResult();
            completed(!mFailed);
        }

        private IEnumerator RunBestScenario()
        {
            yield return RunConversation("orange", "阿橙", new[] { 0 }, "02_orange_line", 0, "03_orange_choice");
            Check(Story.OrangeTrust.Value == 1, "阿橙信任应为 1");
            Check(Story.HasMetOrange.Value, "应已见过阿橙");
            Check(!Story.StoryCompleted.Value, "阿橙对话不应提前结束故事");

            yield return RunConversation("teal", "阿青", new[] { 0 }, "04_teal_line", 0, "05_teal_choice");
            Check(Story.TealTrust.Value == 1, "阿青信任应为 1");
            Check(Story.HasMetTeal.Value, "应已见过阿青");

            yield return RunConversation("beacon", "回响", new[] { 0 }, null, 0, "06_finale_choice");
            Check(Story.StoryCompleted.Value, "应完成故事");
            Check(Story.LastEndingId.Value == "best", "应进入两全结局");
            Check(Story.LastEndingTitle.Value.Contains("两全"), "结局标题应包含“两全”");
            Check(Story.EndingCount.Value == 1, "应记录 1 个结局");
        }

        private IEnumerator RunBroadcastScenario()
        {
            yield return RunConversation("orange", "阿橙", new[] { 0 }, "02_orange_line", -1, null);
            Check(Story.OrangeTrust.Value == 1, "阿橙信任应为 1");

            yield return RunConversation("teal", "阿青", new[] { 1 }, "03_teal_line", -1, null);
            Check(Story.TealTrust.Value == 0, "阿青信任应为 0");

            yield return RunConversation("beacon", "回响", new[] { 0 }, null, 0, "04_broadcast_choice");
            Check(Story.StoryCompleted.Value, "应完成故事");
            Check(Story.LastEndingId.Value == "broadcast", "应进入广播结局");
            Check(Story.LastEndingTitle.Value.Contains("广播"), "结局标题应包含“广播”");
        }

        private IEnumerator RunSilenceScenario()
        {
            yield return RunConversation("orange", "阿橙", new[] { 2 }, "02_orange_line", -1, null);
            yield return RunConversation("teal", "阿青", new[] { 2 }, "03_teal_line", -1, null);
            Check(Story.OrangeTrust.Value == 0, "阿橙信任应为 0");
            Check(Story.TealTrust.Value == 0, "阿青信任应为 0");

            yield return RunConversation("beacon", "回响", new[] { 1 }, null, 0, "04_silence_choice");
            Check(Story.StoryCompleted.Value, "应完成故事");
            Check(Story.LastEndingId.Value == "silence", "应进入静默结局");
            Check(Story.LastEndingTitle.Value.Contains("静默"), "结局标题应包含“静默”");
        }

        private IEnumerator RunInteractionProbe()
        {
            var player = FindObjectOfType<Player>();
            NpcInteractable orange = null;
            foreach (var npc in FindObjectsOfType<NpcInteractable>())
            {
                if (npc.NpcId == "orange")
                {
                    orange = npc;
                    break;
                }
            }

            if (player == null || orange == null)
            {
                Fail("交互测试缺少 Player 或阿橙");
                yield break;
            }

            var controller = player.GetComponent<CharacterController>();
            player.enabled = false;
            controller.enabled = false;

            Vector3 basePosition = orange.transform.position;

            player.transform.position = new Vector3(basePosition.x, 0.05f, basePosition.z - 1.1f);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Check(Story.NearbyNpcId.Value == "orange", "平地靠近阿橙应显示交互提示");
            Check(Story.NearbyPrompt.Value.Contains("阿橙"), "交互提示应指向阿橙");

            player.transform.position += Vector3.up * 1.55f;
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Check(Story.NearbyNpcId.Value == "", "站在阿橙上方的楼梯上不应触发交互");

            player.transform.position = new Vector3(4.27f, 0.05f, 10.8f);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Check(Story.NearbyNpcId.Value == "beacon", "用玩家胶囊中心检测回响的交互范围");
        }

        private IEnumerator RunEntityInfoScenario()
        {
            var ui = FindObjectOfType<DebugHUD>();
            var player = FindObjectOfType<PlayerCombat>();
            Check(ui != null && player != null && ClickDebugButton(ui.PirateButton), "生成海盗验证实体信息");
            if (mFailed) yield break;
            var enemy = FindObjectOfType<PirateEnemy>();
            Check(enemy != null, "海盗已生成");
            if (mFailed) yield break;

            var playerDisplay = player.GetComponentInChildren<EntityInfoDisplay>(true);
            var enemyDisplay = enemy.GetComponentInChildren<EntityInfoDisplay>(true);
            Check(playerDisplay != null && enemyDisplay != null, "玩家与海盗都挂载了信息组件");
            if (mFailed) yield break;
            yield return new WaitForSecondsRealtime(0.25f);
            var playerLabel = playerDisplay.GetComponentInChildren<TMPro.TextMeshPro>(true);
            var enemyLabel = enemyDisplay.GetComponentInChildren<TMPro.TextMeshPro>(true);
            if (!Debug.isDebugBuild)
            {
                Check(playerLabel == null && enemyLabel == null &&
                    !playerDisplay.enabled && !enemyDisplay.enabled, "普通构建不创建 TMP 调试标签");
                yield break;
            }

            Check(playerLabel != null && enemyLabel != null, "调试构建创建头顶 TMP 标签");
            if (mFailed) yield break;
            Check(playerLabel.gameObject.activeSelf && enemyLabel.gameObject.activeSelf, "调试标签默认显示");
            playerDisplay.ToggleDisplay();
            enemyDisplay.ToggleDisplay();
            Check(!playerLabel.gameObject.activeSelf && !enemyLabel.gameObject.activeSelf, "显示开关关闭标签");
            playerDisplay.ToggleDisplay();
            enemyDisplay.ToggleDisplay();
            Check(playerLabel.text.Contains("攻击力") && playerLabel.text.Contains(player.Atk.ToString("0.##")) &&
                playerLabel.text.Contains("速度") && playerLabel.text.Contains("血量"), "玩家默认显示全部属性");
            Check(enemyLabel.text.Contains("100/100") && enemyLabel.text.Contains("行为") &&
                enemyLabel.text.Contains("追击"), "敌人默认显示血量和正在执行的行为");
            Check(playerLabel.font.HasCharacter('血') && enemyLabel.font.HasCharacter('追'), "TMP 字体支持中文调试字段");
            Check(playerLabel.fontSize < 4f && enemyLabel.fontSize < 4f, "头顶标签使用世界空间字号");
            var playerCollider = player.GetComponent<CharacterController>();
            var enemyCollider = enemy.GetComponent<CapsuleCollider>();
            Check(Mathf.Abs(playerLabel.transform.position.y - playerCollider.bounds.max.y) < 0.01f &&
                Mathf.Abs(enemyLabel.transform.position.y - enemyCollider.bounds.max.y) < 0.01f,
                "标签位于角色控制器和胶囊的世界顶部");
            Check(HasBlackOutline(playerLabel.fontSharedMaterial) && HasBlackOutline(enemyLabel.fontSharedMaterial) &&
                playerLabel.fontSharedMaterial.shader.name == "TextMeshPro/Mobile/Distance Field",
                "默认黑边材质参与深度遮挡");

            var settings = new UnityEditor.SerializedObject(playerDisplay);
            settings.FindProperty("mShowThroughWalls").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            yield return new WaitForSecondsRealtime(0.2f);
            Check(playerLabel.fontSharedMaterial.shader.name == "TextMeshPro/Mobile/Distance Field Overlay" &&
                HasBlackOutline(playerLabel.fontSharedMaterial) &&
                enemyLabel.fontSharedMaterial.shader.name == "TextMeshPro/Mobile/Distance Field",
                "穿墙开关切换当前标签的材质并保留黑边");
            settings.FindProperty("mShowThroughWalls").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();

            float previousHeight = playerCollider.height;
            playerCollider.height += 0.4f;
            yield return null;
            yield return null;
            Check(Mathf.Abs(playerLabel.transform.position.y - playerCollider.bounds.max.y) < 0.01f,
                "角色控制器高度改变后标签随之移动");
            playerCollider.enabled = false;
            yield return null;
            yield return null;
            Check(Mathf.Abs(playerLabel.transform.position.y - player.transform.position.y) < 0.01f,
                "没有启用的实体碰撞体时高度归零");
            playerCollider.enabled = true;
            playerCollider.height = previousHeight;
            player.ReceiveHit(23f);
            enemy.ReceiveHit(Vector3.zero, 5f);
            var expectedPlayerHealth = player.Health.ToString("0") + "/100";
            yield return new WaitForSecondsRealtime(0.2f);
            Check(playerLabel.text.Contains(expectedPlayerHealth) && enemyLabel.text.Contains("95/100"),
                "头顶血量随真实受击更新");
            yield return Capture("02_entity_info");
        }

        private static bool HasBlackOutline(Material material) =>
            material.IsKeywordEnabled("OUTLINE_ON") && material.GetFloat("_OutlineWidth") > 0f &&
            material.GetColor("_OutlineColor") == Color.black;

        private IEnumerator RunSkeletonCombat()
        {
            var hud = FindObjectOfType<DebugHUD>();
            var player = FindObjectOfType<PlayerCombat>();
            Check(hud != null && hud.SkeletonButton != null && player != null &&
                ClickDebugButton(hud.SkeletonButton), "从 HUD 生成骷髅兵");
            var skeleton = FindObjectOfType<SkeletonEnemy>();
            if (mFailed || skeleton == null)
            {
                Check(skeleton != null, "骷髅兵实例存在");
                yield break;
            }

            var animator = skeleton.GetComponentInChildren<Animator>();
            var start = skeleton.transform.position;
            yield return new WaitForSeconds(0.15f);
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Spawn_Air") && !skeleton.IsAlive &&
                Vector3.Distance(start, skeleton.transform.position) < 0.05f, "出土期间播放出生动画并暂停战斗");
            var hitbox = skeleton.GetComponent<CapsuleCollider>();
            var label = skeleton.GetComponentInChildren<TMPro.TextMeshPro>();
            Check(hitbox.enabled && label != null &&
                Mathf.Abs(label.transform.position.y - hitbox.bounds.max.y) < 0.01f,
                "出生期间头顶标签保持在胶囊顶部");
            bool moved = false;
            bool attacked = false;
            float deadline = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < deadline && (!attacked || player.Health == player.MaxHealth))
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                moved |= state.IsName("Move") && Vector3.Distance(start, skeleton.transform.position) > 0.25f;
                attacked |= state.IsName("Attack");
                yield return null;
            }
            Check(moved, "追击时播放移动动画并实际移动");
            Check(attacked && player.Health < player.MaxHealth, "攻击动画伴随实际命中");

            var toEnemy = skeleton.transform.position - player.transform.position;
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude > 0.01f)
            {
                player.transform.rotation = Quaternion.LookRotation(toEnemy);
            }
            Physics.SyncTransforms();
            Check(player.TryAttack(), "玩家普通攻击可命中骷髅兵");
            yield return new WaitForSeconds(0.13f);
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Hurt"), "非致命伤播放受击动画");
            skeleton.ReceiveHit(Vector3.zero, 1000f);
            yield return new WaitForSeconds(0.15f);
            Check(!skeleton.IsAlive && animator.GetCurrentAnimatorStateInfo(0).IsName("Death"),
                "致命伤进入死亡动画");
            bool faded = false;
            deadline = Time.realtimeSinceStartup + 4f;
            while (skeleton != null && Time.realtimeSinceStartup < deadline)
            {
                foreach (var renderer in skeleton.GetComponentsInChildren<Renderer>())
                {
                    var material = renderer.sharedMaterial;
                    if (material == null || !material.HasProperty("_BaseColor")) continue;
                    float alpha = material.GetColor("_BaseColor").a;
                    faded |= alpha > 0f && alpha < 0.95f;
                }
                yield return null;
            }
            Check(faded && skeleton == null, "倒地后材质逐渐透明并移除骷髅兵");
        }

        private IEnumerator RunPirateCombat()
        {
            var ui = FindObjectOfType<DebugHUD>();
            var player = FindObjectOfType<PlayerCombat>();
            Check(ui != null && player != null && FindObjectsOfType<PirateEnemy>().Length == 0,
                "开场没有海盗");
            if (mFailed) yield break;
            Check(!player.TryAttack() && FloatingTextCount("攻击！") == 1, "挥空也显示攻击飘字");
            Check(!player.TryAttack() && FloatingTextCount("攻击！") == 1, "冷却期间不重复显示攻击飘字");
            var swing = Array.Find(FindObjectsOfType<TextMesh>(), mesh => mesh.text == "攻击！");
            if (swing == null) yield break;
            float initialHeight = swing.transform.position.y;
            yield return new WaitForSecondsRealtime(0.25f);
            Check(swing != null && swing.transform.position.y > initialHeight, "攻击飘字向上移动");
            yield return new WaitForSecondsRealtime(1.05f);
            Check(FloatingTextCount("攻击！") == 0, "攻击飘字到期回收");
            Check(ClickDebugButton(ui.PirateButton), "刷新海盗按钮可以执行");
            var pirates = FindObjectsOfType<PirateEnemy>();
            Check(pirates.Length == 1, "生成一名海盗");
            if (mFailed) yield break;
            foreach (var pirate in pirates)
            {
                Check(pirate.GetComponentInChildren<InteractArea>() == null &&
                    pirate.GetComponent<Fungus.Character>() == null, "海盗无对话组件");
                var tree = pirate.GetComponentInChildren<NpcBehaviourTree>();
                Check(tree.CurrentAction == DirectorBehavior.Hunt &&
                    Global.Interface.GetModel<DirectorModel>().TryGetActiveRun(tree.ActorId, out var run) &&
                    run.Target.Id == "player", "出生即追击玩家");
            }

            float deadline = Time.realtimeSinceStartup + 8f;
            while (player.Health == 100f && Time.realtimeSinceStartup < deadline)
                yield return null;
            Check(player.Health < 100f && player.Health > 0, "海盗追到玩家并造成伤害");
            if (mFailed) yield break;

            var target = pirates[0];
            var targetPosition = player.transform.position + player.transform.forward * 1.5f;
            var agent = target.GetComponent<NavMeshAgent>();
            Check(NavMesh.SamplePosition(targetPosition, out var hit, 0.75f, NavMesh.AllAreas) &&
                agent.Warp(hit.position), "可以将海盗移到近身测试位置");
            Physics.SyncTransforms();
            Check(player.TryAttack() && target.GetComponentInChildren<NpcBehaviourTree>().Health < 100,
                "玩家能反击海盗");
            Check(FloatingTextCount("攻击！") == 1, "成功命中时仍显示攻击飘字");
            target.ReceiveHit(player.transform.forward, 100f);
            Check(!target.IsAlive && FloatingTextCount("啊！") == 1, "死亡显示一次叫喊");
            target.ReceiveHit(player.transform.forward, 100f);
            Check(FloatingTextCount("啊！") == 1 &&
                !Story.IsDialogueActive.Value && Story.ConversationCount.Value == 0, "重复受击没有第二声，也不打开对话");

            Check(ClickDebugButton(ui.PirateButton), "可以再次刷新海盗");
            var refreshed = FindObjectsOfType<PirateEnemy>();
            Check(refreshed.Length == 1 && refreshed[0] != target && player.Health == 100,
                "击败海盗后可以生成一名新海盗并恢复测试血量");
            Global.Interface.SendCommand(new ResetStoryCommand());
            Check(FindObjectsOfType<PirateEnemy>().Length == 0, "剧情重置清空海盗");
            yield return new WaitForSecondsRealtime(1.2f);
            Check(FloatingTextCount("啊！") == 0, "海盗销毁后死亡飘字到期回收");
        }

        private static int FloatingTextCount(string text) =>
            Array.FindAll(FindObjectsOfType<TextMesh>(), mesh => mesh.text == text).Length;

        private IEnumerator RunPirateGroup()
        {
            var ui = FindObjectOfType<DebugHUD>();
            for (int i = 0; i < 3; i++)
            {
                Check(ClickDebugButton(ui.PirateButton), "海盗生成按钮可执行");
            }

            var pirates = FindObjectsOfType<PirateEnemy>();
            Check(pirates.Length == 3, "连续生成后保留三只海盗");
            var ids = new HashSet<string>();
            var starts = new Vector3[pirates.Length];
            var model = Global.Interface.GetModel<DirectorModel>();
            for (int i = 0; i < pirates.Length; i++)
            {
                var tree = pirates[i].GetComponentInChildren<NpcBehaviourTree>();
                starts[i] = tree.Body.position;
                Check(ids.Add(tree.ActorId) && model.TryGetActiveRun(tree.ActorId, out var run) &&
                    run.Behavior == DirectorBehavior.Hunt && run.Target.Id == "player",
                    "海盗独立登记并追击同一玩家");
            }

            yield return new WaitForSeconds(0.8f);
            for (int i = 0; i < pirates.Length; i++)
            {
                Check(Vector3.Distance(starts[i], pirates[i].transform.position) > 0.2f,
                    "海盗实际移动");
            }
        }

        private IEnumerator RunPirateStairs()
        {
            var ui = FindObjectOfType<DebugHUD>();
            var player = FindObjectOfType<PlayerCombat>();
            Check(ui != null && player != null && ClickDebugButton(ui.PirateButton), "通过刷新按钮生成海盗");
            var pirate = FindObjectOfType<PirateEnemy>();
            if (mFailed || pirate == null) yield break;
            var agent = pirate.GetComponent<NavMeshAgent>();
            Check(agent.isOnNavMesh, "海盗出生在 NavMesh 上");
            if (mFailed) yield break;

            var path = new NavMeshPath();
            Vector3 start = default;
            Vector3 end = default;
            float bestRise = 0f;
            foreach (var stairs in FindObjectsOfType<MeshCollider>())
            {
                if (!stairs.name.StartsWith("Stairs_", StringComparison.Ordinal)) continue;
                var bounds = stairs.bounds;
                var samples = new List<Vector3>();
                for (int x = 1; x <= 9; x++)
                for (int z = 1; z <= 9; z++)
                {
                    var origin = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, x / 10f),
                        bounds.max.y + 0.5f, Mathf.Lerp(bounds.min.z, bounds.max.z, z / 10f));
                    if (stairs.Raycast(new Ray(origin, Vector3.down), out var surface, bounds.size.y + 1f) &&
                        surface.normal.y > 0.4f &&
                        NavMesh.SamplePosition(surface.point, out var nav, 0.35f, NavMesh.AllAreas))
                    {
                        samples.Add(nav.position);
                    }
                }
                foreach (var low in samples)
                foreach (var high in samples)
                {
                    float rise = high.y - low.y;
                    if (rise <= bestRise || Vector3.Distance(low, high) > 8f ||
                        !NavMesh.CalculatePath(low, high, NavMesh.AllAreas, path) ||
                        path.status != NavMeshPathStatus.PathComplete)
                    {
                        continue;
                    }
                    bestRise = rise;
                    start = low;
                    end = high;
                }
            }
            Log($"楼梯路径从 {start:F2} 到 {end:F2}，高差 {bestRise:F2} 米");
            Check(bestRise >= 0.85f, "实际楼梯上下存在完整导航路径");
            if (mFailed) yield break;

            var movement = player.GetComponent<Player>();
            var controller = player.GetComponent<CharacterController>();
            movement.enabled = false;
            controller.enabled = false;
            player.transform.position = end + Vector3.up * 0.05f;
            Check(agent.Warp(start), "海盗放在楼梯低处");
            float initialHeight = pirate.transform.position.y;
            float highest = initialHeight;
            float deadline = Time.realtimeSinceStartup + 14f;
            while (Time.realtimeSinceStartup < deadline && player.Health == 100f)
            {
                highest = Mathf.Max(highest, pirate.transform.position.y);
                yield return null;
            }
            Log($"追击实际爬升 {highest - initialHeight:F2} 米，玩家 HP {player.Health:F0}");
            Check(highest - initialHeight >= bestRise - 0.85f &&
                highest - initialHeight >= 0.65f && player.Health < 100f,
                "海盗沿实际楼梯爬升后追到玩家并命中");
        }

        private IEnumerator RunDirectorCombatScenario()
        {
            var director = FindObjectOfType<DirectorController>();
            var ui = FindObjectOfType<DebugHUD>();
            var trees = FindObjectsOfType<NpcBehaviourTree>();
            var orange = Array.Find(trees, tree => tree.ActorId == "orange");
            var teal = Array.Find(trees, tree => tree.ActorId == "teal");
            if (director == null || ui == null || orange == null || teal == null || EventSystem.current == null)
            {
                Fail("场景缺少导演、Debug UI 或 NPC 行为树");
                yield break;
            }

            Check(ui.IsOpen && EventSystem.current.currentSelectedGameObject == ui.DrillButton.gameObject,
                "Debug UI 默认打开并聚焦第一项");
            ui.SetOpen(false);
            Check(!ui.IsOpen && EventSystem.current.currentSelectedGameObject == null, "关闭 Debug UI 时释放焦点");
            ui.SetOpen(true);
            Check(EventSystem.current.currentSelectedGameObject == ui.DrillButton.gameObject, "再次打开恢复焦点");
            yield return null;

            var architecture = Global.Interface;
            var model = architecture.GetModel<DirectorModel>();
            var firstHome = orange.Body.position;
            var secondHome = teal.Body.position;
            var firstActions = new HashSet<DirectorBehavior>();
            var secondActions = new HashSet<DirectorBehavior>();
            var subscription = architecture.RegisterEvent<DirectorBehaviorChangedEvent>(change =>
            {
                if (change.ActorId == orange.ActorId) firstActions.Add(change.Run.Behavior);
                if (change.ActorId == teal.ActorId) secondActions.Add(change.Run.Behavior);
            });
            Check(ClickDebugButton(ui.DrillButton) && director.IsCombatDrillRunning, "点击执行启动双方行为树");
            Check(!director.TryStartCombatDrill(), "拒绝重复启动");
            var positionOrange = orange.Body.position;
            var positionTeal = teal.Body.position;
            bool moved = false;
            bool sawDamage = false;
            bool captured = false;
            float deadline = Time.realtimeSinceStartup + 28f;
            while (director.IsCombatDrillRunning && Time.realtimeSinceStartup < deadline)
            {
                moved |= Vector3.Distance(positionOrange, orange.Body.position) > 0.7f &&
                         Vector3.Distance(positionTeal, teal.Body.position) > 0.7f;
                sawDamage |= orange.Health < 100f || teal.Health < 100f;
                if (!captured && (orange.IsWindingUp || teal.IsWindingUp))
                {
                    captured = true;
                    yield return Capture("03_attack_pose");
                }
                yield return null;
            }
            Check(moved && sawDamage, "双方实际走位并根据距离结算伤害");
            Check(firstActions.Contains(DirectorBehavior.Hunt) && secondActions.Contains(DirectorBehavior.Hunt) &&
                  firstActions.Contains(DirectorBehavior.Attack) && secondActions.Contains(DirectorBehavior.Attack),
                "双方独立追击并发起攻击");
            var actions = new HashSet<DirectorBehavior>(firstActions);
            actions.UnionWith(secondActions);
            Check(actions.Contains(DirectorBehavior.Guard) && actions.Contains(DirectorBehavior.Strafe),
                "观察前摇后防御，收招期间绕行");
            Check(actions.Contains(DirectorBehavior.Retreat) && actions.Contains(DirectorBehavior.Recover),
                "体力变化触发撤退和恢复");
            Check(!director.IsCombatDrillRunning && orange.Body.position == firstHome && teal.Body.position == secondHome,
                "结束后双方归位");
            Check(ClickDebugButton(ui.DrillButton) && director.IsCombatDrillRunning, "可以再次执行");
            architecture.SendCommand(new ResetStoryCommand());
            Check(!director.IsCombatDrillRunning && !model.TryGetActiveRun("orange", out _) &&
                  !model.TryGetActiveRun("teal", out _), "剧情重置清理双方行为");
            subscription.UnRegister();
        }

        private static bool ClickDebugButton(Button button)
        {
            var rect = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)),
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count > 0 && hits[0].gameObject == button.gameObject &&
                   ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private IEnumerator RunDirectorRules()
        {
            var director = Global.Interface.GetSystem<DirectorSystem>();
            const string area = "test_upper";
            var destination = new DirectorTarget(DirectorTargetKind.Area, area);
            Check(director.TrySetActorArea("player", area), "玩家占用区块一个名额");
            Check(director.TryStartBehavior("test_a", DirectorBehavior.Explore, destination, out var arrival),
                "第一名换区角色预约剩余名额");
            Check(director.GetTransitionWeight("test_b", DirectorBehavior.Explore, destination) == 0f &&
                !director.TryStartBehavior("test_b", DirectorBehavior.Explore, destination, out _),
                "已预约的满员区块禁止另一名角色换入");
            Check(director.TryConfirmArrival("test_a", arrival.Id) &&
                director.TryFinishBehavior("test_a", arrival.Id) &&
                director.GetTransitionWeight("test_b", DirectorBehavior.Explore, destination) == 0f,
                "到达后预约转为实际占用");
            Check(director.TrySetActorArea("test_a", null) &&
                director.GetTransitionWeight("test_b", DirectorBehavior.Explore, destination) > 0f,
                "换出后恢复入区权重");

            var target = new DirectorTarget(DirectorTargetKind.Actor, "player");
            director.SetUtilityModifier(DirectorBehavior.Attack, 0f);
            Check(!director.TryStartBehavior("test_b", DirectorBehavior.Attack, target, out _),
                "零权重拒绝启动行为");
            director.SetUtilityModifier(DirectorBehavior.Attack, 1f);
            Check(director.TryStartBehavior("test_a", DirectorBehavior.Attack, target, out _) &&
                director.TryStartBehavior("test_b", DirectorBehavior.Attack, target, out _),
                "区块限制不阻止多个海盗就地攻击");
            Global.Interface.SendCommand(new ResetStoryCommand());

            Story.HasMetOrange.Value = true;
            Story.HasMetTeal.Value = true;
            int conversationCount = Story.ConversationCount.Value;
            var player = FindObjectOfType<Player>();
            var controller = FindObjectOfType<DirectorController>();
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            player.transform.position = controller.transform.position;
            yield return new WaitForSeconds(1f);
            Check(!Story.IsDialogueActive.Value && Story.ConversationCount.Value == conversationCount,
                "经过原信标区域不自动发起结盟对话");
        }

        private IEnumerator RunPiratePressure()
        {
            var ui = FindObjectOfType<DebugHUD>();
            var player = FindObjectOfType<PlayerCombat>();
            Check(ui != null && player != null && ClickDebugButton(ui.PirateButton), "生成海盗");
            var pirate = FindObjectOfType<PirateEnemy>();
            if (mFailed || pirate == null) yield break;

            var tree = pirate.GetComponentInChildren<NpcBehaviourTree>();
            var agent = pirate.GetComponent<NavMeshAgent>();
            bool retreatedWhileClose = false;
            float deadline = Time.realtimeSinceStartup + 13f;
            while (player.Health > player.MaxHealth - 52f && Time.realtimeSinceStartup < deadline)
            {
                retreatedWhileClose |= tree.CurrentAction == DirectorBehavior.Retreat;
                yield return null;
            }
            Check(player.Health <= player.MaxHealth - 52f && !retreatedWhileClose && tree.Stamina < 30f,
                "玩家留在近身范围时海盗连续攻击，低体力仍能命中");
            if (mFailed) yield break;

            var far = player.transform.position + player.transform.forward * 2.4f;
            Check(NavMesh.SamplePosition(far, out var farPoint, 0.5f, NavMesh.AllAreas) &&
                agent.Warp(farPoint.position), "设置撤退距离");
            deadline = Time.realtimeSinceStartup + 3f;
            while (tree.CurrentAction != DirectorBehavior.Retreat && Time.realtimeSinceStartup < deadline)
                yield return null;
            Check(tree.CurrentAction == DirectorBehavior.Retreat, "低体力且拉开距离后开始撤退");
            if (mFailed) yield break;

            var close = player.transform.position + player.transform.forward * 1.5f;
            Check(NavMesh.SamplePosition(close, out var closePoint, 0.5f, NavMesh.AllAreas) &&
                agent.Warp(closePoint.position), "将海盗放回玩家近身范围");
            float health = player.Health;
            deadline = Time.realtimeSinceStartup + 4f;
            while (player.Health == health && Time.realtimeSinceStartup < deadline)
                yield return null;
            Check(player.Health < health, "撤退时被追到攻击范围会反击");
        }

        private IEnumerator RunConversation(string npcId, string displayName, int[] choiceIndexes,
            string captureFirstLine, int captureChoiceAt, string captureChoiceName)
        {
            string blockName = Rules.ResolveDialogueBlock(npcId);
            Log("开始对话 " + npcId + " -> block=" + blockName + " choices=[" + string.Join(",", choiceIndexes) + "]");
            Global.Interface.SendCommand(new StartDialogueCommand(npcId, displayName, blockName));
            yield return DriveConversation(blockName, choiceIndexes, captureFirstLine, captureChoiceAt, captureChoiceName);
        }

        private IEnumerator DriveConversation(string blockName, int[] choiceIndexes,
            string captureFirstLine, int captureChoiceAt, string captureChoiceName)
        {
            float start = Time.realtimeSinceStartup;
            int choicePointer = 0;
            bool capturedFirstLine = string.IsNullOrEmpty(captureFirstLine);

            while (Story.IsDialogueActive.Value)
            {
                if (Time.realtimeSinceStartup - start > 30f)
                {
                    Fail("对话超时: " + blockName);
                    yield break;
                }

                var menu = MenuDialog.ActiveMenuDialog;
                if (menu != null && menu.gameObject.activeInHierarchy && menu.DisplayedOptionsCount > 0)
                {
                    List<Button> activeButtons = GetActiveButtons(menu);
                    if (activeButtons.Count > 0)
                    {
                        if (captureChoiceAt >= 0 && choicePointer == captureChoiceAt && !string.IsNullOrEmpty(captureChoiceName))
                        {
                            yield return new WaitForSeconds(0.45f);
                            yield return Capture(captureChoiceName);
                        }

                        if (choicePointer >= choiceIndexes.Length)
                        {
                            Fail("菜单选项数量超出预期: " + blockName + " pointer=" + choicePointer);
                            yield break;
                        }

                        int index = choiceIndexes[choicePointer];
                        if (index < 0 || index >= activeButtons.Count)
                        {
                            Fail("菜单选项索引越界: " + index + " / " + activeButtons.Count);
                            yield break;
                        }

                        string label = GetButtonLabel(activeButtons[index]);
                        Log("选择 [" + choicePointer + "] 选项 " + index + ": " + label);
                        activeButtons[index].onClick.Invoke();
                        choicePointer++;
                        yield return null;
                        continue;
                    }
                }

                var say = SayDialog.ActiveSayDialog;
                if (say != null && say.gameObject.activeInHierarchy)
                {
                    var writer = say.GetComponent<Writer>();
                    if (writer != null && writer.IsWaitingForInput)
                    {
                        if (!capturedFirstLine)
                        {
                            capturedFirstLine = true;
                            yield return new WaitForSeconds(0.55f);
                            yield return Capture(captureFirstLine);
                        }

                        writer.OnNextLineEvent();
                    }
                    else if (writer != null && writer.IsWriting)
                    {
                        writer.OnNextLineEvent();
                    }
                }

                yield return null;
            }

            if (choicePointer < choiceIndexes.Length)
            {
                Fail("对话结束时还有选项没有点击: " + blockName + " " + choicePointer + "/" + choiceIndexes.Length);
            }

            yield return null;
            Log("对话结束 " + blockName + " active=" + Story.IsDialogueActive.Value);
        }

        private static List<Button> GetActiveButtons(MenuDialog menu)
        {
            var result = new List<Button>();
            if (menu.CachedButtons == null)
            {
                return result;
            }

            foreach (var button in menu.CachedButtons)
            {
                if (button != null && button.gameObject.activeInHierarchy && button.interactable)
                {
                    result.Add(button);
                }
            }

            return result;
        }

        private static string GetButtonLabel(Button button)
        {
            var text = button.GetComponentInChildren<Text>(true);
            return text != null ? text.text : button.name;
        }

        private IEnumerator Capture(string name)
        {
            if (Application.isBatchMode) yield break;
            string path = Path.Combine(mCaptureDir, name + ".png");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            yield return null;
            yield return null;
            Log("截图 " + name + ".png");
        }

        private void Check(bool condition, string message)
        {
            if (condition)
            {
                Log("PASS " + message);
            }
            else
            {
                Fail(message);
            }
        }

        private void Fail(string message)
        {
            mFailed = true;
            Log("FAIL " + message);
            Debug.LogError("[Autopilot] " + message);
        }

        private void Log(string message)
        {
            mLog.Add(message);
            Debug.Log("[Autopilot] " + message);
        }

        private void WriteResult()
        {
            try
            {
                var lines = new List<string>
                {
                    "scenario=" + mScenario,
                    "result=" + (mFailed ? "FAIL" : "PASS"),
                    "storyCompleted=" + Story.StoryCompleted.Value,
                    "endingCount=" + Story.EndingCount.Value,
                    "lastEndingId=" + Story.LastEndingId.Value,
                    "lastEndingTitle=" + Story.LastEndingTitle.Value,
                    "orangeTrust=" + Story.OrangeTrust.Value,
                    "tealTrust=" + Story.TealTrust.Value,
                    "--- log ---"
                };
                lines.AddRange(mLog);
                File.WriteAllLines(mResultPath, lines.ToArray());
            }
            catch (Exception exception)
            {
                mFailed = true;
                Debug.LogError("[Autopilot] 写入结果失败: " + exception);
            }
        }
    }
}
#endif
