using QFramework;

namespace Holygrail
{
    public class SetNearbyNpcCommand : AbstractCommand
    {
        private readonly string mNpcId;
        private readonly string mDisplayName;
        private readonly string mPrompt;

        public SetNearbyNpcCommand(string npcId, string displayName, string prompt)
        {
            mNpcId = npcId ?? "";
            mDisplayName = displayName ?? "";
            mPrompt = prompt ?? "";
        }

        protected override void OnExecute()
        {
            var story = this.GetModel<IStoryModel>();
            story.NearbyNpcId.Value = mNpcId;
            story.NearbyNpcName.Value = mDisplayName;
            story.NearbyPrompt.Value = mPrompt;
        }
    }
}
