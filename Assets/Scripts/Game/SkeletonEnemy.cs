using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering;
using QFramework;

namespace Holygrail
{
    public sealed class SkeletonEnemy : MonoBehaviour, IEnemyTarget
    {
        private static readonly int Moving = Animator.StringToHash("Moving");
        private static readonly int Attack = Animator.StringToHash("Attack");
        private static readonly int Hit = Animator.StringToHash("Hit");
        private static readonly int Dead = Animator.StringToHash("Dead");
        private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
        private static readonly int DeathState = Animator.StringToHash("Base Layer.Death");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Material mLeaderOutlineMaterial;
        [SerializeField] private DetectionArea mDetectionArea;
        [SerializeField, Min(0.1f)] private float mSpeed = 2.65f;
        [SerializeField, Min(0.1f)] private float mJumpForce = 8.5f;
        [SerializeField, Min(0.1f)] private float mAttackRange = 1.85f;
        [SerializeField, Min(0.01f)] private float mAttackDuration = 0.75f;
        [SerializeField, Min(1)] private float mTurnSpeed = 360;
        [SerializeField, Min(1)] private float mHealPerSecond = 12;
        [SerializeField] private Animator mAnimator;
        [SerializeField] private NavMeshAgent mAgent;
        [SerializeField] private CapsuleCollider mHitbox;

        private SkeletonMember mSelf;
        private SkeletonSquadSystem mSquads;
        private SkeletonMovement mMovement;
        private SkeletonCombat mCombat;
        private VfxController mVfx;
        private SkeletonPlanner mPlanner;
        private PlayerCombat mPlayer;
        private bool mSmashHeld;
        private bool mAgentUpdatedPosition;
        private float mRecoverAt;
        private Renderer mEyes;
        private bool mOrange;
        private List<SkinnedMeshRenderer> mLeaderOutline;
        private bool mOutlineVisible;
        private readonly List<Material> mFadeMaterials = new List<Material>();
        internal SkeletonSensor Sensor { get; private set; }
        public bool IsAlive => mPlanner != null && mSelf.Health > 0;
        public bool IsSquadLeader => mSelf != null && mSelf.IsLeader;
        public int SquadId => mSelf?.SquadId ?? 0;
        public float Health => mSelf?.Health ?? 0;
        internal SkeletonGoal Objective => mPlanner?.Objective ?? SkeletonGoal.Idle;
        internal SkeletonAction? Current => mPlanner?.Current;

        [EntityInfo("血量")] private string DebugHealth => $"{Health:0}/100";
        [EntityInfo("小队")] private string DebugSquad => IsSquadLeader ? $"{SquadId} Leader" : SquadId.ToString();
        [EntityInfo("目标")] private string DebugGoal => Objective.ToString();
        [EntityInfo("行为")] private string DebugAction => Time.time < mRecoverAt
            ? "Stagger"
            : Current?.ToString() ?? (Objective == SkeletonGoal.Idle ? "Idle" : string.Empty);
        [EntityInfo("计划")] private string DebugPlan => mPlanner?.PlanText ?? "";

        internal void Spawn(PlayerCombat player, Vector3[] cover)
        {
            mPlayer = player;
            mVfx = mAnimator.GetComponentInChildren<VfxController>(true);
            mSquads = Global.Interface.GetSystem<SkeletonSquadSystem>();
            mSelf = mSquads.Join(transform.position);
            mMovement = new SkeletonMovement(mAgent, mSelf, mSquads);
            foreach (var mesh in GetComponentsInChildren<SkinnedMeshRenderer>())
                if (mesh.name == "Skeleton_Minion_Eyes") mEyes = mesh;
            Sensor = new SkeletonSensor(player, mSquads, mSelf, mMovement, cover, mAttackRange, mDetectionArea);
            StartCoroutine(FinishSpawn());
        }

        private IEnumerator FinishSpawn()
        {
            yield return null;
            while (mAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash != IdleState) yield return null;
            if (mPlayer == null) yield break;
            Sensor.FinishSpawn();
            mCombat = new SkeletonCombat(mSelf, Sensor, mMovement, mPlayer, mAnimator, mAttackDuration, mSpeed, mHealPerSecond, mJumpForce);
            mPlanner = new SkeletonPlanner(mCombat, Global.Interface.GetSystem<DirectorSystem>(), $"skeleton:{GetInstanceID()}");
        }

        Transform IEnemyTarget.CombatBody => transform;

        void IEnemyTarget.SetSmashHeld(bool held)
        {
            if (mSmashHeld == held) return;
            mSmashHeld = held;
            if (held)
            {
                mPlanner.Cancel();
                mMovement.Stop();
                mAnimator.ResetTrigger(Attack);
                mAnimator.SetBool(Moving, false);
                mAgentUpdatedPosition = mAgent.updatePosition;
                mAgent.updatePosition = false;
            }
            else
            {
                mAgent.updatePosition = mAgentUpdatedPosition;
            }
        }

        private void Update()
        {
            if (mSmashHeld || mSelf == null || Health <= 0) return;
            mDetectionArea.Extended = IsSquadLeader;
            if (mOrange != IsSquadLeader && mEyes != null)
            {
                mOrange = IsSquadLeader;
                var block = new MaterialPropertyBlock();
                if (mOrange) block.SetColor(BaseColor, new Color(1f, 0.55f, 0.02f));
                mEyes.SetPropertyBlock(block);
            }
            if (!IsAlive) return;
            var delta = transform.position - mSelf.Position;
            mSelf.Position = transform.position;
            if (mPlayer == null || mPlayer.Health <= 0)
            {
                mPlanner.Cancel(clearObjective: true);
                mAnimator.SetBool(Moving, false);
                return;
            }
            if (mPlayer.DebugInvisible && Sensor.PlayerPos.HasValue) mPlanner.Cancel();
            Sensor.Observe();
            if (Time.time < mRecoverAt) return;
            mPlanner.Tick(Sensor, Sensor.ChooseGoal());
            if (mCombat.Jumping)
            {
                mMovement.FaceDuringJump(Sensor.PlayerPos, mTurnSpeed);
                return;
            }
            if (Current == SkeletonAction.Wander && Sensor.TargetPos.HasValue)
                mMovement.Face(Sensor.TargetPos.Value, true, mTurnSpeed);
            else if (Sensor.PlayerPos.HasValue)
                mMovement.Face(Sensor.PlayerPos.Value, Current == SkeletonAction.Search || Current == SkeletonAction.Chase ||
                    Current == SkeletonAction.Jump ||
                    Current == SkeletonAction.Escort && Sensor.Distance > 3f, mTurnSpeed);
            mAnimator.SetBool(Moving, mSelf.Reservation.HasValue && delta.sqrMagnitude > 0.000001f);
            if (Objective == SkeletonGoal.Recover && !Sensor.CoveragePos.HasValue && Sensor.Distance >= 6f)
                mCombat.Heal();
        }

        private void LateUpdate() => ShowLeaderOutline(IsAlive && IsSquadLeader && EntityInfoDisplay.Visible);

        private void ShowLeaderOutline(bool visible)
        {
            if (visible == mOutlineVisible || mLeaderOutlineMaterial == null) return;
            mOutlineVisible = visible;
            if (mLeaderOutline == null)
            {
                mLeaderOutline = new List<SkinnedMeshRenderer>();
                foreach (var mesh in GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (mesh == mEyes || mesh.sharedMesh == null) continue;
                    var shell = new GameObject("Leader Outline") { layer = mesh.gameObject.layer };
                    shell.transform.SetParent(mesh.transform, false);
                    var outline = shell.AddComponent<SkinnedMeshRenderer>();
                    outline.sharedMesh = mesh.sharedMesh;
                    outline.rootBone = mesh.rootBone;
                    outline.bones = mesh.bones;
                    var materials = new Material[mesh.sharedMesh.subMeshCount];
                    for (int i = 0; i < materials.Length; i++) materials[i] = mLeaderOutlineMaterial;
                    outline.sharedMaterials = materials;
                    var bounds = mesh.localBounds;
                    bounds.Expand(0.1f);
                    outline.localBounds = bounds;
                    outline.shadowCastingMode = ShadowCastingMode.Off;
                    outline.receiveShadows = false;
                    mLeaderOutline.Add(outline);
                }
            }

            foreach (var outline in mLeaderOutline) outline.gameObject.SetActive(visible);
        }

        public void ReceiveHit(Vector3 direction, float damage)
        {
            if (!IsAlive || damage <= 0) return;
            mSelf.Health = Mathf.Max(0, Health - damage);
            Sensor.OnDamage(damage);
            mSelf.LastHit = Time.time;
            mPlanner.Cancel();
            mAnimator.SetBool(Moving, false);
            if (Health > 0)
            {
                mRecoverAt = Time.time + 0.34f;
                if (!mSmashHeld) mMovement.Push(direction);
                mAnimator.ResetTrigger(Attack);
                mAnimator.SetTrigger(Hit);
                if (mVfx != null) mVfx.NotifyAnimatorTrigger(mAnimator, "Hit");
                return;
            }
            Release();
            if (mEyes != null) mEyes.SetPropertyBlock(null);
            mAgent.enabled = false;
            mHitbox.enabled = false;
            var info = GetComponentInChildren<EntityInfoDisplay>();
            if (info != null)
            {
                info.enabled = false;
            }
            mAnimator.ResetTrigger(Attack);
            mAnimator.ResetTrigger(Hit);
            mAnimator.SetBool(Dead, true);
            StartCoroutine(FadeAfterDeath());
        }

        private IEnumerator FadeAfterDeath()
        {
            yield return null;
            while (mAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash != DeathState ||
                mAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            {
                yield return null;
            }

            foreach (var renderer in GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null || !source.HasProperty(BaseColor)) continue;
                    var material = new Material(source);
                    material.SetFloat("_Surface", 1f);
                    material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    material.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
                    material.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
                    material.SetInt("_ZWrite", 0);
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.SetShaderPassEnabled("ShadowCaster", false);
                    material.renderQueue = (int)RenderQueue.Transparent;
                    materials[i] = material;
                    mFadeMaterials.Add(material);
                }
                renderer.sharedMaterials = materials;
            }

            const float duration = 1f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                foreach (var material in mFadeMaterials)
                {
                    var color = material.GetColor(BaseColor);
                    color.a = 1f - Mathf.Clamp01(elapsed / duration);
                    material.SetColor(BaseColor, color);
                }
                yield return null;
            }
            Destroy(gameObject);
        }

        private void Release()
        {
            ShowLeaderOutline(false);
            mPlanner?.Dispose();
            mPlanner = null;
            Sensor?.Dispose();
            mSquads?.Leave(mSelf);
        }

        private void OnDisable() => Release();

        private void OnDestroy()
        {
            foreach (var material in mFadeMaterials) Destroy(material);
        }

        internal void Despawn()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
