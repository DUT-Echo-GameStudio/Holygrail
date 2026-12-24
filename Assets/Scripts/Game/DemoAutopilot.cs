using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Fungus;
using QFramework;
using UnityEngine;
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

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-autopilot")
                {
                    mScenario = args[i + 1].ToLowerInvariant();
                }
                else if (args[i] == "-captureDir")
                {
                    mCaptureDir = args[i + 1];
                }
                else if (args[i] == "-resultPath")
                {
                    mResultPath = args[i + 1];
                }
            }

            if (string.IsNullOrEmpty(mScenario))
            {
                enabled = false;
            }
        }

        private IEnumerator Start()
        {
            if (!enabled)
            {
                yield break;
            }

            if (!string.IsNullOrEmpty(mCaptureDir))
            {
                Directory.CreateDirectory(mCaptureDir);
            }
            else
            {
                mCaptureDir = Application.persistentDataPath;
            }

            if (string.IsNullOrEmpty(mResultPath))
            {
                mResultPath = Path.Combine(mCaptureDir, "autopilot_" + mScenario + ".txt");
            }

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
            Application.Quit(mFailed ? 1 : 0);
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

            player.transform.position = new Vector3(basePosition.x, 0.05f, basePosition.z - 2f);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Check(Story.NearbyNpcId.Value == "orange", "平地靠近阿橙应显示交互提示");
            Check(Story.NearbyPrompt.Value.Contains("阿橙"), "交互提示应指向阿橙");

            player.transform.position = new Vector3(basePosition.x, 1.6f, basePosition.z - 1f);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Check(Story.NearbyNpcId.Value == "", "站在阿橙上方的楼梯上不应触发交互");
        }

        private IEnumerator RunConversation(string npcId, string displayName, int[] choiceIndexes,
            string captureFirstLine, int captureChoiceAt, string captureChoiceName)
        {
            string blockName = Rules.ResolveDialogueBlock(npcId);
            Log("开始对话 " + npcId + " -> block=" + blockName + " choices=[" + string.Join(",", choiceIndexes) + "]");
            Global.Interface.SendCommand(new StartDialogueCommand(npcId, displayName, blockName));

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
                Debug.LogError("[Autopilot] 写入结果失败: " + exception);
            }
        }
    }
}
