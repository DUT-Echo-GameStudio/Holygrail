using Fungus;
using UnityEngine;

namespace Holygrail
{
    [CommandInfo("CUSGA", "QFramework: End Conversation",
        "结束当前对话；如果 isEnding 为 true，则记录结局并标记 StoryCompleted。")]
    [AddComponentMenu("")]
    public class FungusEndConversation : Command
    {
        public string endingId = "";
        public string endingTitle = "";
        [TextArea(3, 6)] public string endingSummary = "";
        public bool isEnding = false;
        public string directorChoiceId = "";

        public override void OnEnter()
        {
            var sessionId = string.IsNullOrEmpty(directorChoiceId)
                ? 0
                : Global.Interface.GetModel<IStoryModel>().ActiveDirectorDialogueId;
            Global.Interface.SendCommand(
                new EndDialogueCommand(endingId, endingTitle, endingSummary, isEnding,
                    sessionId, choiceId: directorChoiceId));
            Continue();
        }

        public override string GetSummary()
        {
            return (isEnding ? "ENDING: " : "END: ") +
                   (string.IsNullOrEmpty(endingTitle) ? "(no title)" : endingTitle);
        }

        public override Color GetButtonColor()
        {
            return new Color32(120, 200, 190, 255);
        }
    }
}
