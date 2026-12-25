namespace Holygrail
{
    public readonly struct DirectorBehaviorChangedEvent
    {
        public string ActorId { get; }
        public DirectorRun Run { get; }

        public DirectorBehaviorChangedEvent(string actorId, DirectorRun run)
        {
            ActorId = actorId;
            Run = run;
        }
    }
}
