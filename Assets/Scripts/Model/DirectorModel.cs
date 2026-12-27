using System.Collections.Generic;
using QFramework;

namespace Holygrail
{
    public enum DirectorBehavior
    {
        Wait,
        Explore,
        SeekAlly,
        Hunt,
        UseDevice,
        Attack,
        Retreat,
        Recover,
        Guard,
        Strafe,
        Stagger,
        Wander
    }

    public enum DirectorTargetKind
    {
        None,
        Area,
        Actor,
        Device
    }

    public readonly struct DirectorTarget
    {
        public DirectorTargetKind Kind { get; }
        public string Id { get; }

        public DirectorTarget(DirectorTargetKind kind, string id)
        {
            Kind = kind;
            Id = id;
        }
    }

    public readonly struct DirectorRun
    {
        public long Id { get; }
        public DirectorBehavior Behavior { get; }
        public DirectorTarget Target { get; }

        internal DirectorRun(long id, DirectorBehavior behavior, DirectorTarget target)
        {
            Id = id;
            Behavior = behavior;
            Target = target;
        }
    }

    public class DirectorModel : AbstractModel
    {
        internal readonly Dictionary<string, string> ActorAreas = new Dictionary<string, string>();
        internal readonly Dictionary<string, DirectorRun> ActiveRuns = new Dictionary<string, DirectorRun>();
        internal readonly HashSet<string> PendingArrivals = new HashSet<string>();
        internal readonly HashSet<string> AvailableDevices = new HashSet<string>();
        internal readonly HashSet<string> PlayerAllies = new HashSet<string>();
        internal readonly Dictionary<DirectorBehavior, float> UtilityModifiers = new Dictionary<DirectorBehavior, float>();

        public bool TryGetActiveRun(string actorId, out DirectorRun run)
        {
            if (actorId == null)
            {
                run = default;
                return false;
            }

            return ActiveRuns.TryGetValue(actorId, out run);
        }

        public bool IsPlayerAlly(string actorId) => PlayerAllies.Contains(actorId);

        public string LastInvitationChoice { get; internal set; } = "";

        protected override void OnInit()
        {
        }
    }
}
