using UnityEngine;

namespace Holygrail
{
    internal interface IEnemyTarget
    {
        bool IsAlive { get; }
        void ReceiveHit(Vector3 direction, float damage);
    }
}
