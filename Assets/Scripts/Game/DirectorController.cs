using QFramework;
using UnityEngine;
using UnityEngine.AI;

namespace Holygrail
{
    public sealed class DirectorController : MonoBehaviour
    {
        [SerializeField] private Transform mPlayer;
        [SerializeField] private NpcInteractable mOrange;
        [SerializeField] private NpcInteractable mTeal;
        [SerializeField] private PlayerCombat mPlayerCombat;
        [SerializeField] private PirateEnemy mPiratePrefab;
        [SerializeField] private SkeletonEnemy mSkeletonPrefab;
        [SerializeField] private Font mPirateFont;

        private DirectorSystem mDirector;
        private IStoryModel mStory;
        private IUnRegister mResetSubscription;
        private NpcBehaviourTree mOrangeTree;
        private NpcBehaviourTree mTealTree;
        private PirateEnemy mPirate;
        private Vector3 mSpawnCenter;
        private StationNavMesh mNavigation;
        private string mDebugResult = "";

        public bool IsCombatDrillRunning => mOrangeTree != null && mOrangeTree.Fighting;
        internal string CombatDrillStatus => IsCombatDrillRunning
            ? $"阿橙  {mOrangeTree.BehaviourName}  {mOrangeTree.Health:0}/{mOrangeTree.Stamina:0}\n" +
              $"阿青  {mTealTree.BehaviourName}  {mTealTree.Health:0}/{mTealTree.Stamina:0}"
            : mPirate != null ? $"玩家 HP  {mPlayerCombat.Health:0}/100    海盗  1" : mDebugResult;
        internal string CombatDrillBlockedReason =>
            mStory == null ? "正在初始化" :
            mStory.IsDialogueActive.Value ? "请先结束当前对话" :
            mOrangeTree == null || mTealTree == null ? "此场景没有对练角色" :
            "";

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

        private void OnEnable()
        {
            mDirector = Global.Interface.GetSystem<DirectorSystem>();
            mStory = Global.Interface.GetModel<IStoryModel>();
            mOrangeTree = mOrange ? mOrange.GetComponentInChildren<NpcBehaviourTree>() : null;
            mTealTree = mTeal ? mTeal.GetComponentInChildren<NpcBehaviourTree>() : null;
            mResetSubscription = Global.Interface.RegisterEvent<StoryResetEvent>(_ => ResetVisit());
        }

        private void Start()
        {
            mNavigation = FindObjectOfType<StationNavMesh>();
            mSpawnCenter = mPlayer.position + Vector3.forward * 3.1f;
        }

        private void OnDisable() => mResetSubscription?.UnRegister();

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
                    mOrangeTree.Step(Time.deltaTime);
                    mTealTree.Step(Time.deltaTime);
                    var result = mDirector.TickCombatDrill(Time.deltaTime, mOrangeTree.Health, mTealTree.Health);
                    switch (result)
                    {
                        case CombatDrillResult.FirstWins:
                            StopCombatDrill($"{mOrangeTree.DisplayName}赢了");
                            break;
                        case CombatDrillResult.SecondWins:
                            StopCombatDrill($"{mTealTree.DisplayName}赢了");
                            break;
                        case CombatDrillResult.TimedOut:
                            StopCombatDrill("时间到");
                            break;
                    }
                }
            }
        }

        public bool TryStartCombatDrill()
        {
            if (IsCombatDrillRunning || CombatDrillBlockedReason.Length != 0)
            {
                return false;
            }

            if (mOrangeTree == null || mTealTree == null || !mDirector.TryStartCombatDrill())
            {
                return false;
            }
            var center = transform.position - Vector3.forward * 5.6f;
            mOrangeTree.Begin(mTealTree, center, center - Vector3.right * 2.1f, 1f);
            mTealTree.Begin(mOrangeTree, center, center + Vector3.right * 2.1f, 1f);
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
            mDirector.StopCombatDrill();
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

        public void SpawnSkeleton()
        {
            if (mStory == null || mStory.IsDialogueActive.Value || mSkeletonPrefab == null)
            {
                return;
            }
            var origin = mSpawnCenter + Vector3.right * 0.8f;
            var squads = Global.Interface.GetSystem<SkeletonSquadSystem>();
            int index = 0;
            NavMeshHit spawn;
            while (!NavMesh.SamplePosition(origin, out spawn, 0.6f, NavMesh.AllAreas) ||
                   !squads.Available(null, spawn.position))
            {
                index++;
                if (index > 64) break;
                origin = mSpawnCenter + Quaternion.Euler(0, index * 137.5f, 0) * Vector3.right * (1.25f * Mathf.Sqrt(index));
            }
            if (index > 64)
            {
                mDebugResult = "骷髅出生点没有导航";
                return;
            }

            mPlayerCombat.Restore();
            var facing = Vector3.ProjectOnPlane(mPlayer.position - spawn.position, Vector3.up);
            var rotation = facing.sqrMagnitude > 0.001f ? Quaternion.LookRotation(facing) : Quaternion.identity;
            var skeleton = Instantiate(mSkeletonPrefab, spawn.position, rotation, transform);
            skeleton.Spawn(mPlayerCombat, mNavigation != null ? mNavigation.CoverPoints : System.Array.Empty<Vector3>());
        }

        private void ClearPirates()
        {
            if (mPirate != null)
            {
                mPirate.Despawn();
                mPirate = null;
            }
        }

        private void ResetVisit()
        {
            StopCombatDrill("剧情重置");
            ClearPirates();
            foreach (var skeleton in GetComponentsInChildren<SkeletonEnemy>())
            {
                skeleton.Despawn();
            }
            mPlayerCombat.Restore();
        }

        private void OnDestroy()
        {
            if (mDirector != null)
            {
                StopCombatDrill("离开场景");
            }
        }
    }
}
