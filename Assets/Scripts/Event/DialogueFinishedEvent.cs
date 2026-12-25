namespace Holygrail
{
    public enum DialogueResult
    {
        Completed,
        Failed,
        Cancelled
    }

    public readonly struct DialogueFinishedEvent
    {
        public long SessionId { get; }
        public DialogueResult Result { get; }
        public string ChoiceId { get; }

        public DialogueFinishedEvent(long sessionId, DialogueResult result, string choiceId)
        {
            SessionId = sessionId;
            Result = result;
            ChoiceId = choiceId;
        }
    }
}
