using QFramework;

namespace Holygrail
{
    public class StoryModel : AbstractModel, IStoryModel
    {
        public long ActiveDirectorDialogueId { get; set; }
        public BindableProperty<bool> IsDialogueActive { get; } = new BindableProperty<bool>(false);
        public BindableProperty<string> ActiveNpcId { get; } = new BindableProperty<string>("");
        public BindableProperty<string> ActiveNpcName { get; } = new BindableProperty<string>("");
        public BindableProperty<string> ActiveBlockName { get; } = new BindableProperty<string>("");

        public BindableProperty<string> NearbyNpcId { get; } = new BindableProperty<string>("");
        public BindableProperty<string> NearbyNpcName { get; } = new BindableProperty<string>("");
        public BindableProperty<string> NearbyPrompt { get; } = new BindableProperty<string>("");

        public BindableProperty<int> OrangeTrust { get; } = new BindableProperty<int>(0);
        public BindableProperty<int> TealTrust { get; } = new BindableProperty<int>(0);
        public BindableProperty<bool> HasMetOrange { get; } = new BindableProperty<bool>(false);
        public BindableProperty<bool> HasMetTeal { get; } = new BindableProperty<bool>(false);

        public BindableProperty<bool> StoryCompleted { get; } = new BindableProperty<bool>(false);
        public BindableProperty<string> LastEndingId { get; } = new BindableProperty<string>("");
        public BindableProperty<string> LastEndingTitle { get; } = new BindableProperty<string>("");
        public BindableProperty<string> LastEndingSummary { get; } = new BindableProperty<string>("");
        public BindableProperty<int> EndingCount { get; } = new BindableProperty<int>(0);
        public BindableProperty<int> ConversationCount { get; } = new BindableProperty<int>(0);

        protected override void OnInit()
        {
        }
    }
}
