using UnityEngine;
using UnityEngine.AI;

namespace Holygrail
{
    internal sealed class SkeletonMovement
    {
        private readonly NavMeshAgent mAgent;
        private enum JumpPhase { None, Approach, Start, Air, Land }
        private JumpPhase mPhase;
        private Vector3 mLaunch;
        private Vector3 mLanding;
        private Vector3 mPlannedTarget;
        private float mLaunchSpeed;
        private float mFlightTime;
        private float mPhaseTime;
        private bool mJumpInPlace;
        private float mNextAttemptAt;
        private const float JumpAttemptInterval = 0.9f;
        private Animator mAnimator;
        private const float Gravity = 18f;
        internal bool Jumping => mPhase == JumpPhase.Start || mPhase == JumpPhase.Air || mPhase == JumpPhase.Land;
        internal bool OnObstacle { get; private set; }
        internal Vector3 ReturnPoint { get; private set; }
        private readonly SkeletonMember mSelf;
        private readonly SkeletonSquadSystem mSquads;
        private readonly NavMeshPath mPath = new NavMeshPath();
        private Vector3 mProgress;
        private float mProgressTime;

        internal SkeletonMovement(NavMeshAgent agent, SkeletonMember member, SkeletonSquadSystem squads)
        {
            mAgent = agent;
            mSelf = member;
            mSquads = squads;
            mAgent.updateRotation = false;
            mAgent.avoidancePriority = 30 + Mathf.Abs(agent.GetInstanceID() % 40);
            Stop();
        }

        internal bool NeedsJump(Vector3 target)
        {
            if (target.y - mSelf.Position.y < 0.65f || !mAgent.isOnNavMesh) return false;
            // A jumping player must have a surface under their feet before we commit.
            if (!Physics.Raycast(target + Vector3.up * 0.15f, Vector3.down, out var floor, 0.4f,
                    1, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.8f) return false;
            return !NavMesh.SamplePosition(floor.point, out var hit, 0.35f, mAgent.areaMask) ||
                !mAgent.CalculatePath(hit.position, mPath) || mPath.status != NavMeshPathStatus.PathComplete;
        }

        internal bool BeginJump(Vector3 target, float speed, float force, Animator animator)
        {
            mAnimator = animator;
            mLaunchSpeed = force;
            mPlannedTarget = target;
            mJumpInPlace = false;
            if (OnObstacle) return StartFlight(ReturnPoint);
            if (TryApproachJump(target, speed)) return true;

            mJumpInPlace = true;
            if (!TryApproachObstacle(target, speed)) return false;
            FaceJumpTarget();
            return true;
        }

        private bool TryApproachJump(Vector3 target, float speed)
        {
            Vector3 radial = Vector3.ProjectOnPlane(mSelf.Position - target, Vector3.up).normalized;
            if (radial == Vector3.zero) radial = Vector3.back;
            for (int i = 0; i < 16; i++)
            {
                float angle = ((i + 1) / 2) * 22.5f * (i % 2 == 0 ? 1 : -1);
                var direction = Quaternion.AngleAxis(angle, Vector3.up) * radial;
                var probe = target + direction * 1.05f + Vector3.up * 0.25f;
                if (!Physics.Raycast(probe, Vector3.down, out var surface, 0.55f, 1,
                        QueryTriggerInteraction.Ignore) || surface.normal.y < 0.85f) continue;
                var top = surface.point;
                if (!mSquads.Available(mSelf, top) || !HasClearance(top)) continue;
                for (float distance = 1.6f; distance <= 3.2f; distance += 0.4f)
                {
                    var takeoff = top + direction * distance;
                    takeoff.y = mSelf.Position.y;
                    if (!Reachable(takeoff, out var point) || !CanFly(point, top)) continue;
                    mLanding = top;
                    if ((point - mSelf.Position).sqrMagnitude < 0.09f) return StartFlight(top);
                    if (!Move(point, speed)) continue;
                    mPhase = JumpPhase.Approach;
                    return true;
                }
            }
            return false;
        }

        private bool TryApproachObstacle(Vector3 target, float speed)
        {
            Vector3 from = mAgent.transform.position;
            Vector3 radial = Vector3.ProjectOnPlane(from - target, Vector3.up).normalized;
            if (radial == Vector3.zero) radial = -mAgent.transform.forward;

            Vector3 closest = from;
            float bestDistance = Vector3.ProjectOnPlane(from - target, Vector3.up).sqrMagnitude;
            for (float radius = 0.8f; radius <= 8f; radius += 0.8f)
            {
                if (radius * radius > bestDistance + 2f) break;
                for (int i = 0; i < 8; i++)
                {
                    var point = target + Quaternion.AngleAxis(45f * i, Vector3.up) * radial * radius;
                    point.y = from.y;
                    if (!Reachable(point, out var destination)) continue;
                    float distance = Vector3.ProjectOnPlane(destination - target, Vector3.up).sqrMagnitude;
                    if (distance >= bestDistance) continue;
                    closest = destination;
                    bestDistance = distance;
                }
            }

            mPhase = JumpPhase.Approach;
            if ((closest - from).sqrMagnitude < 0.09f)
            {
                Stop();
                mSelf.Reservation = from;
                return true;
            }
            return Move(closest, speed);
        }

        private void FaceJumpTarget(Vector3? target = null) => Face(target ?? mPlannedTarget, false, 720f);

        private static bool HasClearance(Vector3 feet)
        {
            return !Physics.CheckCapsule(feet + Vector3.up * 0.46f, feet + Vector3.up * 1.76f,
                0.42f, 1, QueryTriggerInteraction.Ignore);
        }

        private Vector3 Arc(Vector3 from, Vector3 to, float t)
        {
            float elapsed = t * mFlightTime;
            var point = Vector3.Lerp(from, to, t);
            point.y = from.y + elapsed * (mLaunchSpeed - 0.5f * Gravity * elapsed);
            return point;
        }

        private bool CanFly(Vector3 from, Vector3 to)
        {
            float discriminant = mLaunchSpeed * mLaunchSpeed - 2 * Gravity * (to.y - from.y);
            if (discriminant < 0f) return false;
            mFlightTime = (mLaunchSpeed + Mathf.Sqrt(discriminant)) / Gravity;
            if (Vector3.ProjectOnPlane(to - from, Vector3.up).magnitude > 5f * mFlightTime) return false;
            for (int i = 1; i <= 16; i++)
                if (!HasClearance(Arc(from, to, i / 16f))) return false;
            return true;
        }

        private bool StartFlight(Vector3 landing)
        {
            mLaunch = mAgent.transform.position;
            if (!CanFly(mLaunch, landing)) return false;
            Stop();
            mLanding = landing;
            mSelf.Reservation = landing;
            mAnimator.SetBool("Moving", false);
            mAnimator.CrossFadeInFixedTime("Base Layer.Jump_Start", 0.05f, 0, 0f);
            mPhase = JumpPhase.Start;
            mPhaseTime = Time.time;
            return true;
        }

        internal ActionResult TickJump(Vector3? target)
        {
            float elapsed = Time.time - mPhaseTime;
            switch (mPhase)
            {
                case JumpPhase.Approach:
                    if (!target.HasValue || Mathf.Abs(target.Value.y - mPlannedTarget.y) > 0.65f ||
                        !mJumpInPlace && !mSquads.Available(mSelf, mLanding)) return ActionResult.Failed;
                    if (!Arrived) return Stuck() ? ActionResult.Failed : ActionResult.Running;
                    if (!mJumpInPlace)
                        return StartFlight(mLanding) ? ActionResult.Running : ActionResult.Failed;

                    FaceJumpTarget(target);
                    if (Time.time < mNextAttemptAt) return ActionResult.Running;
                    if (StartFlight(mAgent.transform.position)) return ActionResult.Running;
                    mNextAttemptAt = Time.time + JumpAttemptInterval;
                    return ActionResult.Failed;
                case JumpPhase.Start:
                    if (elapsed < 0.3f) break;
                    if (!OnObstacle && (!target.HasValue || Mathf.Abs(target.Value.y - mPlannedTarget.y) > 0.65f ||
                        !mJumpInPlace && !mSquads.Available(mSelf, mLanding) || !CanFly(mLaunch, mLanding)))
                        return ActionResult.Failed;
                    mAgent.updatePosition = false;
                    mAnimator.CrossFadeInFixedTime("Base Layer.Jump_Idle", 0.05f, 0, 0f);
                    mPhase = JumpPhase.Air;
                    mPhaseTime = Time.time;
                    break;
                case JumpPhase.Air:
                    if (elapsed < mFlightTime)
                    {
                        mAgent.transform.position = Arc(mLaunch, mLanding, elapsed / mFlightTime);
                        break;
                    }
                    if (OnObstacle || mJumpInPlace)
                    {
                        if (!mAgent.Warp(mLanding)) return ActionResult.Failed;
                        mAgent.updatePosition = true;
                        OnObstacle = false;
                    }
                    else
                    {
                        ReturnPoint = mLaunch;
                        mAgent.transform.position = mLanding;
                        OnObstacle = true;
                    }
                    mSelf.Position = mAgent.transform.position;
                    mAnimator.CrossFadeInFixedTime("Base Layer.Jump_Land", 0.05f, 0, 0f);
                    mPhaseTime = Time.time;
                    mPhase = JumpPhase.Land;
                    break;
                case JumpPhase.Land:
                    if (elapsed < 0.33f) break;
                    mPhase = JumpPhase.None;
                    mAnimator.CrossFadeInFixedTime("Base Layer.Idle", 0.06f, 0, 0f);
                    if (!mJumpInPlace) return ActionResult.Success;
                    mNextAttemptAt = Time.time + JumpAttemptInterval;
                    return ActionResult.Failed;
                default: return ActionResult.Failed;
            }
            return ActionResult.Running;
        }

        internal void CancelJump()
        {
            if (mPhase == JumpPhase.Air)
            {
                mAgent.transform.position = mLaunch;
                mAgent.updatePosition = !OnObstacle;
                mSelf.Position = mLaunch;
            }
            if (Jumping && mAnimator && mAnimator.isActiveAndEnabled)
                mAnimator.CrossFadeInFixedTime("Base Layer.Idle", 0.06f, 0, 0f);
            mPhase = JumpPhase.None;
        }

        internal bool Reachable(Vector3 point, out Vector3 result)
        {
            result = default;
            if (!mAgent.isOnNavMesh ||
                !NavMesh.SamplePosition(point, out var hit, 0.7f, mAgent.areaMask) ||
                !mSquads.Available(mSelf, hit.position) ||
                !mAgent.CalculatePath(hit.position, mPath) || mPath.status != NavMeshPathStatus.PathComplete)
                return false;
            result = hit.position;
            return true;
        }

        internal bool Move(Vector3 point, float speed)
        {
            if (!Reachable(point, out var destination) || !mAgent.SetPath(mPath)) return false;
            if (!mSelf.Reservation.HasValue)
            {
                mProgress = mSelf.Position;
                mProgressTime = Time.time;
            }
            mSelf.Reservation = destination;
            mAgent.speed = speed;
            mAgent.stoppingDistance = 0.1f;
            mAgent.isStopped = false;
            return true;
        }

        internal Vector3? FindPatrolPoint(Vector3 center)
        {
            float angle = Random.Range(0f, 360f);
            for (int i = 0; i < 12; i++)
            {
                var direction = Quaternion.Euler(0f, angle + i * 60f, 0f) * Vector3.forward;
                var point = center + direction * (i < 6 ? 4f : 2f);
                if (Reachable(point, out var reached) && (reached - mSelf.Position).sqrMagnitude >= 1f)
                    return reached;
            }
            return null;
        }

        internal bool Approach(Vector3 player, Vector3 from, bool flank, float speed)
        {
            Vector3 radial = Vector3.ProjectOnPlane(from - player, Vector3.up).normalized;
            if (radial == Vector3.zero) radial = Vector3.forward;
            for (int i = 0; i < 12; i++)
            {
                float angle = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 30f;
                if (flank && Mathf.Abs(angle) < 60f) continue;
                var point = player + Quaternion.Euler(0, angle, 0) * radial * 1.5f;
                if (SkeletonSensor.Visible(point, player) && Move(point, speed)) return true;
            }
            // 狭窄楼梯和拐角可能放不下环形站位。
            return Move(player, speed) || Move(player + radial * 2.8f, speed);
        }

        internal bool Escape(Vector3 player)
        {
            var away = Vector3.ProjectOnPlane(mSelf.Position - player, Vector3.up).normalized;
            if (away == Vector3.zero) away = Vector3.forward;
            for (int i = 0; i < 9; i++)
            {
                float angle = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 25f;
                var dir = Quaternion.Euler(0, angle, 0) * away;
                if (Move(mSelf.Position + dir * 5f, 3.6f) || Move(mSelf.Position + dir * 3f, 3.6f)) return true;
            }
            return false;
        }

        internal bool Arrived => mSelf.Reservation.HasValue &&
            (mSelf.Position - mSelf.Reservation.Value).sqrMagnitude < 0.09f;

        internal bool Stuck()
        {
            if (!mAgent.isOnNavMesh || mAgent.pathStatus != NavMeshPathStatus.PathComplete) return true;
            if ((mSelf.Position - mProgress).sqrMagnitude > 0.04f)
            {
                mProgress = mSelf.Position;
                mProgressTime = Time.time;
            }
            return Time.time - mProgressTime > 1.25f;
        }

        internal void FaceDuringJump(Vector3? target, float turnSpeed)
        {
            Vector3 point = mPhase == JumpPhase.Start && !mJumpInPlace
                ? mLanding
                : target ?? (mJumpInPlace ? mPlannedTarget : mLanding);
            Face(point, false, turnSpeed);
        }

        internal void Face(Vector3 player, bool followPath, float turnSpeed)
        {
            var direction = followPath && mAgent.isOnNavMesh && mAgent.desiredVelocity.sqrMagnitude > 0.01f
                ? mAgent.desiredVelocity : player - mSelf.Position;
            direction.y = 0;
            if (direction.sqrMagnitude < 0.001f) return;
            var body = mAgent.transform;
            body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        internal void Stop()
        {
            mSelf.Reservation = null;
            if (mAgent == null || !mAgent.isOnNavMesh) return;
            mAgent.ResetPath();
            mAgent.isStopped = true;
        }

        internal void Push(Vector3 direction)
        {
            if (OnObstacle || !mAgent.isOnNavMesh) return;
            if (direction.sqrMagnitude > 0.001f)
                mAgent.Move(Vector3.ProjectOnPlane(direction, Vector3.up).normalized * 0.38f);
            mAgent.isStopped = true;
        }
    }
}
