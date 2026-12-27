using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Holygrail.EditorTools
{
    [InitializeOnLoad]
    public sealed class DemoTestWindow : EditorWindow
    {
        private const string ScenePath = "Assets/Scenes/MainGame.unity";
        private const string PendingTestKey = "HolyGrail.DemoTest.Pending";
        private const string PreviousSceneKey = "HolyGrail.DemoTest.PreviousScene";

        private static readonly string[] Scenarios =
        {
            "best", "broadcast", "silence", "interaction",
            "director_rules", "director_combat",
            "pirate_combat", "pirate_pressure", "pirate_stairs", "pirate_group", "entity_info", "skeleton_combat", "skeleton_tactics", "skeleton_search", "skeleton_outline", "robot_combat", "player_invisibility"
        };

        [SerializeField] private int mScenarioIndex;

        static DemoTestWindow()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("CUSGA/测试/Demo 回归")]
        private static void Open() => GetWindow<DemoTestWindow>("Demo 回归");

        private void OnGUI()
        {
            mScenarioIndex = EditorGUILayout.Popup("用例", mScenarioIndex, Scenarios);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("运行"))
                {
                    Run(Scenarios[mScenarioIndex]);
                }
            }
        }

        private static void Run(string scenario)
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (scene == null)
            {
                Debug.LogError($"[Demo 回归] 找不到场景 {ScenePath}");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var previous = EditorSceneManager.playModeStartScene;
            SessionState.SetString(PreviousSceneKey, previous == null ? "" : AssetDatabase.GetAssetPath(previous));
            EditorSceneManager.playModeStartScene = scene;
            SessionState.SetString(PendingTestKey, scenario);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string previous = SessionState.GetString(PreviousSceneKey, "-");
                if (previous != "-")
                {
                    EditorSceneManager.playModeStartScene = previous.Length == 0
                        ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                    SessionState.EraseString(PreviousSceneKey);
                }
                SessionState.EraseString(PendingTestKey);
                return;
            }

            if (state != PlayModeStateChange.EnteredPlayMode)
            {
                return;
            }

            var scenario = SessionState.GetString(PendingTestKey, "");
            if (scenario.Length == 0)
            {
                return;
            }

            SessionState.EraseString(PendingTestKey);
            var output = Path.GetFullPath(Path.Combine("Library", "DemoTests",
                DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + scenario));
            var runner = new GameObject("DemoAutopilot").AddComponent<DemoAutopilot>();
            runner.Run(scenario, output, passed =>
            {
                if (passed) Debug.Log($"[Demo 回归] {scenario} 通过\n{output}");
                else Debug.LogError($"[Demo 回归] {scenario} 失败\n{output}");
                EditorApplication.ExitPlaymode();
            });
        }
    }
}
