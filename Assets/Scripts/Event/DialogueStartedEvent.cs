namespace Holygrail
{
    public struct DialogueStartedEvent
    {
        public string NpcId;
        public string NpcName;
        public string BlockName;

        public DialogueStartedEvent(string npcId, string npcName, string blockName)
        {
            NpcId = npcId;
            NpcName = npcName;
            BlockName = blockName;
        }
    }
}
