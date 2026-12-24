using QFramework;

namespace Holygrail
{
    public class StoryRuleSystem : AbstractSystem, IStoryRuleSystem
    {
        private IStoryModel Story => this.GetModel<IStoryModel>();

        protected override void OnInit()
        {
        }

        public bool CanAccessFinale => Story.HasMetOrange.Value && Story.HasMetTeal.Value;

        public bool CanUseBestEnding => Story.OrangeTrust.Value > 0 && Story.TealTrust.Value > 0;

        public string ResolveDialogueBlock(string npcId)
        {
            if (Story.StoryCompleted.Value)
            {
                return "after_ending";
            }

            switch (npcId)
            {
                case "orange":
                    return Story.HasMetOrange.Value ? "orange_repeat" : "orange_intro";
                case "teal":
                    return Story.HasMetTeal.Value ? "teal_repeat" : "teal_intro";
                case "beacon":
                    if (!CanAccessFinale)
                    {
                        return "beacon_locked";
                    }
                    return CanUseBestEnding ? "finale_best" : "finale_normal";
                default:
                    return "beacon_locked";
            }
        }

        public string CurrentObjective
        {
            get
            {
                if (Story.StoryCompleted.Value)
                {
                    return "本轮对话已经结束";
                }

                if (!Story.HasMetOrange.Value && !Story.HasMetTeal.Value)
                {
                    return "去和阿橙、阿青聊聊，了解情况";
                }

                if (!Story.HasMetOrange.Value)
                {
                    return "再去听听阿橙的意见";
                }

                if (!Story.HasMetTeal.Value)
                {
                    return "再去听听阿青的意见";
                }

                return "去站中央找“回响”，做个决定";
            }
        }
    }
}
