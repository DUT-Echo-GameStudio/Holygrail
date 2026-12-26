using QFramework;
using UnityEngine;

namespace Holygrail
{
    public sealed class PirateEnemy : MonoBehaviour, IEnemyTarget
    {
        [SerializeField] private NpcBehaviourTree mTree;
        private Font mFont;

        public bool IsAlive => mTree.Fighting && mTree.Health > 0;

        public void Configure(NpcBehaviourTree tree) => mTree = tree;

        internal void Spawn(PlayerCombat player, Font font)
        {
            mFont = font;
            mTree.BeginAgainstPlayer(player);
            mTree.Step(0f);
        }

        internal void Despawn()
        {
            mTree.End();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Update()
        {
            if (IsAlive)
            {
                mTree.Step(Time.deltaTime);
            }
        }

        public void ReceiveHit(Vector3 direction, float damage)
        {
            if (!IsAlive)
            {
                return;
            }
            mTree.ReceiveHit(direction, damage);
            if (mTree.Health > 0)
            {
                return;
            }
            Global.Interface.GetUtility<FloatingTextUtility>()
                .Show("啊！", transform.position + Vector3.up * 1.15f, mFont);
            Debug.Log($"[海盗] {name}：啊！");
            Despawn();
        }
    }
}
