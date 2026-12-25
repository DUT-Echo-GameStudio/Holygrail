using QFramework;
using UnityEngine;

namespace Holygrail
{
    public class StartDialogueCommand : AbstractCommand
    {
        private readonly string mNpcId;
        private readonly string mNpcName;
        private readonly string mBlockName;
        private readonly long mSessionId;

        public StartDialogueCommand(string npcId, string npcName, string blockName, long sessionId = 0)
        {
            mNpcId = npcId;
            mNpcName = npcName;
            mBlockName = blockName;
            mSessionId = sessionId;
        }

        protected override void OnExecute()
        {
            var story = this.GetModel<IStoryModel>();
            if (story.IsDialogueActive.Value || string.IsNullOrEmpty(mBlockName))
            {
                if (mSessionId != 0)
                {
                    this.SendEvent(new DialogueFinishedEvent(mSessionId, DialogueResult.Failed, ""));
                }
                else if (string.IsNullOrEmpty(mBlockName))
                {
                    Debug.LogWarning("[Story] No dialogue block.");
                }
                return;
            }

            story.ActiveNpcId.Value = mNpcId ?? "";
            story.ActiveNpcName.Value = mNpcName ?? "";
            story.ActiveBlockName.Value = mBlockName;
            story.ActiveDirectorDialogueId = mSessionId;
            story.IsDialogueActive.Value = true;
            story.ConversationCount.Value++;

            if (mSessionId == 0 && mNpcId == "orange")
            {
                story.HasMetOrange.Value = true;
            }
            else if (mSessionId == 0 && mNpcId == "teal")
            {
                story.HasMetTeal.Value = true;
            }

            this.SendEvent(new DialogueStartedEvent(mNpcId, mNpcName, mBlockName, mSessionId));
        }
    }
}
