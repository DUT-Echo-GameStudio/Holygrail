using QFramework;

namespace Holygrail
{
    public class EndDialogueCommand : AbstractCommand
    {
        private readonly string mEndingId;
        private readonly string mEndingTitle;
        private readonly string mEndingSummary;
        private readonly bool mIsEnding;

        public EndDialogueCommand(string endingId, string endingTitle, string endingSummary, bool isEnding)
        {
            mEndingId = endingId ?? "";
            mEndingTitle = endingTitle ?? "";
            mEndingSummary = endingSummary ?? "";
            mIsEnding = isEnding;
        }

        protected override void OnExecute()
        {
            var story = this.GetModel<IStoryModel>();

            if (mIsEnding)
            {
                story.LastEndingId.Value = mEndingId;
                story.LastEndingTitle.Value = mEndingTitle;
                story.LastEndingSummary.Value = mEndingSummary;
                story.StoryCompleted.Value = true;
                story.EndingCount.Value++;
            }

            story.IsDialogueActive.Value = false;
            story.ActiveBlockName.Value = "";
        }
    }
}
