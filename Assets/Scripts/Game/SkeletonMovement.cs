using UnityEngine;
using UnityEngine.AI;

namespace Holygrail
{
    internal sealed class SkeletonMovement
    {
        private readonly NavMeshAgent mAgent;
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
            if (!mAgent.isOnNavMesh) return;
            if (direction.sqrMagnitude > 0.001f)
                mAgent.Move(Vector3.ProjectOnPlane(direction, Vector3.up).normalized * 0.38f);
            mAgent.isStopped = true;
        }
    }
}
