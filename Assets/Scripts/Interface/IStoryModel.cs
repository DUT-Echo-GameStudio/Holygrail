using QFramework;

namespace Holygrail
{
    public interface IStoryModel : IModel
    {
        long ActiveDirectorDialogueId { get; set; }
        BindableProperty<bool> IsDialogueActive { get; }
        BindableProperty<string> ActiveNpcId { get; }
        BindableProperty<string> ActiveNpcName { get; }
        BindableProperty<string> ActiveBlockName { get; }

        BindableProperty<string> NearbyNpcId { get; }
        BindableProperty<string> NearbyNpcName { get; }
        BindableProperty<string> NearbyPrompt { get; }

        BindableProperty<int> OrangeTrust { get; }
        BindableProperty<int> TealTrust { get; }
        BindableProperty<bool> HasMetOrange { get; }
        BindableProperty<bool> HasMetTeal { get; }

        BindableProperty<bool> StoryCompleted { get; }
        BindableProperty<string> LastEndingId { get; }
        BindableProperty<string> LastEndingTitle { get; }
        BindableProperty<string> LastEndingSummary { get; }
        BindableProperty<int> EndingCount { get; }
        BindableProperty<int> ConversationCount { get; }
    }
}
