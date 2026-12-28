using UnityEngine;

namespace Holygrail
{
    internal enum ActionResult { Running, Success, Failed }

    internal sealed class SkeletonCombat
    {
        internal const float Damage = 12f;
        private readonly SkeletonMember mSelf;
        private readonly SkeletonSensor mSensor;
        private readonly SkeletonMovement mMovement;
        private readonly PlayerCombat mPlayer;
        private readonly Animator mAnimator;
        private readonly Hitbox mAttackHitbox;
        private readonly VfxController mVfx;
        private readonly Collider mPlayerCollider;
        private readonly float mAttackDuration;
        private readonly float mJumpForce;
        internal bool Jumping => mMovement.Jumping;
        private readonly float mSpeed;
        private readonly float mHealRate;
        private float mSwingStart;
        private bool mHitChecked;
        private bool mHit;
        private Vector3 mDestination;
        private float mRepath;
        private int mSearchIndex;
        private float mSearchLingerUntil;
        private Vector3 mSearchDirection;
        internal bool Swinging { get; private set; }

        internal SkeletonCombat(SkeletonMember self, SkeletonSensor sensor, SkeletonMovement movement,
            PlayerCombat player, Animator animator, float attackDuration, float speed, float healRate, float jumpForce)
        {
            mSelf = self;
            mSensor = sensor;
            mMovement = movement;
            mPlayer = player;
            mAnimator = animator;
            mAttackHitbox = animator.GetComponentInChildren<Hitbox>(true);
            mVfx = animator.GetComponentInChildren<VfxController>(true);
            mPlayerCollider = player.GetComponent<CharacterController>();
            mAttackDuration = attackDuration;
            mJumpForce = jumpForce;
            mSpeed = speed;
            mHealRate = healRate;
        }

        internal bool Begin(SkeletonAction kind, SkeletonGoal goal)
        {
            mSelf.Withdrawing = kind == SkeletonAction.Escort || kind == SkeletonAction.Hide;
            switch (kind)
            {
                case SkeletonAction.Jump:
                    return mSensor.JumpTarget.HasValue && mMovement.BeginJump(mSensor.JumpTarget.Value,
                        mSpeed, mJumpForce, mAnimator);
                case SkeletonAction.Wander:
                    var point = mSensor.GetPatrolPoint();
                    if (point.HasValue && mMovement.Move(point.Value, mSpeed * 0.6f)) return true;
                    mSensor.FinishPatrolLeg(false);
                    return false;
                case SkeletonAction.Search:
                    var trail = mSensor.TargetPrevPosList;
                    var last = trail[trail.Count - 1].position;
                    var origin = trail.Count > 1 ? trail[0].position : mSelf.Position;
                    mSearchDirection = Vector3.ProjectOnPlane(last - origin, Vector3.up).normalized;
                    if (mSearchDirection == Vector3.zero) mSearchDirection = mAnimator.transform.forward;
                    mSearchIndex = 0;
                    mSearchLingerUntil = float.PositiveInfinity;
                    return true;
                case SkeletonAction.Chase:
                    return Chase(goal);
                case SkeletonAction.Flank:
                    return mMovement.Approach(mSensor.PlayerPos.Value, mSelf.Position, true, mSpeed);
                case SkeletonAction.Escort:
                    if (goal == SkeletonGoal.Recover && mSensor.CoveragePos.HasValue)
                        return mMovement.Move(mSensor.CoveragePos.Value, 3.6f);
                    return mMovement.Escape(mSensor.PlayerPos.Value);
                case SkeletonAction.Hide:
                    if (!mSensor.AtCover) return false;
                    mSelf.Reservation = mSensor.CoveragePos;
                    return true;
                default:
                    return mSensor.InRange;
            }
        }

        private ActionResult Search()
        {
            if (mSelf.Reservation.HasValue && !mMovement.Arrived && !mMovement.Stuck())
                return ActionResult.Running;

            mMovement.Stop();
            var trail = mSensor.TargetPrevPosList;
            var last = trail[trail.Count - 1].position;
            // 先查最后目击点和前进方向，再检查两侧和更早的足迹。
            while (mSearchIndex < trail.Count + 3)
            {
                int index = mSearchIndex++;
                Vector3 point = index switch
                {
                    0 => last,
                    1 => last + mSearchDirection * 3f,
                    2 => last + Vector3.Cross(Vector3.up, mSearchDirection) * 2.5f,
                    3 => last - Vector3.Cross(Vector3.up, mSearchDirection) * 2.5f,
                    _ => trail[trail.Count + 2 - index].position
                };
                if ((point - mSelf.Position).sqrMagnitude > 0.25f && mMovement.Move(point, mSpeed))
                    return ActionResult.Running;
            }
            if (float.IsPositiveInfinity(mSearchLingerUntil))
                mSearchLingerUntil = Time.time + 2f;
            if (Time.time < mSearchLingerUntil) return ActionResult.Running;
            mSensor.ExhaustSearch();
            return ActionResult.Success;
        }

        private bool Chase(SkeletonGoal goal)
        {
            mDestination = mSensor.PlayerPos.Value;
            mRepath = Time.time + 0.18f;
            var from = goal switch
            {
                SkeletonGoal.Protect => mSensor.SquadLeaderPos ?? mSelf.Position,
                SkeletonGoal.Support => mSensor.SquadMatePos ?? mSelf.Position,
                _ => mSelf.Position
            };
            float speed = goal == SkeletonGoal.Engage ? mSpeed : mSpeed * 1.3f;
            return mMovement.Approach(mDestination, from, false, speed);
        }

        internal ActionResult Execute(SkeletonAction kind, SkeletonGoal goal)
        {
            switch (kind)
            {
                case SkeletonAction.Jump:
                    return mMovement.TickJump(mSensor.JumpTarget);
                case SkeletonAction.Wander:
                    if (mMovement.Arrived)
                    {
                        mSensor.FinishPatrolLeg(true);
                        return ActionResult.Success;
                    }
                    if (!mMovement.Stuck()) return ActionResult.Running;
                    mSensor.FinishPatrolLeg(false);
                    return ActionResult.Failed;
                case SkeletonAction.Search:
                    return Search();
                case SkeletonAction.Attack:
                case SkeletonAction.Kill:
                    return Strike(goal, kind == SkeletonAction.Kill);
                case SkeletonAction.Chase:
                    if (mSensor.InRange && (goal == SkeletonGoal.Finish || mMovement.Arrived || !mSensor.Crowded &&
                        (mSelf.Position - mSelf.Reservation.Value).sqrMagnitude < 0.36f))
                        return ActionResult.Success;
                    if (Time.time >= mRepath && (mDestination - mSensor.PlayerPos.Value).sqrMagnitude > 0.16f)
                    {
                        if (!Chase(goal)) return ActionResult.Failed;
                    }
                    if (mMovement.Arrived) return ActionResult.Failed;
                    break;
                case SkeletonAction.Flank:
                    if (mMovement.Arrived)
                    {
                        mSensor.FlankedAt = Time.time;
                        return ActionResult.Success;
                    }
                    break;
                case SkeletonAction.Escort:
                    if (goal == SkeletonGoal.Recover && mSensor.CoveragePos.HasValue &&
                        mSensor.CoveragePos != mSelf.Reservation) return ActionResult.Failed;
                    if (mMovement.Arrived) return goal == SkeletonGoal.KeepDistance || mSensor.AtCover ||
                        mSensor.Distance >= 5f ? ActionResult.Success : ActionResult.Failed;
                    break;
                case SkeletonAction.Hide:
                    if (!mSensor.AtCover || !SkeletonSensor.Covered(mSelf.Position, mPlayer.transform.position))
                        return ActionResult.Failed;
                    Heal();
                    return mSelf.Health >= 75f ? ActionResult.Success : ActionResult.Running;
            }
            return mMovement.Stuck() ? ActionResult.Failed : ActionResult.Running;
        }

        internal void Heal()
        {
            if (Time.time - mSelf.LastHit >= 2f)
                mSelf.Health = Mathf.Min(100f, mSelf.Health + mHealRate * Time.deltaTime);
        }

        private ActionResult Strike(SkeletonGoal goal, bool kill)
        {
            if (!Swinging)
            {
                if (!mSensor.InRange) return ActionResult.Failed;
                if (Time.time < mSelf.ReadyAt || !Facing()) return ActionResult.Running;
                Swinging = true;
                mSwingStart = Time.time;
                mHitChecked = mHit = false;
                mSelf.ReadyAt = Time.time + mAttackDuration + 0.56f;
                if (goal == SkeletonGoal.Counter) mSensor.CounteredAt = Time.time;
                mAnimator.SetFloat("AttackSpeed", 0.75f / mAttackDuration);
                mAnimator.SetTrigger("Attack");
                if (mVfx != null) mVfx.NotifyAnimatorTrigger(mAnimator, "Attack");
            }
            float phase = (Time.time - mSwingStart) / mAttackDuration;
            if (!mHitChecked && phase >= 0.48f)
            {
                mHitChecked = true;
                if (mSensor.InRange && Facing() && (mAttackHitbox == null ||
                        mAttackHitbox.Contains(mPlayerCollider, mAnimator.transform, mAnimator.transform.forward)))
                {
                    float before = mPlayer.Health;
                    mPlayer.ReceiveHit(Damage, mSelf.Position);
                    mHit = mPlayer.Health < before;
                }
            }
            if (phase < 1f) return ActionResult.Running;
            return mHit && (!kill || mPlayer.Health <= 0f) ? ActionResult.Success : ActionResult.Failed;
        }

        private bool Facing()
        {
            var delta = Vector3.ProjectOnPlane(mPlayer.transform.position - mSelf.Position, Vector3.up);
            return delta.sqrMagnitude < 0.01f || Vector3.Dot(mAnimator.transform.forward, delta.normalized) >= 0.7f;
        }

        internal void Stop()
        {
            mMovement.CancelJump();
            Swinging = false;
            mSelf.Withdrawing = false;
            mMovement.Stop();
        }
    }
}
