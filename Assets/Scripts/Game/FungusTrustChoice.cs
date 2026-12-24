using Fungus;
using UnityEngine;

namespace Holygrail
{
    [CommandInfo("CUSGA", "QFramework: Give Trust",
        "记录玩家对某位角色的选择，并更新 QFramework StoryModel 中的信任值。")]
    [AddComponentMenu("")]
    public class FungusTrustChoice : Command
    {
        public string speakerId = "orange";
        public int trustDelta = 1;
        public string choiceLabel = "";

        public override void OnEnter()
        {
            Global.Interface.SendCommand(
                new ApplyDialogueChoiceCommand(speakerId, trustDelta, choiceLabel));
            Continue();
        }

        public override string GetSummary()
        {
            return "Trust: " + speakerId + " " + (trustDelta >= 0 ? "+" : "") + trustDelta;
        }

        public override Color GetButtonColor()
        {
            return new Color32(255, 179, 102, 255);
        }
    }
}
