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

        internal bool SharesSquadWith(SkeletonMember other) =>
            this == other || SquadId != 0 && SquadId == other.SquadId;
    }

    internal sealed class SkeletonSquadSystem : AbstractSystem
    {
        private const int MinSquadSize = 3;
        private const int MaxSquadSize = 5;
        private readonly List<SkeletonMember> mPending = new List<SkeletonMember>(MinSquadSize);
        private int mLastSquadId;
        private int mRecruitingSquadId;
        private int mRecruitingCount;
        private readonly List<SkeletonMember> mMembers = new List<SkeletonMember>();
        internal IReadOnlyList<SkeletonMember> Members => mMembers;

        protected override void OnInit() { }

        internal SkeletonMember Join(Vector3 position)
        {
            var member = new SkeletonMember { Position = position };
            mMembers.Add(member);
            if (mRecruitingSquadId != 0)
            {
                AssignToRecruitingSquad(member);
                return member;
            }

            mPending.Add(member);
            if (mPending.Count == MinSquadSize)
            {
                mRecruitingSquadId = ++mLastSquadId;
                mPending[0].IsLeader = true;
                foreach (var pending in mPending) AssignToRecruitingSquad(pending);
                mPending.Clear();
            }
            return member;
        }

        internal void Leave(SkeletonMember member)
        {
            if (!mMembers.Remove(member)) return;
            if (member.SquadId == 0)
            {
                mPending.Remove(member);
                return;
            }

            if (member.SquadId == mRecruitingSquadId && --mRecruitingCount == 0)
                mRecruitingSquadId = 0;
        }

        private void AssignToRecruitingSquad(SkeletonMember member)
        {
            member.SquadId = mRecruitingSquadId;
            if (++mRecruitingCount < MaxSquadSize) return;
            mRecruitingSquadId = 0;
            mRecruitingCount = 0;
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
