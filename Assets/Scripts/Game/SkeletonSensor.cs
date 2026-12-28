using System.Collections.Generic;
using UnityEngine;

namespace Holygrail
{
    internal enum SkeletonGoal { Idle, Engage, Finish, Reposition, Recover, KeepDistance, Support, Protect, Counter, Search, Patrol }
    internal enum SkeletonAction { Chase, Attack, Kill, Flank, Escort, Hide, Search, Wander, Jump }

    internal sealed class SkeletonSensor
    {
        private const float SpawnIdleDuration = 3f;
        private readonly Vector3 mHome;
        private Vector3 mPatrolCenter;
        private float mPatrolAt;
        private float mNextPatrolSample;
        private Vector3? mPatrolPoint;
        private readonly PlayerCombat mPlayer;
        private readonly SkeletonSquadSystem mSquads;
        private readonly SkeletonMember mSelf;
        private readonly SkeletonMovement mMovement;
        private readonly Vector3[] mCover;
        private readonly float mRange;
        private readonly DetectionArea mArea;
        private Vector3 mSampleOrigin;
        public List<Transform> TargetPrevPosList { get; } = new List<Transform>(3);
        private bool Lost => Time.time - mLastSeen > 0.45f;
        private float mNextCoverCheck;
        private float mLastSeen = float.NegativeInfinity;
        private bool mRecovering;
        internal bool Crowded { get; private set; }
        private bool mQuickKill;
        private bool mLeaderThreatened;
        private bool mFriendThreatened;
        internal float FlankedAt = float.NegativeInfinity;
        internal float CounteredAt = float.NegativeInfinity;

        public Vector3? CoveragePos { get; private set; }
        public Vector3? TargetPos => mSelf.Reservation ?? PlayerPos;
        public Vector3? PlayerPos { get; private set; }
        public Vector3? SquadMatePos { get; private set; }
        public Vector3? SquadLeaderPos { get; private set; }
        public float PlayerHealth { get; private set; }
        public float SelfHealth => mSelf.Health;
        public float? TeamMateHealth { get; private set; }
        public float? SquadLeaderHealth { get; private set; }
        internal bool InRange { get; private set; }
        internal float Distance { get; private set; }
        internal bool AtCover => CoveragePos.HasValue && (mSelf.Position - CoveragePos.Value).sqrMagnitude < 0.16f;
        internal Vector3? JumpTarget { get; private set; }
        internal bool CanSee { get; private set; }

        internal SkeletonSensor(PlayerCombat player, SkeletonSquadSystem squads, SkeletonMember self,
            SkeletonMovement movement, Vector3[] cover, float range, DetectionArea area)
        {
            mPlayer = player;
            mSelf = self;
            mSquads = squads;
            mMovement = movement;
            mCover = cover;
            mRange = range;
            mArea = area;
            mArea.TargetDetected += OnTargetDetected;
            mHome = mPatrolCenter = self.Position;
            mPatrolAt = float.PositiveInfinity;
        }

        private void OnTargetDetected(Transform target)
        {
            if (target != mPlayer.transform) return;
            CanSee = true;
            mSelf.Sighting = target.position;
            mSelf.SeenAt = Time.time;
        }

        internal void Dispose()
        {
            mArea.TargetDetected -= OnTargetDetected;
            ClearMemory();
        }

        internal static bool Visible(Vector3 from, Vector3 to)
        {
            return !Physics.Linecast(from + Vector3.up * 1.2f, to + Vector3.up, 1, QueryTriggerInteraction.Ignore);
        }

        internal static bool Covered(Vector3 point, Vector3 player)
        {
            return !Visible(point, player) && Physics.Linecast(player + Vector3.up, point + Vector3.up * 1.9f,
                1, QueryTriggerInteraction.Ignore);
        }

        internal void OnDamage(float damage)
        {
            if (mPlayer.DebugInvisible) return;
            // 一次重击后，下一刀可能在攻击冷却结束前致命。
            mSelf.Sighting = mPlayer.transform.position;
            mSelf.SeenAt = Time.time;
            if (damage >= 40f || damage >= SelfHealth) mRecovering = true;
        }

        private void Remember(Vector3 point)
        {
            // 最新点跟随可见目标，移动足够远后才冻结快照，避免三条记录挤在同一帧附近。
            var points = TargetPrevPosList;
            if (points.Count == 0 || (point - mSampleOrigin).sqrMagnitude >= 2.25f)
            {
                Transform marker;
                if (points.Count == 3)
                {
                    marker = points[0];
                    points.RemoveAt(0);
                }
                else
                {
                    var snapshot = new GameObject("Target sighting") { hideFlags = HideFlags.HideInHierarchy };
                    marker = snapshot.transform;
                }
                points.Add(marker);
                mSampleOrigin = point;
            }
            points[points.Count - 1].position = point;
        }

        internal void ClearMemory()
        {
            foreach (var point in TargetPrevPosList)
                if (point != null) Object.Destroy(point.gameObject);
            TargetPrevPosList.Clear();
            PlayerPos = null;
            CoveragePos = null;
        }

        internal void FinishSpawn() => mPatrolAt = Time.time + SpawnIdleDuration;

        internal void ExhaustSearch()
        {
            ClearMemory();
            mPatrolCenter = mSelf.Position;
            mPatrolAt = Time.time;
            mNextPatrolSample = Time.time;
            mPatrolPoint = null;
        }

        internal Vector3? GetPatrolPoint()
        {
            if (mPatrolPoint.HasValue || Time.time < mNextPatrolSample) return mPatrolPoint;

            mNextPatrolSample = Time.time + 0.4f;
            mPatrolPoint = mMovement.FindPatrolPoint(mPatrolCenter);
            return mPatrolPoint;
        }

        internal void FinishPatrolLeg(bool arrived)
        {
            mPatrolPoint = null;
            if (arrived)
            {
                mPatrolCenter = Vector3.MoveTowards(mPatrolCenter, mHome, 2f);
                mNextPatrolSample = Time.time;
            }
        }

        internal void Observe()
        {
            if (mPlayer.DebugInvisible)
            {
                if (PlayerPos.HasValue) ExhaustSearch();
                CanSee = InRange = false;
                mSelf.SeenAt = float.NegativeInfinity;
                mLastSeen = Time.time;
                return;
            }

            var player = mPlayer.transform.position;
            var delta = player - mSelf.Position;
            CanSee = false;
            mArea.Scan(mPlayer.transform);
            InRange = CanSee && Mathf.Abs(delta.y) <= 0.85f &&
                Vector3.ProjectOnPlane(delta, Vector3.up).magnitude <= mRange;

            SquadLeaderPos = SquadMatePos = null;
            SquadLeaderHealth = TeamMateHealth = null;
            mLeaderThreatened = mFriendThreatened = Crowded = false;
            int hits = 0;
            foreach (var member in mSquads.Members)
            {
                if (member != mSelf && (mSelf.Position - member.Position).sqrMagnitude < 0.95f)
                    Crowded = true;
                if (!mSelf.SharesSquadWith(member)) continue;
                if (member.SeenAt > mLastSeen)
                {
                    mPatrolPoint = null;
                    PlayerPos = member.Sighting;
                    Remember(member.Sighting);
                    mLastSeen = member.SeenAt;
                    PlayerHealth = mPlayer.Health;
                }
            }
            if (!PlayerPos.HasValue) return;
            var known = PlayerPos.Value;
            Distance = Vector3.Distance(mSelf.Position, known);
            foreach (var member in mSquads.Members)
            {
                if (!mSelf.SharesSquadWith(member)) continue;
                float distance = Vector3.Distance(known, member.Position);
                bool threatened = distance < 3f || Time.time - member.LastHit < 2.5f;
                if (distance < 5f && Visible(member.Position, known))
                {
                    float eta = Mathf.Max(member.ReadyAt - Time.time, Mathf.Max(0, distance - mRange) / 2.65f) + 0.36f;
                    if (eta <= 2f) hits += eta + 1.31f <= 2f ? 2 : 1;
                }
                if (member == mSelf) continue;
                if (member.IsLeader)
                {
                    SquadLeaderPos = member.Position;
                    SquadLeaderHealth = member.Health;
                    mLeaderThreatened = threatened || member.Withdrawing;
                    continue;
                }
                if (!SquadMatePos.HasValue || (threatened && !mFriendThreatened) ||
                    (threatened == mFriendThreatened && member.Health < TeamMateHealth))
                {
                    SquadMatePos = member.Position;
                    TeamMateHealth = member.Health;
                    mFriendThreatened = threatened;
                }
            }
            mQuickKill = hits * SkeletonCombat.Damage >= PlayerHealth && !mPlayer.DebugInvincible;
            if (Time.time >= mNextCoverCheck)
            {
                mNextCoverCheck = Time.time + 0.5f;
                RememberCover(known);
            }
        }

        private void RememberCover(Vector3 known)
        {
            if (CoveragePos.HasValue && Covered(CoveragePos.Value, known) &&
                mMovement.Reachable(CoveragePos.Value, out _)) return;
            CoveragePos = null;
            float best = float.PositiveInfinity;
            foreach (var point in mCover)
            {
                float distance = (point - mSelf.Position).sqrMagnitude;
                if (distance >= best || (point - known).sqrMagnitude < 9f ||
                    !Covered(point, known) || !mMovement.Reachable(point, out var result) ||
                    !Covered(result, known)) continue;
                CoveragePos = result;
                best = distance;
            }
        }

        internal SkeletonGoal ChooseGoal()
        {
            if (mPlayer.Health <= 0f) return SkeletonGoal.Idle;
            JumpTarget = null;
            if (!PlayerPos.HasValue)
            {
                if (mMovement.OnObstacle)
                {
                    JumpTarget = mMovement.ReturnPoint;
                    return SkeletonGoal.Patrol;
                }
                return Time.time >= mPatrolAt ? SkeletonGoal.Patrol : SkeletonGoal.Idle;
            }

            if (SelfHealth >= 75f) mRecovering = false;
            if (SelfHealth <= (mSelf.IsLeader ? 45f : 30f)) mRecovering = true;

            var target = PlayerPos.Value;
            if (mMovement.OnObstacle)
            {
                if (Lost || mRecovering || !InRange && Distance > 2.5f ||
                    target.y < mSelf.Position.y - 0.65f)
                    JumpTarget = mMovement.ReturnPoint;
            }
            else if (!InRange && !mRecovering && Time.time - mLastSeen < 1.5f && mMovement.NeedsJump(target))
            {
                JumpTarget = target;
            }

            if (Lost) return mRecovering ? SkeletonGoal.Recover : SkeletonGoal.Search;
            bool lethal = PlayerHealth <= SkeletonCombat.Damage;
            if (lethal) return SkeletonGoal.Finish;
            if (mLeaderThreatened && SquadLeaderHealth <= 25f)
                return SkeletonGoal.Protect;
            if (mLeaderThreatened) return mQuickKill ? SkeletonGoal.Engage : SkeletonGoal.Protect;
            if (mFriendThreatened && TeamMateHealth <= 25f && SelfHealth >= 50f)
                return SkeletonGoal.Support;
            if (mFriendThreatened && TeamMateHealth <= 25f && SelfHealth < 50f) mRecovering = true;

            bool fallBack = mRecovering || mSelf.IsLeader && Distance < 5f;
            if (fallBack && InRange && Time.time >= mSelf.ReadyAt &&
                Time.time - CounteredAt > 1.6f && (mSelf.Withdrawing || Time.time - mSelf.LastHit > 1f))
                return SkeletonGoal.Counter;
            if (mRecovering) return SkeletonGoal.Recover;
            if (JumpTarget.HasValue) return SkeletonGoal.Engage;
            if (mSelf.IsLeader && Distance < (mSelf.Withdrawing ? 7f : 5f)) return SkeletonGoal.KeepDistance;
            if (Time.time - FlankedAt > 1.5f && (Crowded || mSelf.LastHit > FlankedAt && Time.time - mSelf.LastHit < 2f))
                return SkeletonGoal.Reposition;
            return SkeletonGoal.Engage;
        }
    }
}
