using QFramework;

namespace Holygrail
{
    public class Global : Architecture<Global>
    {
        protected override void Init()
        {
            RegisterModel<IPlayerModel>(new PlayerModel());
            RegisterModel<IStoryModel>(new StoryModel());
            RegisterSystem<IStoryRuleSystem>(new StoryRuleSystem());
            RegisterUtility<IDialogueUiUtility>(new DialogueUiUtility());
        }
    }
}
