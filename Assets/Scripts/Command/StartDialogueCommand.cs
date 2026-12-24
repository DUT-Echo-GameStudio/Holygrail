using QFramework;
using UnityEngine;

namespace Holygrail
{
    public class StartDialogueCommand : AbstractCommand
    {
        private readonly string mNpcId;
        private readonly string mNpcName;
        private readonly string mBlockName;

        public StartDialogueCommand(string npcId, string npcName, string blockName)
        {
            mNpcId = npcId;
            mNpcName = npcName;
            mBlockName = blockName;
        }

        protected override void OnExecute()
        {
            var story = this.GetModel<IStoryModel>();
            if (story.IsDialogueActive.Value)
            {
                return;
            }

            if (string.IsNullOrEmpty(mBlockName))
            {
                Debug.LogWarning("[Story] No dialogue block.");
                return;
            }

            story.ActiveNpcId.Value = mNpcId ?? "";
            story.ActiveNpcName.Value = mNpcName ?? "";
            story.ActiveBlockName.Value = mBlockName;
            story.IsDialogueActive.Value = true;
            story.ConversationCount.Value++;

            if (mNpcId == "orange")
            {
                story.HasMetOrange.Value = true;
            }
            else if (mNpcId == "teal")
            {
                story.HasMetTeal.Value = true;
            }

            this.SendEvent(new DialogueStartedEvent(mNpcId, mNpcName, mBlockName));
        }
    }
}
