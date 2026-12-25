namespace Holygrail
{
    public struct DialogueStartedEvent
    {
        public string NpcId;
        public string NpcName;
        public string BlockName;
        public long SessionId;

        public DialogueStartedEvent(string npcId, string npcName, string blockName, long sessionId = 0)
        {
            NpcId = npcId;
            NpcName = npcName;
            BlockName = blockName;
            SessionId = sessionId;
        }
    }
}
