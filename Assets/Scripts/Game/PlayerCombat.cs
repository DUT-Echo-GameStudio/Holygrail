using System.Collections.Generic;
using QFramework;
using UnityEngine.Rendering;
using UnityEngine;

namespace Holygrail
{
    [DefaultExecutionOrder(-20)]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField]
        private Font mFloatingTextFont;
        [SerializeField] private Hitbox mPunchHitbox;
        [SerializeField] private Hitbox mSmashHitbox;
        private VfxController mVfx;
        private readonly Collider[] mHits = new Collider[16];
        private IStoryModel mStory;
        private FloatingTextUtility mFloatingText;
        private const float ComboWindow = 1f;
        private const int UpperBodyLayer = 1;
        private const float SmashFallTime = 0.43f;
        private static readonly AvatarIKGoal[] Feet = { AvatarIKGoal.LeftFoot, AvatarIKGoal.RightFoot };
        private static readonly int Locomotion = Animator.StringToHash("Base Layer.Idle Walk Run Blend");
        private static readonly int Block = Animator.StringToHash("Upper Body.Block");
        private static readonly int Hit = Animator.StringToHash("Upper Body.Hit.Unblocked");
        private static readonly int BlockedHit = Animator.StringToHash("Upper Body.Hit.Blocked");
        private static readonly int Death = Animator.StringToHash("Base Layer.Death");
        private static readonly int HitDamage = Animator.StringToHash("HitDamage");
        private static readonly int[] Attacks =
        {
            Animator.StringToHash("Base Layer.Attack.Attack1"),
            Animator.StringToHash("Base Layer.Attack.Attack2"),
            Animator.StringToHash("Base Layer.Attack.Smash")
        };
        private static readonly int[] WalkingPunches =
        {
            Animator.StringToHash("Upper Body.Attack.Attack1"),
            Animator.StringToHash("Upper Body.Attack.Attack2")
        };
        private static readonly float[] ImpactTimes = { 0.42f, 0.56f, 0.52f };
        [SerializeField, Min(0)] private float mHeavyHitDamage = 20f;
        [SerializeField, Range(0, 1)] private float mBlockedDamageMultiplier = 0.25f;
        private Animator mAnimator;
        private Player mPlayer;
        private readonly Transform[] mFeet = new Transform[2];
        private readonly Transform[] mShins = new Transform[2];
        private readonly Quaternion[] mFootRest = new Quaternion[2];
        private int mState;
        private int mUpperState;
        private int mCombo;
        private float mComboExpires = -1f;
        private bool mStrikePending;
        private bool mSmashCaptured;
        private float mSmashStartHeight;
        private readonly HashSet<IEnemyTarget> mSmashEnemies = new HashSet<IEnemyTarget>();
        private readonly Dictionary<IEnemyTarget, Vector3> mSmashPositions =
            new Dictionary<IEnemyTarget, Vector3>();
        private bool mBlockHeld;
        private bool mWalkingPunch;
        private bool mGuardAttack;
        private Vector3 mAttackForward;
        internal bool IsBlocking { get; private set; }
        internal bool LastAttackHit { get; private set; }
        internal bool MovementLocked => Health <= 0 || mState != 0 && !mWalkingPunch;
        internal bool JumpLocked => MovementLocked || IsBlocking;
        internal bool SprintLocked => mUpperState != 0 || mState != 0;
        internal bool Punching => mCombo > 0 && mCombo < Attacks.Length && mState != 0;
        internal bool UsesPunchRotation => Punching && !mWalkingPunch;
        internal bool AttackReady => mState == 0 && Health > 0 && (!IsHitReaction || IsBlocking);
        internal bool UsesAttackRootMotion => mState == Attacks[2];
        internal bool UsesSmashLift
        {
            get
            {
                if (!UsesAttackRootMotion) return false;
                var state = mAnimator.GetCurrentAnimatorStateInfo(0);
                return state.fullPathHash != Attacks[2] || state.normalizedTime < SmashFallTime;
            }
        }
        private bool IsHitReaction => mUpperState == Hit || mUpperState == BlockedHit;
        private bool ComboOpen => mCombo > 0 && Time.time <= mComboExpires;
        [SerializeField, Min(1f)] private float mMaxHealth = 100f;
        public float MaxHealth => mMaxHealth;
        public float Health;
        [EntityInfo("攻击力")]
        public float AtkNormal = 20f;
        public float AtkHeavy = 40f;
        internal bool DebugInvincible = false;
        internal bool DebugDamage999 = false;
        internal bool DebugInvisible { get; private set; }
        private readonly Dictionary<Renderer, Material[]> mVisibleMaterials = new Dictionary<Renderer, Material[]>();
        private readonly Dictionary<Material, Material> mInvisibleMaterials = new Dictionary<Material, Material>();
        [EntityInfo("血量")]
        private string DebugHealth => $"{Health:0}/{MaxHealth:0}";

        public void Configure(Font font) => mFloatingTextFont = font;

        private void OnEnable()
        {
            mStory = Global.Interface.GetModel<IStoryModel>();
            mFloatingText = Global.Interface.GetUtility<FloatingTextUtility>();
        }

        private void Awake()
        {
            Health = MaxHealth;
            mPlayer = GetComponent<Player>();
            mAnimator = mPlayer.AnimatorComponent;
            mVfx = GetComponentInChildren<VfxController>(true);
            foreach (var hitbox in GetComponentsInChildren<Hitbox>(true))
            {
                if (mPunchHitbox == null && hitbox.Role == Hitbox.AttackRole.Punch) mPunchHitbox = hitbox;
                if (mSmashHitbox == null && hitbox.Role == Hitbox.AttackRole.Smash) mSmashHitbox = hitbox;
            }
            CacheFoot(0, HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg);
            CacheFoot(1, HumanBodyBones.RightFoot, HumanBodyBones.RightLowerLeg);
        }

        private void Update()
        {
            bool inputEnabled = Cursor.lockState == CursorLockMode.Locked && !mStory.IsDialogueActive.Value;
            SetBlocking(inputEnabled && Input.GetMouseButton(1));
            TickAnimation();
            if (inputEnabled && Input.GetMouseButtonDown(0))
                TryAttack(Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f ||
                    Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.01f);
        }

        private void CacheFoot(int index, HumanBodyBones foot, HumanBodyBones shin)
        {
            mFeet[index] = mAnimator.GetBoneTransform(foot);
            mShins[index] = mAnimator.GetBoneTransform(shin);
            if (mFeet[index] != null)
                mFootRest[index] = Quaternion.Inverse(transform.rotation) * mFeet[index].rotation;
        }

        internal void SetBlocking(bool held)
        {
            mBlockHeld = held;
            IsBlocking = held && Health > 0 && mState == 0 && mUpperState != Hit;
            if (mState == 0 && !IsHitReaction)
                SetUpperBody(IsBlocking || ComboOpen ? Block : 0);
        }

        internal bool TryAttack(bool moving = false)
        {
            if (!AttackReady || mStory.IsDialogueActive.Value) return false;

            mGuardAttack = IsBlocking;
            IsBlocking = false;
            mCombo = ComboOpen ? mCombo + 1 : 1;
            mComboExpires = -1f;
            SetUpperBody(0);
            LastAttackHit = false;
            mStrikePending = true;
            mAttackForward = transform.forward;
            mWalkingPunch = moving && mCombo <= WalkingPunches.Length;
            if (mWalkingPunch)
            {
                mState = Attacks[mCombo - 1];
                SetUpperBody(WalkingPunches[mCombo - 1]);
            }
            else Play(Attacks[mCombo - 1]);
            mFloatingText.Show("攻击！", transform.position + Vector3.up * 1.9f + transform.forward * 0.45f,
                mFloatingTextFont);
            return true;
        }

        internal void TickAnimation()
        {
            if (IsHitReaction)
            {
                var hit = mAnimator.GetCurrentAnimatorStateInfo(UpperBodyLayer);
                if (hit.fullPathHash == mUpperState && hit.normalizedTime >= 1f)
                {
                    IsBlocking = mBlockHeld && Health > 0;
                    SetUpperBody(IsBlocking ? Block : 0);
                }
                return;
            }

            if (mState == 0 || mState == Death) return;
            var state = mAnimator.GetCurrentAnimatorStateInfo(mWalkingPunch ? UpperBodyLayer : 0);
            if (state.fullPathHash != (mWalkingPunch ? mUpperState : mState)) return;

            if (mStrikePending && state.normalizedTime >= ImpactTimes[mCombo - 1] &&
                (!UsesAttackRootMotion || mPlayer.Controller.isGrounded))
            {
                if (UsesAttackRootMotion) CaptureSmashTargets();
                mStrikePending = false;
                if (UsesAttackRootMotion && mVfx != null)
                {
                    Vector3 impact = transform.position + transform.forward * 0.85f;
                    if (TryFootGround(impact, out var ground)) impact = ground.point;
                    mVfx.SetAnimatorTrigger(mAnimator, "SmashImpactVfx", impact);
                }
                LastAttackHit = UsesAttackRootMotion ? ReleaseSmashTargets(true) : Strike();
            }

            if (state.normalizedTime < 1f || UsesAttackRootMotion && mStrikePending) return;
            if (mCombo > 0 && mCombo < Attacks.Length) mComboExpires = Time.time + ComboWindow;
            else mCombo = 0;

            EndAttack();
            SetBlocking(mBlockHeld);
        }

        private void LateUpdate()
        {
            if (!UsesAttackRootMotion) return;
            var state = mAnimator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash != Attacks[2]) return;

            float weight = AttackIKWeight(state.normalizedTime);
            // The Humanoid solve can reintroduce ankle twist as the knee bends.
            for (int i = 0; i < Feet.Length; i++)
            {
                var foot = mFeet[i];
                var shin = mShins[i];
                if (foot == null || shin == null) continue;
                var groundRotation = transform.rotation * mFootRest[i];
                var direction = Vector3.ProjectOnPlane(foot.position - shin.position, transform.right);
                float pitch = Mathf.Clamp(Vector3.SignedAngle(-transform.up, direction, transform.right), -45f, 65f);
                var target = Quaternion.AngleAxis(pitch, transform.right) * groundRotation;
                if (TryFootGround(foot.position, out var ground))
                {
                    float soleHeight = i == 0 ? mAnimator.leftFeetBottomHeight : mAnimator.rightFeetBottomHeight;
                    float contact = FootContact(foot.position.y - ground.point.y - soleHeight);
                    var planted = Quaternion.FromToRotation(Vector3.up, ground.normal) * groundRotation;
                    target = Quaternion.Slerp(target, planted, contact);
                }
                foot.rotation = Quaternion.Slerp(foot.rotation, target, weight);
            }
        }

        private void EndAttack()
        {
            ReleaseSmashTargets(false);
            if (mWalkingPunch) mState = 0;
            else ReturnToMovement();
            mWalkingPunch = false;
            mGuardAttack = false;
        }

        internal void ApplyAttackIK(int layer)
        {
            if (layer == 0 && (Punching || UsesAttackRootMotion))
            {
                var state = mAnimator.GetCurrentAnimatorStateInfo(mWalkingPunch ? UpperBodyLayer : 0);
                if (state.fullPathHash == (mWalkingPunch ? mUpperState : mState))
                {
                    float fade = AttackIKWeight(state.normalizedTime);
                    for (int i = 0; i < Feet.Length; i++) GroundFoot(i, fade);
                }
            }
            AimPunch(layer);
        }

        private static float AttackIKWeight(float progress) => Mathf.SmoothStep(0f, 1f,
            Mathf.Min(Mathf.InverseLerp(0f, 0.06f, progress), Mathf.InverseLerp(1f, 0.92f, progress)));

        private static float FootContact(float height) => 1f - Mathf.InverseLerp(0.09f, 0.25f, height);

        private bool TryFootGround(Vector3 position, out RaycastHit ground) =>
            Physics.Raycast(position + Vector3.up * 0.35f, Vector3.down, out ground, 0.75f,
                mPlayer.GroundLayers, QueryTriggerInteraction.Ignore) && ground.normal.y > 0.5f;

        private void GroundFoot(int index, float fade)
        {
            if (mFeet[index] == null || fade <= 0f) return;

            var goal = Feet[index];
            var position = mAnimator.GetIKPosition(goal);
            if (!TryFootGround(position, out var ground)) return;

            float soleHeight = index == 0 ? mAnimator.leftFeetBottomHeight : mAnimator.rightFeetBottomHeight;
            var target = ground.point + ground.normal * soleHeight;
            // Preserve the authored lift of the foot between planted steps.
            float weight = fade * FootContact(position.y - target.y);
            if (weight <= 0f) return;

            var rotation = mAnimator.GetIKRotation(goal);
            mAnimator.SetIKPositionWeight(goal, weight);
            mAnimator.SetIKPosition(goal, target);
            mAnimator.SetIKRotationWeight(goal, weight);
            mAnimator.SetIKRotation(goal, Quaternion.FromToRotation(rotation * Vector3.up, ground.normal) * rotation);
        }

        private void AimPunch(int layer)
        {
            if (!Punching || layer != (mWalkingPunch ? UpperBodyLayer : 0)) return;
            var state = mAnimator.GetCurrentAnimatorStateInfo(layer);
            if (state.fullPathHash != (mWalkingPunch ? mUpperState : mState)) return;

            bool left = mCombo == 1;
            var hand = left ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
            float impactTime = ImpactTimes[mCombo - 1];
            float rampIn = Mathf.InverseLerp(impactTime - 0.12f, impactTime - 0.025f, state.normalizedTime);
            float rampOut = Mathf.InverseLerp(impactTime + 0.14f, impactTime + 0.02f, state.normalizedTime);
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(rampIn, rampOut));
            if (weight <= 0f) return;

            var shoulder = mAnimator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var fist = mAnimator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            var reach = fist.position - shoulder.position;
            var target = shoulder.position + Vector3.up * reach.y +
                mAttackForward * Vector3.ProjectOnPlane(reach, Vector3.up).magnitude;
            mAnimator.SetIKPositionWeight(hand, weight);
            mAnimator.SetIKPosition(hand, target);
        }

        private void SetUpperBody(int state, bool restart = false)
        {
            if (mUpperState == state && !restart) return;
            mUpperState = state;
            mAnimator.SetLayerWeight(UpperBodyLayer, state == 0 ? 0f : 1f);
            if (state == 0) mAnimator.Play("Upper Body.Empty", UpperBodyLayer);
            else mAnimator.CrossFadeInFixedTime(state, 0.06f, UpperBodyLayer, 0f);
        }

        private void Play(int state)
        {
            mState = state;
            mAnimator.CrossFadeInFixedTime(state, 0.06f, 0, 0f);
        }

        private void ReturnToMovement()
        {
            mState = 0;
            mAnimator.CrossFadeInFixedTime(Locomotion, 0.08f, 0);
        }

        internal void CaptureSmashTargets()
        {
            if (mSmashCaptured || !mStrikePending) return;
            mSmashCaptured = true;
            mSmashStartHeight = transform.position.y;
            if (mSmashHitbox == null) return;

            Physics.SyncTransforms();
            mSmashHitbox.CollectEnemies(transform, mSmashEnemies);
            foreach (var enemy in mSmashEnemies)
            {
                mSmashPositions.Add(enemy, enemy.CombatBody.position);
                enemy.SetSmashHeld(true);
            }
        }

        internal void UpdateSmashLift()
        {
            if (mSmashPositions.Count == 0) return;
            float height = Mathf.Max(0f, transform.position.y - mSmashStartHeight);
            foreach (var entry in mSmashPositions)
                if (entry.Key is Component target && target && target.gameObject.activeInHierarchy && entry.Key.IsAlive)
                    entry.Key.CombatBody.position = entry.Value + Vector3.up * height;
        }

        private bool ReleaseSmashTargets(bool dealDamage)
        {
            bool hit = false;
            float damage = DebugDamage999 ? 999f : AtkHeavy;
            foreach (var entry in mSmashPositions)
            {
                var enemy = entry.Key;
                if (!(enemy is Component target) || !target) continue;
                if (enemy.IsAlive) enemy.CombatBody.position = entry.Value;
                enemy.SetSmashHeld(false);
                if (!dealDamage || !target.gameObject.activeInHierarchy || !enemy.IsAlive) continue;

                Vector3 direction = Vector3.ProjectOnPlane(entry.Value - transform.position, Vector3.up);
                enemy.ReceiveHit(direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward, damage);
                hit = true;
            }

            mSmashPositions.Clear();
            mSmashEnemies.Clear();
            mSmashCaptured = false;
            return hit;
        }

        private bool Strike()
        {
            var attackDirection = mAttackForward;
            var hitbox = mPunchHitbox;
            var nearest = hitbox != null ? hitbox.FindNearestEnemy(transform, attackDirection) :
                FindLegacyStrikeTarget(attackDirection);
            if (nearest == null) return false;
            nearest.ReceiveHit(attackDirection, DebugDamage999 ? 999f : AtkNormal);
            return true;
        }

        private IEnemyTarget FindLegacyStrikeTarget(Vector3 attackDirection)
        {
            var eye = transform.position + Vector3.up * 0.9f;
            int count = Physics.OverlapSphereNonAlloc(eye, 2.65f, mHits, 1 << 7, QueryTriggerInteraction.Ignore);
            IEnemyTarget nearest = null;
            float best = 2.5f;
            for (int i = 0; i < count; i++)
            {
                if (!mHits[i].TryGetComponent<IEnemyTarget>(out var enemy) || !enemy.IsAlive)
                {
                    continue;
                }
                Vector3 delta = mHits[i].bounds.center - eye;
                float distance = delta.magnitude;
                if (distance < best && Vector3.Dot(attackDirection, delta.normalized) > 0.35f &&
                    !Physics.Linecast(eye, eye + delta, 1 << 0, QueryTriggerInteraction.Ignore))
                {
                    nearest = enemy;
                    best = distance;
                }
            }
            return nearest;
        }

        internal void SetDebugInvisible(bool invisible)
        {
            if (DebugInvisible == invisible) return;
            DebugInvisible = invisible;
            if (!invisible)
            {
                foreach (var entry in mVisibleMaterials)
                    if (entry.Key != null) entry.Key.sharedMaterials = entry.Value;
                mVisibleMaterials.Clear();
                foreach (var material in mInvisibleMaterials.Values) Destroy(material);
                mInvisibleMaterials.Clear();
                return;
            }

            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (!(renderer is SkinnedMeshRenderer) && !(renderer is MeshRenderer) ||
                    renderer.GetComponent<TMPro.TMP_Text>() != null) continue;
                var materials = renderer.sharedMaterials;
                mVisibleMaterials.Add(renderer, (Material[])materials.Clone());
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null || !source.HasProperty("_BaseColor") || !source.HasProperty("_Surface")) continue;
                    if (!mInvisibleMaterials.TryGetValue(source, out var transparent))
                    {
                        transparent = new Material(source);
                        var color = transparent.GetColor("_BaseColor");
                        color.a = 0.5f;
                        transparent.SetColor("_BaseColor", color);
                        transparent.SetFloat("_Surface", 1f);
                        transparent.SetInt("_Blend", 0);
                        transparent.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                        transparent.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                        transparent.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
                        transparent.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
                        transparent.SetInt("_ZWrite", 0);
                        transparent.SetOverrideTag("RenderType", "Transparent");
                        transparent.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        transparent.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                        transparent.DisableKeyword("_ALPHAMODULATE_ON");
                        transparent.SetShaderPassEnabled("ShadowCaster", false);
                        transparent.renderQueue = (int)RenderQueue.Transparent;
                        mInvisibleMaterials.Add(source, transparent);
                    }
                    materials[i] = transparent;
                }
                renderer.sharedMaterials = materials;
            }
        }

        private void OnDisable()
        {
            ReleaseSmashTargets(false);
            SetDebugInvisible(false);
        }

        internal void ReceiveHit(float damage, Vector3? attackerPosition = null)
        {
            if (DebugInvisible || Health <= 0 || damage <= 0) return;
            bool blocked = IsBlocking && attackerPosition.HasValue &&
                Vector3.Dot(transform.forward, Vector3.ProjectOnPlane(attackerPosition.Value - transform.position,
                    Vector3.up)) > 0f;
            if (!DebugInvincible)
                Health = Mathf.Max(0f, Health - damage * (blocked ? mBlockedDamageMultiplier : 1f));
            // Guard attacks skip hit reactions while the swing is active. Damage still applies.
            if (mGuardAttack && Health > 0) return;
            // The debug setting permits testing reactions without interrupting a swing.
            if (DebugInvincible && (mState != 0 || IsHitReaction)) return;

            mCombo = 0;
            mComboExpires = -1f;
            mStrikePending = false;
            IsBlocking = blocked && Health > 0;
            mAnimator.SetFloat(HitDamage, damage >= mHeavyHitDamage ? 1f : 0f);
            if (Health <= 0)
            {
                ReleaseSmashTargets(false);
                mWalkingPunch = false;
                mGuardAttack = false;
                SetUpperBody(0);
                Play(Death);
            }
            else
            {
                if (mState != 0) EndAttack();
                SetUpperBody(blocked ? BlockedHit : Hit, true);
            }
        }

        internal void Restore()
        {
            bool wasDead = Health <= 0f;
            Health = MaxHealth;
            if (wasDead) ReturnToMovement();
        }
    }
}
