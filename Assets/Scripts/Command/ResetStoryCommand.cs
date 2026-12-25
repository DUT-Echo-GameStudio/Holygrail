using QFramework;

namespace Holygrail
{
    public class ResetStoryCommand : AbstractCommand
    {
        protected override void OnExecute()
        {
            var story = this.GetModel<IStoryModel>();
            if (story.ActiveDirectorDialogueId != 0)
            {
                this.SendCommand(new EndDialogueCommand("", "", "", false,
                    story.ActiveDirectorDialogueId, DialogueResult.Cancelled));
            }
            this.GetSystem<DirectorSystem>().Reset();

            story.IsDialogueActive.Value = false;
            story.ActiveNpcId.Value = "";
            story.ActiveNpcName.Value = "";
            story.ActiveBlockName.Value = "";
            story.NearbyNpcId.Value = "";
            story.NearbyNpcName.Value = "";
            story.NearbyPrompt.Value = "";
            story.OrangeTrust.Value = 0;
            story.TealTrust.Value = 0;
            story.HasMetOrange.Value = false;
            story.HasMetTeal.Value = false;
            story.StoryCompleted.Value = false;
            story.LastEndingId.Value = "";
            story.LastEndingTitle.Value = "";
            story.LastEndingSummary.Value = "";
            story.EndingCount.Value = 0;
            story.ConversationCount.Value = 0;
            this.SendEvent(new StoryResetEvent());
        }
    }
}
