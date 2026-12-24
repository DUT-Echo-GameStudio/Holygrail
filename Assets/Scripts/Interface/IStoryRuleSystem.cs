using QFramework;

namespace Holygrail
{
    public interface IStoryRuleSystem : ISystem
    {
        string ResolveDialogueBlock(string npcId);
        bool CanAccessFinale { get; }
        bool CanUseBestEnding { get; }
        string CurrentObjective { get; }
    }
}
