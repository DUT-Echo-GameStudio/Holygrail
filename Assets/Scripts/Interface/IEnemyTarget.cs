using UnityEngine;

namespace Holygrail
{
    internal interface IEnemyTarget
    {
        bool IsAlive { get; }
        Transform CombatBody { get; }
        void SetSmashHeld(bool held);
        void ReceiveHit(Vector3 direction, float damage);
    }
}
