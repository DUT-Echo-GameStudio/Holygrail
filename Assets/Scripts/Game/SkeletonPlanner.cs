using System;
using System.Collections.Generic;
using ReGoap.Core;
using ReGoap.Planner;

namespace Holygrail
{
    internal sealed class SkeletonPlanner : IReGoapAgent<string, bool>, IReGoapMemory<string, bool>, IDisposable
    {
        private const string InRange = "inRange";
        private const string Struck = "struck";
        private readonly ReGoapPlanner<string, bool> mPlanner = new ReGoapPlanner<string, bool>(
            new ReGoapPlannerSettings { UsingDynamicActions = true, MaxIterations = 32, MaxNodesToExpand = 32 });
        private readonly ReGoapState<string, bool> mWorld = ReGoapState<string, bool>.Instantiate();
        private readonly Goal mGoal = new Goal();
        private readonly List<IReGoapGoal<string, bool>> mGoals;
        private readonly List<IReGoapAction<string, bool>> mActions;
        private readonly Dictionary<string, bool> mPlanValues = new Dictionary<string, bool>();

        public SkeletonPlanner()
        {
            mGoals = new List<IReGoapGoal<string, bool>> { mGoal };
            mActions = new List<IReGoapAction<string, bool>>
            {
                new ActionStep(DirectorBehavior.Hunt, null, InRange),
                new ActionStep(DirectorBehavior.Attack, InRange, Struck)
            };
        }

        public DirectorBehavior Decide(bool inRange, float huntWeight, float attackWeight)
        {
            mWorld.Set(InRange, inRange);
            mWorld.Set(Struck, false);
            ((ActionStep)mActions[0]).SetWeight(huntWeight);
            ((ActionStep)mActions[1]).SetWeight(attackWeight);
            var plan = mPlanner.Plan(this)?.GetPlan();
            return plan != null && plan.Count > 0
                ? ((ActionStep)plan.Peek().Action).Behavior : DirectorBehavior.Wait;
        }

        public IReGoapMemory<string, bool> GetMemory() => this;
        public ReGoapState<string, bool> GetWorldState() => mWorld;
        public IReGoapGoal<string, bool> GetCurrentGoal() => mGoal;
        public void WarnPossibleGoal(IReGoapGoal<string, bool> goal) { }
        public bool IsActive() => true;
        public List<ReGoapActionState<string, bool>> GetStartingPlan() => null;
        public bool GetPlanValue(string key) => mPlanValues.TryGetValue(key, out var value) && value;
        public void SetPlanValue(string key, bool value) => mPlanValues[key] = value;
        public bool HasPlanValue(string key) => mPlanValues.ContainsKey(key);
        public List<IReGoapGoal<string, bool>> GetGoalsSet() => mGoals;
        public List<IReGoapAction<string, bool>> GetActionsSet() => mActions;
        public ReGoapState<string, bool> InstantiateNewState() => ReGoapState<string, bool>.Instantiate();

        public void Dispose()
        {
            mWorld.Recycle();
            mGoal.GetGoalState().Recycle();
            foreach (ActionStep step in mActions) step.Dispose();
        }

        private sealed class Goal : IReGoapGoal<string, bool>
        {
            private readonly ReGoapState<string, bool> mGoal = ReGoapState<string, bool>.Instantiate();
            private Queue<ReGoapActionState<string, bool>> mPlan;

            public Goal() => mGoal.Set(Struck, true);
            public void Run(Action<IReGoapGoal<string, bool>> callback) => throw new NotSupportedException();
            public Queue<ReGoapActionState<string, bool>> GetPlan() => mPlan;
            public string GetName() => "Strike player";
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
            private float mWeight;
            public DirectorBehavior Behavior { get; }

            public ActionStep(DirectorBehavior behavior, string precondition, string effect)
            {
                Behavior = behavior;
                if (precondition != null) mPreconditions.Set(precondition, true);
                mEffects.Set(effect, true);
            }

            public void SetWeight(float weight) => mWeight = weight;
            public List<ReGoapState<string, bool>> GetSettings(GoapActionStackData<string, bool> data) => mSettings;
            // ReGoap plans on snapshots. NpcBehaviourTree runs the selected action on the main thread.
            public void Run(IReGoapAction<string, bool> previous, IReGoapAction<string, bool> next,
                ReGoapState<string, bool> settings, ReGoapState<string, bool> goal,
                Action<IReGoapAction<string, bool>> done, Action<IReGoapAction<string, bool>> fail)
                => throw new NotSupportedException();
            public void PlanEnter(IReGoapAction<string, bool> previous, IReGoapAction<string, bool> next,
                ReGoapState<string, bool> settings, ReGoapState<string, bool> goal) { }
            public void PlanExit(IReGoapAction<string, bool> previous, IReGoapAction<string, bool> next,
                ReGoapState<string, bool> settings, ReGoapState<string, bool> goal) { }
            public void Exit(IReGoapAction<string, bool> next) { }
            public string GetName() => Behavior.ToString();
            public bool IsActive() => false;
            public bool IsInterruptable() => true;
            public void AskForInterruption() { }
            public ReGoapState<string, bool> GetPreconditions(GoapActionStackData<string, bool> data) => mPreconditions;
            public ReGoapState<string, bool> GetEffects(GoapActionStackData<string, bool> data) => mEffects;
            public bool CheckProceduralCondition(GoapActionStackData<string, bool> data) => mWeight > 0f;
            public float GetCost(GoapActionStackData<string, bool> data) => 1f / mWeight;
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
