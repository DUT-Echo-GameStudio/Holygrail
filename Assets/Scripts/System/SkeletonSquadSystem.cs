using System.Collections.Generic;
using QFramework;
using UnityEngine;

namespace Holygrail
{
    internal sealed class SkeletonMember
    {
        public int SquadId;
        public bool IsLeader;
        public Vector3 Position;
        public float Health = 100f;
        public Vector3? Reservation;
        public bool Withdrawing;
        public float LastHit = float.NegativeInfinity;
        public Vector3 Sighting;
        public float SeenAt = float.NegativeInfinity;
        public float ReadyAt;
    }

    internal sealed class SkeletonSquadSystem : AbstractSystem
    {
        private readonly List<SkeletonMember> mMembers = new List<SkeletonMember>();
        internal IReadOnlyList<SkeletonMember> Members => mMembers;

        protected override void OnInit() { }

        internal SkeletonMember Join(Vector3 position)
        {
            var member = new SkeletonMember { Position = position };
            mMembers.Add(member);
            Regroup();
            return member;
        }

        internal void Leave(SkeletonMember member)
        {
            if (mMembers.Remove(member)) Regroup();
        }

        private void Regroup()
        {
            // 按加入顺序均分，六人时拆成两队，尽量保留原队长。
            int count = mMembers.Count;
            int teams = (count + 4) / 5;
            int start = 0;
            for (int team = 1; team <= teams; team++)
            {
                int end = start + count / teams + (team <= count % teams ? 1 : 0);
                SkeletonMember leader = null;
                for (int i = start; i < end; i++)
                {
                    var member = mMembers[i];
                    if (member.IsLeader && leader == null) leader = member;
                    member.SquadId = team;
                    member.IsLeader = false;
                }
                if (end - start >= 3) (leader ?? mMembers[start]).IsLeader = true;
                start = end;
            }
        }

        internal bool Available(SkeletonMember self, Vector3 point)
        {
            foreach (var other in mMembers)
            {
                if (other == self) continue;
                if ((other.Position - point).sqrMagnitude < 1f ||
                    other.Reservation.HasValue && (other.Reservation.Value - point).sqrMagnitude < 1.21f)
                    return false;
            }
            return true;
        }
    }
}
