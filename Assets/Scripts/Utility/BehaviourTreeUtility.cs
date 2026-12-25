using System;
using QFramework;

namespace Holygrail
{
    public sealed class BehaviourTreeUtility : IUtility
    {
        internal BehaviourTreeSequence Sequence(params BehaviourTreeStep[] steps)
        {
            return new BehaviourTreeSequence(steps);
        }

        internal BehaviourTreeStep Condition(Func<bool> check)
        {
            return Action(() => check() ? BehaviourTreeStatus.Success : BehaviourTreeStatus.Failed);
        }

        internal BehaviourTreeStep Action(Func<BehaviourTreeStatus> update, Action enter = null, Action exit = null)
        {
            return new BehaviourTreeStep(update, enter, exit);
        }
    }

    internal enum BehaviourTreeStatus
    {
        Running,
        Success,
        Failed,
        Interrupted
    }

    internal sealed class BehaviourTreeStep
    {
        private readonly Action mEnter;
        private readonly Func<BehaviourTreeStatus> mUpdate;
        private readonly Action mExit;

        public BehaviourTreeStep(Func<BehaviourTreeStatus> update, Action enter = null, Action exit = null)
        {
            mEnter = enter;
            mUpdate = update;
            mExit = exit;
        }

        public void Enter() => mEnter?.Invoke();
        public BehaviourTreeStatus Tick() => mUpdate();
        public void Exit() => mExit?.Invoke();

    }

    internal sealed class BehaviourTreeSequence
    {
        private readonly BehaviourTreeStep[] mSteps;
        private int mIndex;
        private bool mEntered;
        private BehaviourTreeStatus mStatus;

        public BehaviourTreeSequence(params BehaviourTreeStep[] steps)
        {
            mSteps = steps;
        }

        public BehaviourTreeStatus Tick()
        {
            while (mStatus == BehaviourTreeStatus.Running && mIndex < mSteps.Length)
            {
                var step = mSteps[mIndex];
                if (!mEntered)
                {
                    mEntered = true;
                    step.Enter();
                }

                var result = step.Tick();
                if (result == BehaviourTreeStatus.Running)
                {
                    return result;
                }

                mEntered = false;
                step.Exit();
                mIndex++;
                if (result != BehaviourTreeStatus.Success)
                {
                    mStatus = result;
                }
            }

            if (mStatus == BehaviourTreeStatus.Running)
            {
                mStatus = BehaviourTreeStatus.Success;
            }
            return mStatus;
        }

        public void Abort()
        {
            if (mStatus != BehaviourTreeStatus.Running)
            {
                return;
            }

            mStatus = BehaviourTreeStatus.Interrupted;
            if (mEntered)
            {
                mEntered = false;
                mSteps[mIndex].Exit();
            }
        }
    }
}
