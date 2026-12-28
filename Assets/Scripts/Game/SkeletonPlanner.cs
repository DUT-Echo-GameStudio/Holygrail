using System;
using System.Collections.Generic;
using ReGoap.Core;
using ReGoap.Planner;

namespace Holygrail
{
    internal sealed class SkeletonPlanner : IReGoapAgent<string, bool>, IReGoapMemory<string, bool>, IDisposable
    {
        private readonly ReGoapPlanner<string, bool> mPlanner = new ReGoapPlanner<string, bool>(
            new ReGoapPlannerSettings { UsingDynamicActions = true, MaxIterations = 32, MaxNodesToExpand = 32 });
        private readonly ReGoapState<string, bool> mWorld = ReGoapState<string, bool>.Instantiate();
        private readonly Goal mGoal = new Goal();
        private readonly List<IReGoapGoal<string, bool>> mGoals;
        private readonly List<IReGoapAction<string, bool>> mActions;
        private readonly Dictionary<string, bool> mPlanValues = new Dictionary<string, bool>();

        private readonly SkeletonCombat mCombat;
        private readonly DirectorSystem mDirector;
        private readonly string mId;
        private DirectorRun mRun;
        private ActionStep mActive;
        private float mRetry;
        internal SkeletonGoal Objective { get; private set; }
        internal SkeletonAction? Current => mActive?.Kind;
        internal string PlanText { get; private set; } = "";

        internal SkeletonPlanner(SkeletonCombat combat, DirectorSystem director, string id)
        {
            mCombat = combat;
            mDirector = director;
            mId = id;
            mGoals = new List<IReGoapGoal<string, bool>> { mGoal };
            mActions = new List<IReGoapAction<string, bool>>
            {
                new ActionStep(this, SkeletonAction.Wander, DirectorBehavior.Wander, "patrolPoint", "patrolled"),
                new ActionStep(this, SkeletonAction.Search, DirectorBehavior.Hunt, "trail", "searched"),
                new ActionStep(this, SkeletonAction.Jump, DirectorBehavior.Hunt, "jumpTarget", "routeOpen"),
                new ActionStep(this, SkeletonAction.Chase, DirectorBehavior.Hunt, "known", "near"),
                new ActionStep(this, SkeletonAction.Attack, DirectorBehavior.Attack, "near", "hit"),
                new ActionStep(this, SkeletonAction.Kill, DirectorBehavior.Attack, "near", "dead"),
                new ActionStep(this, SkeletonAction.Flank, DirectorBehavior.Strafe, "known", "flanked"),
                new ActionStep(this, SkeletonAction.Escort, DirectorBehavior.Retreat, "known", "safe"),
                new ActionStep(this, SkeletonAction.Hide, DirectorBehavior.Recover, "safe", "healed")
            };
        }

        private void Plan(SkeletonSensor sensor)
        {
            bool hasPatrolPoint = Objective == SkeletonGoal.Patrol &&
                (sensor.JumpTarget.HasValue || sensor.GetPatrolPoint().HasValue);
            if (Objective == SkeletonGoal.Patrol && !hasPatrolPoint)
            {
                mRetry = UnityEngine.Time.time + 0.4f;
                return;
            }

            mWorld.Clear();
            mWorld.Set("patrolPoint", hasPatrolPoint);
            mWorld.Set("trail", sensor.TargetPrevPosList.Count > 0);
            mWorld.Set("known", sensor.PlayerPos.HasValue);
            mWorld.Set("jumpTarget", sensor.JumpTarget.HasValue);
            mWorld.Set("routeOpen", !sensor.JumpTarget.HasValue);
            mWorld.Set("near", sensor.InRange && !sensor.JumpTarget.HasValue);
            mWorld.Set("safe", sensor.AtCover);
            mWorld.Set("wounded", sensor.PlayerHealth <= SkeletonCombat.Damage);
            mWorld.Set("cover", sensor.CoveragePos.HasValue);
            string desired = Objective switch
            {
                SkeletonGoal.Patrol => "patrolled",
                SkeletonGoal.Search => "searched",
                SkeletonGoal.Recover => sensor.CoveragePos.HasValue && !sensor.JumpTarget.HasValue ? "healed" : "safe",
                SkeletonGoal.KeepDistance => "safe",
                SkeletonGoal.Reposition => "flanked",
                SkeletonGoal.Finish => "dead",
                _ => "hit"
            };
            mGoal.GetGoalState().Clear();
            mGoal.GetGoalState().Set(desired, true);
            foreach (ActionStep action in mActions)
                action.Weight = mDirector.GetTransitionWeight(mId, action.Behavior, action.Target);
            if (mPlanner.Plan(this) == null)
            {
                mRetry = UnityEngine.Time.time + 0.4f;
                return;
            }
            PlanText = "";
            foreach (var step in mGoal.GetPlan())
                PlanText += (PlanText.Length == 0 ? "" : " > ") + step.Action.GetName();
        }

        internal void Tick(SkeletonSensor sensor, SkeletonGoal desired)
        {
            bool keepJump = Current == SkeletonAction.Jump && sensor.JumpTarget.HasValue &&
                (desired == SkeletonGoal.Engage || desired == SkeletonGoal.Finish);
            if (!keepJump && Objective != desired && !mCombat.Swinging && !mCombat.Jumping)
            {
                Cancel();
                Objective = desired;
                mRetry = 0;
            }
            if (Objective == SkeletonGoal.Idle || UnityEngine.Time.time < mRetry) return;
            if (sensor.JumpTarget.HasValue && mActive?.Kind is SkeletonAction.Chase or SkeletonAction.Search
                && !mCombat.Swinging)
                Cancel();

            if (mActive == null)
            {
                if (mGoal.GetPlan().Count == 0) Plan(sensor);
                if (mGoal.GetPlan().Count == 0) return;
                mActive = (ActionStep)mGoal.GetPlan().Dequeue().Action;
                var next = mGoal.GetPlan().Count > 0 ? mGoal.GetPlan().Peek().Action : null;
                mActive.Run(null, next, null, mGoal.GetGoalState(), Complete, Fail);
            }
            mActive?.Tick();
        }

        private void Complete(IReGoapAction<string, bool> step)
        {
            if (step is ActionStep action && action.Kind == SkeletonAction.Jump)
                mGoal.GetPlan().Clear();
            step.Exit(mGoal.GetPlan().Count == 0 ? null : mGoal.GetPlan().Peek().Action);
            mActive = null;
            if (mGoal.GetPlan().Count == 0) PlanText = "";
        }

        private void Fail(IReGoapAction<string, bool> step)
        {
            step.Exit(null);
            mActive = null;
            mGoal.GetPlan().Clear();
            PlanText = "";
            mRetry = UnityEngine.Time.time + 0.2f;
        }

        internal void Cancel(bool clearObjective = false)
        {
            mActive?.Exit(null);
            mActive = null;
            mGoal.GetPlan().Clear();
            PlanText = "";
            if (clearObjective) Objective = SkeletonGoal.Idle;
        }

        public IReGoapMemory<string, bool> GetMemory() => this;
        public ReGoapState<string, bool> GetWorldState() => mWorld;
        public IReGoapGoal<string, bool> GetCurrentGoal() => mGoal;
        public void WarnPossibleGoal(IReGoapGoal<string, bool> goal) { }
        public bool IsActive() => true;
        public List<ReGoapActionState<string, bool>> GetStartingPlan() => new List<ReGoapActionState<string, bool>>(mGoal.GetPlan());
        public bool GetPlanValue(string key) => mPlanValues.TryGetValue(key, out var value) && value;
        public void SetPlanValue(string key, bool value) => mPlanValues[key] = value;
        public bool HasPlanValue(string key) => mPlanValues.ContainsKey(key);
        public List<IReGoapGoal<string, bool>> GetGoalsSet() => mGoals;
        public List<IReGoapAction<string, bool>> GetActionsSet() => mActions;
        public ReGoapState<string, bool> InstantiateNewState() => ReGoapState<string, bool>.Instantiate();

        public void Dispose()
        {
            Cancel();
            mWorld.Recycle();
            mGoal.GetGoalState().Recycle();
            foreach (ActionStep step in mActions) step.Dispose();
        }

        private sealed class Goal : IReGoapGoal<string, bool>
        {
            private readonly ReGoapState<string, bool> mGoal = ReGoapState<string, bool>.Instantiate();
            private Queue<ReGoapActionState<string, bool>> mPlan = new Queue<ReGoapActionState<string, bool>>();
            public void Run(Action<IReGoapGoal<string, bool>> callback) => callback(this);
            public Queue<ReGoapActionState<string, bool>> GetPlan() => mPlan;
            public string GetName() => mGoal.ToString();
            public void Precalculations(IGoapPlanner<string, bool> planner) { }
            public bool IsGoalPossible() => true;
            public ReGoapState<string, bool> GetGoalState() => mGoal;
            public float GetPriority() => 1f;
            public void SetPlan(Queue<ReGoapActionState<string, bool>> plan) => mPlan = plan;
            public float GetErrorDelay() => 0f;
        }

        private sealed class ActionStep : IReGoapAction<string, bool>, IDisposable
        {
            private readonly ReGoapState<string, bool> mPreconditions = ReGoapState<string, bool>.Instantiate();
            private readonly ReGoapState<string, bool> mEffects = ReGoapState<string, bool>.Instantiate();
            private readonly List<ReGoapState<string, bool>> mSettings = new List<ReGoapState<string, bool>> { null };
            private readonly SkeletonPlanner mOwner;
            private Action<IReGoapAction<string, bool>> mDone;
            private Action<IReGoapAction<string, bool>> mFail;
            internal float Weight;
            internal readonly SkeletonAction Kind;
            internal readonly DirectorBehavior Behavior;
            internal readonly DirectorTarget Target;

            internal ActionStep(SkeletonPlanner owner, SkeletonAction kind, DirectorBehavior behavior,
                string precondition, string effect)
            {
                mOwner = owner;
                Kind = kind;
                Behavior = behavior;
                if (behavior != DirectorBehavior.Retreat && behavior != DirectorBehavior.Recover &&
                    behavior != DirectorBehavior.Wander)
                    Target = new DirectorTarget(DirectorTargetKind.Actor, "player");
                mPreconditions.Set(precondition, true);
                if (kind != SkeletonAction.Jump) mPreconditions.Set("routeOpen", true);
                if (kind == SkeletonAction.Kill) mPreconditions.Set("wounded", true);
                if (kind == SkeletonAction.Hide) mPreconditions.Set("cover", true);
                mEffects.Set(effect, true);
            }

            public List<ReGoapState<string, bool>> GetSettings(GoapActionStackData<string, bool> data) => mSettings;
            public void Run(IReGoapAction<string, bool> previous, IReGoapAction<string, bool> next,
                ReGoapState<string, bool> settings, ReGoapState<string, bool> goal,
                Action<IReGoapAction<string, bool>> done, Action<IReGoapAction<string, bool>> fail)
            {
                mDone = done;
                mFail = fail;
                if (!mOwner.mDirector.TryStartBehavior(mOwner.mId, Behavior, Target, out mOwner.mRun) ||
                    !mOwner.mCombat.Begin(Kind, mOwner.Objective)) fail(this);
            }

            internal void Tick()
            {
                var result = mOwner.mCombat.Execute(Kind, mOwner.Objective);
                if (result == ActionResult.Success) mDone(this);
                else if (result == ActionResult.Failed) mFail(this);
            }

            public void Exit(IReGoapAction<string, bool> next)
            {
                mOwner.mCombat.Stop();
                if (mOwner.mRun.Id != 0)
                    mOwner.mDirector.TryFinishBehavior(mOwner.mId, mOwner.mRun.Id);
                mOwner.mRun = default;
                mDone = mFail = null;
            }
            public void PlanEnter(IReGoapAction<string, bool> previous, IReGoapAction<string, bool> next,
                ReGoapState<string, bool> settings, ReGoapState<string, bool> goal) { }
            public void PlanExit(IReGoapAction<string, bool> previous, IReGoapAction<string, bool> next,
                ReGoapState<string, bool> settings, ReGoapState<string, bool> goal) { }
            public string GetName() => Kind.ToString();
            public bool IsActive() => mDone != null;
            public bool IsInterruptable() => !mOwner.mCombat.Swinging && !mOwner.mCombat.Jumping;
            public void AskForInterruption() => mFail?.Invoke(this);
            public ReGoapState<string, bool> GetPreconditions(GoapActionStackData<string, bool> data) => mPreconditions;
            public ReGoapState<string, bool> GetEffects(GoapActionStackData<string, bool> data) => mEffects;
            public bool CheckProceduralCondition(GoapActionStackData<string, bool> data) => Weight > 0f;
            public float GetCost(GoapActionStackData<string, bool> data) => 1f / Weight;
            public void Precalculations(GoapActionStackData<string, bool> data) { }
            public string ToString(GoapActionStackData<string, bool> data) => GetName();

            public void Dispose()
            {
                mPreconditions.Recycle();
                mEffects.Recycle();
            }
        }
    }
}
