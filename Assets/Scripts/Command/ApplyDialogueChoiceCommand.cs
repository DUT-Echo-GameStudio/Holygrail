using QFramework;
using UnityEngine;

namespace Holygrail
{
    public class ApplyDialogueChoiceCommand : AbstractCommand
    {
        private readonly string mSpeakerId;
        private readonly int mTrustDelta;
        private readonly string mChoiceLabel;

        public ApplyDialogueChoiceCommand(string speakerId, int trustDelta, string choiceLabel = "")
        {
            mSpeakerId = speakerId;
            mTrustDelta = trustDelta;
            mChoiceLabel = choiceLabel;
        }

        protected override void OnExecute()
        {
            var story = this.GetModel<IStoryModel>();
            if (mSpeakerId == "orange")
            {
                story.OrangeTrust.Value = Mathf.Clamp(story.OrangeTrust.Value + mTrustDelta, 0, 1);
            }
            else if (mSpeakerId == "teal")
            {
                story.TealTrust.Value = Mathf.Clamp(story.TealTrust.Value + mTrustDelta, 0, 1);
            }

            if (!string.IsNullOrEmpty(mChoiceLabel))
            {
                Debug.Log("[QFramework] " + mChoiceLabel);
            }
        }
    }
}
