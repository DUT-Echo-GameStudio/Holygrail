using System;
using QFramework;
using UnityEngine;
using UnityEngine.AI;

namespace Holygrail
{
    [DisallowMultipleComponent]
    public sealed class NpcBehaviourTree : MonoBehaviour
    {
        [SerializeField] private NpcInteractable mNpc;
        [SerializeField] private Behaviour[] mBehaviours;
        [SerializeField, Range(0.5f, 2f)] private float mAggression = 1f;
        [SerializeField] private bool mAnimatedBody;
        [SerializeField, Min(1f)] private float mAnimatedTurnSpeed = 360f;
        [SerializeField] private float mCombatHeight;
        private DirectorSystem mDirector;
        private BehaviourTreeUtility mTree;
        private NpcBehaviourTree mOpponent;
        private PlayerCombat mPlayerTarget;
        private NavMeshAgent mAgent;
        private float mRepath;
        private bool mDifferentFloor;
        private Vector3 mChasePoint;
        private BehaviourTreeSequence mBranch;
        private Behaviour mAction;
        private DirectorRun mRun;
        private Vector3 mHome;
        private Quaternion mHomeRotation;
        private Vector3 mCenter;
        private Vector3 mLastSeen;
        private float mMemory;
        private float mElapsed;
        private float mCooldown;
        private float mStagger;
        private float mFrameDelta;
        private bool mHit;
        private bool mVisible;
        private float mTurn;

        private string mRuntimeActorId;
        public string ActorId => mRuntimeActorId ?? mNpc.Id;
        public string DisplayName => mNpc.DisplayName;
        public Transform Body => mNpc.transform;
        public const float MaxHealth = 100f;
        public float Health { get; private set; } = MaxHealth;
        public float Stamina { get; private set; }
        public bool Fighting => mOpponent != null || mPlayerTarget != null;
        public DirectorBehavior CurrentAction => mRun.Id == 0 ? DirectorBehavior.Wait : mRun.Behavior;
        public bool IsWindingUp => CurrentAction == DirectorBehavior.Attack && !mHit;
        internal float AttackDuration => mAction != null ? Mathf.Max(0.05f, mAction.Duration) : 0.75f;
        private Vector3 CombatPosition => Body.position + Vector3.up * mCombatHeight;
        [EntityInfo("血量")]
        private string DebugHealth => $"{Health:0}/{MaxHealth:0}";
        [EntityInfo("行为")]
        private string DebugAction => BehaviourName;
        public string BehaviourName => CurrentAction switch
        {
            DirectorBehavior.Hunt => "追击",
            DirectorBehavior.Attack => IsWindingUp ? "攻击 · 前摇" : "攻击 · 收招",
            DirectorBehavior.Strafe => "绕行",
            DirectorBehavior.Guard => "防御",
            DirectorBehavior.Stagger => "失衡",
            DirectorBehavior.Retreat => "撤退",
            DirectorBehavior.Recover => "恢复",
            _ => "待机"
        };

        public void Configure(NpcInteractable npc, Behaviour[] behaviours, float aggression)
        {
            mNpc = npc;
            mBehaviours = behaviours;
            mAggression = aggression;
        }

        internal void Begin(NpcBehaviourTree opponent, Vector3 center, Vector3 start, float turn)
        {
            mOpponent = opponent;
            Prepare(center, start, turn);
        }

        internal void BeginAgainstPlayer(PlayerCombat player)
        {
            mRuntimeActorId ??= $"{mNpc.Id}:{GetInstanceID()}";
            mPlayerTarget = player;
            mAgent = Body.GetComponent<NavMeshAgent>();
            mRepath = 0f;
            Prepare(Body.position, Body.position, 1f);
            mLastSeen = player.transform.position;
            mMemory = 2.5f;
        }

        private void Prepare(Vector3 center, Vector3 start, float turn)
        {
            mDirector = Global.Interface.GetSystem<DirectorSystem>();
            mTree = Global.Interface.GetUtility<BehaviourTreeUtility>();
            mHome = Body.position;
            mHomeRotation = Body.rotation;
            mCenter = center;
            mTurn = turn;
            mMemory = 0f;
            mCooldown = 0f;
            mStagger = 0f;
            Health = MaxHealth;
            Stamina = 100;
            Body.position = new Vector3(start.x, mHome.y, start.z);
        }

        internal void Step(float delta, Func<bool, bool, bool, bool, DirectorBehavior> selectAction = null)
        {
            if (!Fighting || Health <= 0)
            {
                return;
            }
            if (mPlayerTarget != null && (mPlayerTarget.Health <= 0 || mPlayerTarget.DebugInvisible))
            {
                if (mBranch != null) EndBranch();
                mMemory = 0f;
                return;
            }

            mFrameDelta = delta;
            mCooldown = Mathf.Max(0f, mCooldown - delta);
            mStagger = Mathf.Max(0f, mStagger - delta);
            Vector3 target = TargetPosition;
            Vector3 direction = Flat(target - Body.position);
            float distance = direction.magnitude;
            mDifferentFloor = mPlayerTarget != null && Mathf.Abs(target.y - CombatPosition.y) > 0.85f;
            Vector3 eye = CombatPosition + Vector3.up * 0.2f;
            mVisible = distance < 12f && !Physics.Linecast(eye, target + Vector3.up * 0.2f,
                1 << 0, QueryTriggerInteraction.Ignore);
            mMemory = Mathf.Max(0f, mMemory - delta);
            if (mVisible)
            {
                mLastSeen = target;
                mMemory = mPlayerTarget != null ? 2.5f : 1.1f;
            }
            // 近处的脚步可以在楼梯拐角丢失视线时继续提供追击方向。
            if (mPlayerTarget != null && distance < 10f)
            {
                mLastSeen = target;
                mMemory = 2.5f;
            }

            bool threatened = mVisible && distance < 2.5f && mOpponent != null && mOpponent.IsWindingUp;
            bool committed = CurrentAction == DirectorBehavior.Attack && mStagger <= 0f;
            if (!committed)
            {
                var next = selectAction == null
                    ? Choose(distance, threatened)
                    : FindBehaviour(selectAction(CanEngagePlayer(distance, FindAttackRange()),
                        mMemory > 0f, mStagger > 0f, mCooldown > 0f));
                if (next != mAction)
                {
                    EndBranch();
                    if (next != null)
                    {
                        StartBranch(next);
                    }
                }
            }
            if (mBranch != null && mBranch.Tick() != BehaviourTreeStatus.Running)
            {
                EndBranch();
            }
        }

        private Behaviour Choose(float distance, bool threatened)
        {
            Behaviour best = null;
            float bestScore = 0;
            foreach (var behaviour in mBehaviours)
            {
                if (behaviour == null)
                {
                    continue;
                }
                var action = behaviour.Action;
                var target = TargetFor(action);
                float transitionWeight = mDirector.GetTransitionWeight(ActorId, action, target);
                if (transitionWeight <= 0f)
                {
                    continue;
                }
                float score = Score(behaviour, distance, threatened) * behaviour.Weight * transitionWeight;
                if (behaviour == mAction)
                {
                    score *= 1.08f;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = behaviour;
                }
            }
            return best;
        }

        private Behaviour FindBehaviour(DirectorBehavior action)
        {
            foreach (var behaviour in mBehaviours)
            {
                if (behaviour != null && behaviour.Action == action) return behaviour;
            }
            return null;
        }

        private float Score(Behaviour behaviour, float distance, bool threatened)
        {
            if (mStagger > 0f)
            {
                return behaviour.Action == DirectorBehavior.Stagger ? 100f : 0f;
            }
            bool needsRest = Health < 40f ? Stamina < 75f : Stamina < 38f;
            if (mAction != null && (CurrentAction == DirectorBehavior.Recover || CurrentAction == DirectorBehavior.Retreat))
            {
                needsRest |= Stamina < 65f;
            }
            switch (behaviour.Action)
            {
                case DirectorBehavior.Attack:
                    if (mPlayerTarget != null)
                    {
                        return CanEngagePlayer(distance, behaviour.Range) && mCooldown <= 0f
                            ? 30f * mAggression : 0f;
                    }

                    return mVisible && !mDifferentFloor && !needsRest && mCooldown <= 0f && distance <= behaviour.Range &&
                           Mathf.Abs(TargetPosition.y - CombatPosition.y) < 1.25f &&
                           Stamina >= behaviour.StaminaCost ? (threatened ? 2f : 14f) * mAggression : 0f;
                case DirectorBehavior.Guard:
                    return threatened && Stamina >= 8f ? 32f : 0f;
                case DirectorBehavior.Retreat:
                    if (mPlayerTarget != null && CanEngagePlayer(distance, FindAttackRange()))
                    {
                        return 0f;
                    }
                    return mVisible && needsRest && distance < behaviour.Range ? 23f : 0f;
                case DirectorBehavior.Recover:
                    return needsRest && (!mVisible || distance >= behaviour.Range) ? 20f : 0f;
                case DirectorBehavior.Hunt:
                    return !needsRest && mCooldown <= 0f && mMemory > 0f &&
                           (mDifferentFloor || !mVisible || distance > behaviour.Range)
                        ? 12f * mAggression : 0f;
                case DirectorBehavior.Strafe:
                    return mVisible && (mPlayerTarget == null ||
                        mCooldown <= 0f || !CanEngagePlayer(distance, FindAttackRange())) ? 5f : 0f;
                case DirectorBehavior.Wait:
                    return 1f;
                default:
                    return 0f;
            }
        }

        private bool CanEngagePlayer(float distance, float range) =>
            mVisible && !mDifferentFloor && distance <= range;

        private float FindAttackRange()
        {
            foreach (var behaviour in mBehaviours)
            {
                if (behaviour != null && behaviour.Action == DirectorBehavior.Attack)
                {
                    return behaviour.Range;
                }
            }
            return 0f;
        }

        private void StartBranch(Behaviour behaviour)
        {
            mAction = behaviour;
            mElapsed = 0;
            mHit = false;
            mRepath = 0f;
            mBranch = mTree.Sequence(
                mTree.Condition(() => mDirector.TryStartBehavior(ActorId, behaviour.Action,
                    TargetFor(behaviour.Action), out mRun)),
                mTree.Action(Execute, () => Stamina = Mathf.Max(0f, Stamina - behaviour.StaminaCost),
                    () => FinishRun()));
        }

        private BehaviourTreeStatus Execute()
        {
            mElapsed += mFrameDelta;
            Vector3 forward = Flat((mVisible ? TargetPosition : mLastSeen) - Body.position).normalized;
            var result = BehaviourTreeStatus.Running;
            switch (CurrentAction)
            {
                case DirectorBehavior.Hunt:
                    if (mAgent != null)
                    {
                        FollowPlayer();
                    }
                    else
                    {
                        Move(forward, mAction.Speed);
                        Pose(forward, 9f);
                    }
                    break;
                case DirectorBehavior.Strafe:
                    Vector3 radial = Flat(Body.position - TargetPosition);
                    Vector3 side = Vector3.Cross(Vector3.up, forward) * mTurn;
                    if (mPlayerTarget == null && radial.magnitude < 1.75f)
                    {
                        side -= forward * 0.55f;
                    }
                    Move(side.normalized, mAction.Speed);
                    Pose(forward, 5f);
                    break;
                case DirectorBehavior.Attack:
                    float phase = mElapsed / mAction.Duration;
                    Pose(forward, phase < 0.48f ? -16f : 28f * (1f - Mathf.Clamp01(phase)));
                    if (!mHit && phase >= 0.48f)
                    {
                        mHit = true;
                        if (mVisible && !mDifferentFloor && Flat(TargetPosition - Body.position).magnitude <= mAction.Range + 0.15f &&
                            Mathf.Abs(TargetPosition.y - CombatPosition.y) < 1.25f)
                        {
                            if (mPlayerTarget != null)
                            {
                                mPlayerTarget.ReceiveHit(12f, Body.position);
                            }
                            else
                            {
                                mOpponent.ReceiveHit(forward);
                            }
                        }
                    }
                    if (phase >= 1f)
                    {
                        mCooldown = 0.56f;
                        result = BehaviourTreeStatus.Success;
                    }
                    break;
                case DirectorBehavior.Guard:
                    Pose(forward, -18f);
                    break;
                case DirectorBehavior.Retreat:
                    Move((-forward + Vector3.Cross(Vector3.up, forward) * mTurn * 0.65f).normalized, mAction.Speed);
                    Pose(forward, -12f);
                    break;
                case DirectorBehavior.Recover:
                    Stamina = Mathf.Min(100f, Stamina + mAction.Speed * mFrameDelta);
                    Pose(forward, Mathf.Sin(mElapsed * 7f) * 9f - 10f);
                    break;
                case DirectorBehavior.Stagger:
                    Pose(forward, -32f);
                    break;
                default:
                    Stamina = Mathf.Min(100f, Stamina + 8f * mFrameDelta);
                    if (mAnimatedBody && mPlayerTarget != null && mVisible)
                    {
                        Pose(forward, 0f);
                    }
                    break;
            }
            return result;
        }

        private void FollowPlayer()
        {
            if (!mAgent.isOnNavMesh)
            {
                return;
            }
            mAgent.speed = mAction.Speed;
            mAgent.isStopped = false;
            mAgent.stoppingDistance = mDifferentFloor ? 0.15f : 1.35f;
            mRepath -= mFrameDelta;
            if (mRepath <= 0f)
            {
                mRepath = 0.18f;
                var feet = mLastSeen - Vector3.up * 0.8f;
                if (NavMesh.SamplePosition(feet, out var hit, 0.85f, mAgent.areaMask) &&
                    (!mAgent.hasPath || (mChasePoint - hit.position).sqrMagnitude > 0.04f))
                {
                    mChasePoint = hit.position;
                    mAgent.SetDestination(hit.position);
                }
            }
            var direction = Flat(mAgent.desiredVelocity);
            Pose(direction.sqrMagnitude > 0.01f ? direction : Flat(TargetPosition - Body.position), 9f);
        }

        internal void ReceiveHit(Vector3 push, float damage = 19f)
        {
            bool guarding = CurrentAction == DirectorBehavior.Guard && Stamina >= 8f;
            Health = Mathf.Max(0f, Health - (guarding ? damage * 5f / 19f : damage));
            Stamina = Mathf.Max(0f, Stamina - (guarding ? 12f : 7f));
            if (!guarding)
            {
                mStagger = 0.34f;
                mCooldown = 0.28f;
                EndBranch();
                Move(push, 0.38f, 1f);
            }
        }

        private void Move(Vector3 direction, float speed, float step = -1f)
        {
            if (mAgent != null)
            {
                if (mAgent.isOnNavMesh)
                {
                    mAgent.Move(direction * speed * (step < 0f ? mFrameDelta : step));
                }
                return;
            }
            Vector3 current = Body.position;
            Vector3 proposed = current + direction * speed * (step < 0f ? mFrameDelta : step);
            Vector3 offset = Flat(proposed - mCenter);
            if (mPlayerTarget == null && offset.sqrMagnitude > 8.41f)
            {
                var limited = mCenter + offset.normalized * 2.9f;
                proposed = new Vector3(limited.x, current.y, limited.z);
            }
            if (Fighting && Flat(proposed - TargetPosition).sqrMagnitude < 1.1f)
            {
                return;
            }
            if (!Physics.Linecast(current, proposed, 1 << 0, QueryTriggerInteraction.Ignore))
            {
                Body.position = proposed;
            }
        }

        private void Pose(Vector3 forward, float lean)
        {
            if (forward.sqrMagnitude > 0.001f)
            {
                var facing = Quaternion.LookRotation(forward);
                Body.rotation = mAnimatedBody
                    ? Quaternion.RotateTowards(Body.rotation, facing, mAnimatedTurnSpeed * mFrameDelta)
                    : facing * Quaternion.Euler(lean, 0f, 0f);
            }
        }

        private DirectorTarget TargetFor(DirectorBehavior action)
        {
            return action == DirectorBehavior.Hunt || action == DirectorBehavior.Attack ||
                   action == DirectorBehavior.Strafe
                ? new DirectorTarget(DirectorTargetKind.Actor, mPlayerTarget != null ? "player" : mOpponent.ActorId) : default;
        }

        private Vector3 TargetPosition => mPlayerTarget != null
            ? mPlayerTarget.transform.position + Vector3.up * 0.8f : mOpponent.Body.position;

        private void FinishRun()
        {
            if (mRun.Id != 0)
            {
                mDirector.TryFinishBehavior(ActorId, mRun.Id);
                mRun = default;
            }
        }

        internal void CancelAction() => EndBranch();

        private void EndBranch()
        {
            mBranch?.Abort();
            mBranch = null;
            FinishRun();
            mAction = null;
            if (mAgent != null && mAgent.isOnNavMesh)
            {
                mAgent.ResetPath();
                mAgent.isStopped = true;
            }
        }

        internal void End()
        {
            EndBranch();
            mOpponent = null;
            bool wasDuel = mPlayerTarget == null;
            mPlayerTarget = null;
            if (wasDuel && mNpc != null)
            {
                Body.SetPositionAndRotation(mHome, mHomeRotation);
            }
        }

        private void OnDestroy() => FinishRun();

        private static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0f, value.z);
    }
}
