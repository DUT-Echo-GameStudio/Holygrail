using QFramework;
using UnityEngine;
using UnityEngine.AI;

namespace Holygrail
{
    public sealed class PirateEnemy : MonoBehaviour, IEnemyTarget
    {
        [SerializeField] private NpcBehaviourTree mTree;
        private Font mFont;
        private NavMeshAgent mAgent;
        private bool mSmashHeld;
        private bool mAgentUpdatedPosition;

        public bool IsAlive => mTree.Fighting && mTree.Health > 0;

        public void Configure(NpcBehaviourTree tree) => mTree = tree;

        internal void Spawn(PlayerCombat player, Font font)
        {
            mFont = font;
            mAgent = mTree.Body.GetComponent<NavMeshAgent>();
            mTree.BeginAgainstPlayer(player);
            mTree.Step(0f);
        }

        internal void Despawn()
        {
            mTree.End();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        Transform IEnemyTarget.CombatBody => mTree.Body;

        void IEnemyTarget.SetSmashHeld(bool held)
        {
            if (mSmashHeld == held) return;
            mSmashHeld = held;
            if (held)
            {
                mTree.CancelAction();
                if (!mAgent) return;
                mAgentUpdatedPosition = mAgent.updatePosition;
                mAgent.updatePosition = false;
            }
            else if (mAgent)
            {
                mAgent.updatePosition = mAgentUpdatedPosition;
            }
        }

        private void Update()
        {
            if (!mSmashHeld && IsAlive)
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
