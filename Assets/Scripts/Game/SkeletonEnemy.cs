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
        private static readonly int AttackSpeed = Animator.StringToHash("AttackSpeed");
        private static readonly int Hit = Animator.StringToHash("Hit");
        private static readonly int Dead = Animator.StringToHash("Dead");
        private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
        private static readonly int DeathState = Animator.StringToHash("Base Layer.Death");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private NpcBehaviourTree mTree;
        [SerializeField] private Animator mAnimator;
        [SerializeField] private NavMeshAgent mAgent;
        [SerializeField] private CapsuleCollider mHitbox;

        private DirectorBehavior mLastAction;
        private Vector3 mLastPosition;
        private bool mDead;
        private SkeletonPlanner mPlanner;
        private DirectorSystem mDirector;
        private System.Func<bool, bool, bool, bool, DirectorBehavior> mSelectAction;
        private float mNextPlanTime;
        private bool mPlannedInRange;
        private DirectorBehavior mPlannedAction;
        private readonly List<Material> mFadeMaterials = new List<Material>();

        public bool IsAlive => !mDead && mTree.Fighting && mTree.Health > 0f;

        internal void Spawn(PlayerCombat player)
        {
            mAgent.updateRotation = false;
            if (mAgent.isOnNavMesh) mAgent.isStopped = true;
            StartCoroutine(FinishSpawn(player));
        }

        private IEnumerator FinishSpawn(PlayerCombat player)
        {
            yield return null;
            while (mAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash != IdleState)
            {
                yield return null;
            }

            if (player == null) yield break;
            mLastPosition = transform.position;
            mPlanner = new SkeletonPlanner();
            mDirector = Global.Interface.GetSystem<DirectorSystem>();
            mSelectAction = SelectAction;
            mTree.BeginAgainstPlayer(player);
            mTree.Step(0f, mSelectAction);
        }

        private DirectorBehavior SelectAction(bool inRange, bool canTrack, bool staggered, bool coolingDown)
        {
            if (staggered) return DirectorBehavior.Stagger;
            if (coolingDown) return DirectorBehavior.Wait;

            if (Time.time >= mNextPlanTime || inRange != mPlannedInRange)
            {
                var target = new DirectorTarget(DirectorTargetKind.Actor, "player");
                float huntWeight = canTrack
                    ? mDirector.GetTransitionWeight(mTree.ActorId, DirectorBehavior.Hunt, target) : 0f;
                float attackWeight = mDirector.GetTransitionWeight(mTree.ActorId, DirectorBehavior.Attack, target);
                mPlannedAction = mPlanner.Decide(inRange, huntWeight, attackWeight);
                mNextPlanTime = Time.time + 0.2f;
                mPlannedInRange = inRange;
            }
            return mPlannedAction;
        }

        private void Update()
        {
            if (!IsAlive) return;

            mTree.Step(Time.deltaTime, mSelectAction);
            var action = mTree.CurrentAction;
            if (action == DirectorBehavior.Attack && mLastAction != action)
            {
                mAnimator.SetFloat(AttackSpeed, 0.75f / mTree.AttackDuration);
                mAnimator.SetTrigger(Attack);
            }

            var displacement = transform.position - mLastPosition;
            displacement.y = 0f;
            bool moving = (action == DirectorBehavior.Hunt || action == DirectorBehavior.Strafe ||
                action == DirectorBehavior.Retreat) && displacement.sqrMagnitude > 0.000001f;
            mAnimator.SetBool(Moving, moving);
            mLastPosition = transform.position;
            mLastAction = action;
        }

        public void ReceiveHit(Vector3 direction, float damage)
        {
            if (!IsAlive) return;

            mTree.ReceiveHit(direction, damage);
            if (mTree.Health > 0f)
            {
                if (mTree.CurrentAction != DirectorBehavior.Attack)
                {
                    mAnimator.ResetTrigger(Attack);
                    mAnimator.SetTrigger(Hit);
                    mLastAction = DirectorBehavior.Wait;
                }
                return;
            }

            mDead = true;
            mTree.End();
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

        private void OnDestroy()
        {
            mPlanner?.Dispose();
            foreach (var material in mFadeMaterials) Destroy(material);
        }

        internal void Despawn()
        {
            mTree.End();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
