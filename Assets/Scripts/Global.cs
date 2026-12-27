using QFramework;

namespace Holygrail
{
    public class Global : Architecture<Global>
    {
        protected override void Init()
        {
            RegisterModel<IPlayerModel>(new PlayerModel());
            RegisterModel<IStoryModel>(new StoryModel());
            RegisterModel(new DirectorModel());
            RegisterSystem<IStoryRuleSystem>(new StoryRuleSystem());
            RegisterSystem(new DirectorSystem());
            RegisterSystem(new SkeletonSquadSystem());
            RegisterUtility<IDialogueUiUtility>(new DialogueUiUtility());
            RegisterUtility(new BehaviourTreeUtility());
            RegisterUtility(new FloatingTextUtility());
        }
    }
}
