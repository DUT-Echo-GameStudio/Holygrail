using QFramework;
using UnityEngine;

namespace Holygrail
{
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField]
        private Font mFloatingTextFont;
        private readonly Collider[] mHits = new Collider[16];
        private IStoryModel mStory;
        private FloatingTextUtility mFloatingText;
        private float mNextAttack;
        [SerializeField, Min(1f)] private float mMaxHealth = 100f;
        public float MaxHealth => mMaxHealth;
        public float Health;
        [EntityInfo("攻击力")]
        public float Atk = 20f;
        internal bool DebugInvincible = false;
        internal bool DebugDamage999 = false;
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
        }

        private void Update()
        {
            if (Cursor.lockState == CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            {
                TryAttack();
            }
        }

        internal bool TryAttack()
        {
            if (Health <= 0 || Time.time < mNextAttack || mStory.IsDialogueActive.Value)
            {
                return false;
            }
            mNextAttack = Time.time + 0.4f;
            mFloatingText.Show("攻击！", transform.position + Vector3.up * 1.9f + transform.forward * 0.45f,
                mFloatingTextFont);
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
                if (distance < best && Vector3.Dot(transform.forward, delta.normalized) > 0.35f &&
                    !Physics.Linecast(eye, eye + delta, 1 << 0, QueryTriggerInteraction.Ignore))
                {
                    nearest = enemy;
                    best = distance;
                }
            }
            if (nearest == null)
            {
                return false;
            }
            nearest.ReceiveHit(transform.forward, DebugDamage999 ? 999f : Atk);
            return true;
        }

        internal void ReceiveHit(float damage)
        {
            if (!DebugInvincible)
            {
                Health = Mathf.Max(0f, Health - damage);
            }
        }

        internal void Restore()
        {
            Health = MaxHealth;
            mNextAttack = 0f;
        }
    }
}
