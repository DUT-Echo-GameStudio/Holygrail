using QFramework;
using UnityEngine;
using UnityEngine.AI;

namespace Holygrail
{
    public sealed class DirectorController : MonoBehaviour
    {
        public const string OrangeInvitation = "director_orange_invitation";
        public const string TealInvitation = "director_teal_invitation";
        private const string PlayerId = "player";
        private const string SignalArea = "signal_platform";

        [SerializeField] private Transform mPlayer;
        [SerializeField] private NpcInteractable mOrange;
        [SerializeField] private NpcInteractable mTeal;
        [SerializeField] private PlayerCombat mPlayerCombat;
        [SerializeField] private PirateEnemy mPiratePrefab;
        [SerializeField] private Font mPirateFont;

        private DirectorSystem mDirector;
        private DirectorModel mModel;
        private IStoryModel mStory;
        private IUnRegister mResetSubscription;
        private NpcInteractable mActor;
        private DirectorRun mRun;
        private BehaviourTreeUtility mBehaviourTree;
        private BehaviourTreeSequence mSequence;
        private Vector3 mOrangeHome;
        private Vector3 mTealHome;
        private bool mPlayerInArea;
        private bool mAttemptedThisVisit;
        private bool mInvitationCompleted;
        private bool mArrived;
        private NpcBehaviourTree mOrangeTree;
        private NpcBehaviourTree mTealTree;
        private PirateEnemy mPirate;
        private Vector3 mSpawnCenter;
        private float mFightTime;
        private string mDebugResult = "";

        public string InvitingActorId => mActor == null ? "" : mActor.Id;
        public bool IsCombatDrillRunning => mOrangeTree != null && mOrangeTree.Fighting;
        internal string CombatDrillStatus => IsCombatDrillRunning
            ? $"阿橙  {ActionName(mOrangeTree.CurrentAction)}  {mOrangeTree.Health:0}/{mOrangeTree.Stamina:0}\n" +
              $"阿青  {ActionName(mTealTree.CurrentAction)}  {mTealTree.Health:0}/{mTealTree.Stamina:0}"
            : mPirate != null ? $"玩家 HP  {mPlayerCombat.Health:0}/100    海盗  1" : mDebugResult;
        internal string CombatDrillBlockedReason =>
            mStory == null ? "正在初始化" :
            mStory.IsDialogueActive.Value ? "请先结束当前对话" :
            mSequence != null ? "请等 NPC 完成结盟行动" : "";

        public void Configure(PlayerCombat player, NpcInteractable orange, NpcInteractable teal,
            PirateEnemy piratePrefab, Font pirateFont)
        {
            mPlayer = player.transform;
            mPlayerCombat = player;
            mOrange = orange;
            mTeal = teal;
            mPiratePrefab = piratePrefab;
            mPirateFont = pirateFont;
        }

        private void Start()
        {
            mDirector = Global.Interface.GetSystem<DirectorSystem>();
            mBehaviourTree = Global.Interface.GetUtility<BehaviourTreeUtility>();
            mModel = Global.Interface.GetModel<DirectorModel>();
            mStory = Global.Interface.GetModel<IStoryModel>();
            mOrangeHome = mOrange.transform.position;
            mTealHome = mTeal.transform.position;
            mOrangeTree = mOrange.GetComponentInChildren<NpcBehaviourTree>();
            mTealTree = mTeal.GetComponentInChildren<NpcBehaviourTree>();
            mSpawnCenter = mPlayer.position + Vector3.forward * 3.1f;
            mResetSubscription = Global.Interface.RegisterEvent<StoryResetEvent>(_ => ResetVisit());
        }

        private void Update()
        {
            if (IsCombatDrillRunning)
            {
                if (mStory.IsDialogueActive.Value)
                {
                    StopCombatDrill("进入对话");
                }
                else
                {
                    mFightTime += Time.deltaTime;
                    mOrangeTree.Step(Time.deltaTime);
                    mTealTree.Step(Time.deltaTime);
                    if (mOrangeTree.Health <= 0 || mTealTree.Health <= 0)
                    {
                        StopCombatDrill(mOrangeTree.Health <= 0 ? "阿青赢了" : "阿橙赢了");
                    }
                    else if (mFightTime >= 22f)
                    {
                        StopCombatDrill("时间到");
                    }
                }
            }

            var offset = mPlayer.position - transform.position;
            bool inside = offset.x * offset.x + offset.z * offset.z <= 1.6f * 1.6f &&
                          Mathf.Abs(offset.y) <= 0.85f;
            if (inside != mPlayerInArea)
            {
                mPlayerInArea = inside;
                mDirector.TrySetActorArea(PlayerId, inside ? SignalArea : null);
                if (!inside)
                {
                    StopInvitation();
                    mAttemptedThisVisit = false;
                }
            }

            if (mStory.StoryCompleted.Value)
            {
                StopInvitation();
                return;
            }

            if (mSequence != null)
            {
                var status = mSequence.Tick();
                if (status != BehaviourTreeStatus.Running)
                {
                    FinishSequence(status);
                }
                return;
            }

            if (inside && !mAttemptedThisVisit && !mInvitationCompleted &&
                !IsCombatDrillRunning && !mStory.IsDialogueActive.Value &&
                mStory.HasMetOrange.Value && mStory.HasMetTeal.Value)
            {
                StartCompetition();
            }
        }

        public bool TryStartCombatDrill()
        {
            if (IsCombatDrillRunning || CombatDrillBlockedReason.Length != 0)
            {
                return false;
            }

            if (mOrangeTree == null || mTealTree == null)
            {
                return false;
            }
            var center = transform.position - Vector3.forward * 5.6f;
            mOrangeTree.Begin(mTealTree, center, center - Vector3.right * 2.1f, 1f);
            mTealTree.Begin(mOrangeTree, center, center + Vector3.right * 2.1f, 1f);
            mFightTime = 0;
            mDebugResult = "";
            return true;
        }

        public void ToggleCombatDrill()
        {
            if (IsCombatDrillRunning)
            {
                StopCombatDrill("已停止");
            }
            else
            {
                TryStartCombatDrill();
            }
        }

        private void StopCombatDrill(string reason)
        {
            if (!IsCombatDrillRunning)
            {
                return;
            }
            mOrangeTree.End();
            mTealTree.End();
            mDebugResult = reason;
        }

        public void SpawnPirate()
        {
            if (mStory == null || mStory.IsDialogueActive.Value || mPiratePrefab == null)
            {
                return;
            }
            if (!NavMesh.SamplePosition(mSpawnCenter, out var spawn, 0.8f, NavMesh.AllAreas))
            {
                mDebugResult = "海盗出生点没有导航";
                return;
            }
            mPlayerCombat.Restore();
            mPirate = Instantiate(mPiratePrefab, spawn.position + Vector3.up, Quaternion.identity, transform);
            mPirate.name = "海盗";
            mPirate.Spawn(mPlayerCombat, mPirateFont);
        }

        private void ClearPirates()
        {
            if (mPirate != null)
            {
                mPirate.Despawn();
                mPirate = null;
            }
        }

        private static string ActionName(DirectorBehavior action)
        {
            switch (action)
            {
                case DirectorBehavior.Hunt: return "追击";
                case DirectorBehavior.Attack: return "攻击";
                case DirectorBehavior.Strafe: return "绕行";
                case DirectorBehavior.Guard: return "防御";
                case DirectorBehavior.Stagger: return "失衡";
                case DirectorBehavior.Retreat: return "撤退";
                case DirectorBehavior.Recover: return "恢复";
                default: return "待机";
            }
        }

        private void StartCompetition()
        {
            mAttemptedThisVisit = true;
            var target = new DirectorTarget(DirectorTargetKind.Area, SignalArea);
            var orangeChoice = DirectorDecision.Choose(mDirector, mOrange.Id, target, default, true, out _);
            var tealChoice = DirectorDecision.Choose(mDirector, mTeal.Id, target, default, true, out _);
            // 同分时优先选择玩家信任度更高的角色，信任度也相同则阿橙先提交。
            bool preferOrange = mStory.OrangeTrust.Value >= mStory.TealTrust.Value;
            var first = preferOrange ? mOrange : mTeal;
            var second = preferOrange ? mTeal : mOrange;
            var firstChoice = preferOrange ? orangeChoice : tealChoice;
            var secondChoice = preferOrange ? tealChoice : orangeChoice;

            TryEnter(first, firstChoice, target);
            TryEnter(second, secondChoice, target);
        }

        private void TryEnter(NpcInteractable actor, DirectorBehavior behavior, DirectorTarget target)
        {
            if (behavior != DirectorBehavior.Explore || !mDirector.TryStartBehavior(actor.Id, behavior, target, out var run))
            {
                return;
            }

            mActor = actor;
            mRun = run;
            mArrived = false;
            var destination = transform.position + new Vector3(actor == mOrange ? -0.85f : 0.85f, 0f, 0.9f);
            destination.y = actor.transform.position.y;
            mSequence = mBehaviourTree.Sequence(mBehaviourTree.Action(() =>
            {
                actor.transform.position = Vector3.MoveTowards(actor.transform.position, destination, 2.4f * Time.deltaTime);
                return actor.transform.position == destination ? BehaviourTreeStatus.Success : BehaviourTreeStatus.Running;
            }), mBehaviourTree.Condition(() => mArrived = mDirector.TryConfirmArrival(actor.Id, run.Id)));
        }

        private void FinishSequence(BehaviourTreeStatus status)
        {
            var behavior = mRun.Behavior;
            mDirector.TryFinishBehavior(mActor.Id, mRun.Id);
            mSequence = null;

            if (status == BehaviourTreeStatus.Success && behavior == DirectorBehavior.Explore)
            {
                StartInvitation();
            }
            else if (status == BehaviourTreeStatus.Success && behavior == DirectorBehavior.SeekAlly)
            {
                mInvitationCompleted = true;
                mActor = null;
            }
            else
            {
                ReturnActorHome();
            }
        }

        private void StartInvitation()
        {
            var actor = mActor;
            var knownPlayer = new DirectorTarget(DirectorTargetKind.Actor, PlayerId);
            var behavior = DirectorDecision.Choose(mDirector, actor.Id, default, knownPlayer, true, out var target);
            if (behavior != DirectorBehavior.SeekAlly || !mDirector.TryStartBehavior(actor.Id, behavior, target, out var run))
            {
                ReturnActorHome();
                return;
            }

            mRun = run;
            DialogueFinishedEvent? finished = null;
            IUnRegister subscription = null;
            mSequence = mBehaviourTree.Sequence(
                mBehaviourTree.Condition(() => mPlayerInArea && mArrived),
                mBehaviourTree.Action(
                    () => !finished.HasValue
                        ? BehaviourTreeStatus.Running
                        : finished.Value.Result == DialogueResult.Completed ? BehaviourTreeStatus.Success : BehaviourTreeStatus.Failed,
                    () =>
                    {
                        subscription = Global.Interface.RegisterEvent<DialogueFinishedEvent>(result =>
                        {
                            if (result.SessionId == run.Id)
                            {
                                finished = result;
                            }
                        });
                        var block = actor == mOrange ? OrangeInvitation : TealInvitation;
                        Global.Interface.SendCommand(new StartDialogueCommand(actor.Id, actor.DisplayName, block, run.Id));
                    },
                    () =>
                    {
                        subscription?.UnRegister();
                        if (mStory.ActiveDirectorDialogueId == run.Id)
                        {
                            Global.Interface.SendCommand(new EndDialogueCommand("", "", "", false,
                                run.Id, DialogueResult.Cancelled));
                        }
                    }),
                mBehaviourTree.Condition(() => finished.HasValue &&
                    mDirector.TryApplyInvitation(actor.Id, run.Id, finished.Value.ChoiceId)));
        }

        private void StopInvitation()
        {
            if (mSequence != null)
            {
                mSequence.Abort();
                FinishSequence(BehaviourTreeStatus.Interrupted);
            }
        }

        private void ReturnActorHome()
        {
            mActor.transform.position = mActor == mOrange ? mOrangeHome : mTealHome;
            mDirector.TrySetActorArea(mActor.Id, null);
            mActor = null;
        }

        private void ResetVisit()
        {
            StopCombatDrill("剧情重置");
            ClearPirates();
            mPlayerCombat.Restore();
            StopInvitation();
            mOrange.transform.position = mOrangeHome;
            mTeal.transform.position = mTealHome;
            mPlayerInArea = false;
            mAttemptedThisVisit = false;
            mInvitationCompleted = false;
        }

        private void OnDestroy()
        {
            mResetSubscription?.UnRegister();
            if (mDirector != null)
            {
                StopCombatDrill("离开场景");
                StopInvitation();
                mDirector.Reset();
            }
        }
    }
}
