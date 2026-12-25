using QFramework;

namespace Holygrail
{
    public class EndDialogueCommand : AbstractCommand
    {
        private readonly string mEndingId;
        private readonly string mEndingTitle;
        private readonly string mEndingSummary;
        private readonly bool mIsEnding;
        private readonly long mSessionId;
        private readonly DialogueResult mResult;
        private readonly string mChoiceId;

        public EndDialogueCommand(string endingId, string endingTitle, string endingSummary, bool isEnding,
            long sessionId = 0, DialogueResult result = DialogueResult.Completed, string choiceId = "")
        {
            mEndingId = endingId ?? "";
            mEndingTitle = endingTitle ?? "";
            mEndingSummary = endingSummary ?? "";
            mIsEnding = isEnding;
            mSessionId = sessionId;
            mResult = result;
            mChoiceId = choiceId;
        }

        protected override void OnExecute()
        {
            var story = this.GetModel<IStoryModel>();
            if (story.ActiveDirectorDialogueId != mSessionId || (mSessionId != 0 && !story.IsDialogueActive.Value))
            {
                return;
            }

            if (mIsEnding)
            {
                story.LastEndingId.Value = mEndingId;
                story.LastEndingTitle.Value = mEndingTitle;
                story.LastEndingSummary.Value = mEndingSummary;
                story.StoryCompleted.Value = true;
                story.EndingCount.Value++;
            }

            story.ActiveDirectorDialogueId = 0;
            story.ActiveBlockName.Value = "";
            story.IsDialogueActive.Value = false;
            if (mSessionId != 0)
            {
                this.SendEvent(new DialogueFinishedEvent(mSessionId, mResult, mChoiceId));
            }
        }
    }
}
