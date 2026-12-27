using System.Collections.Generic;
using UnityEngine;

namespace Holygrail
{
    [DisallowMultipleComponent, AddComponentMenu("Holygrail/Hitbox")]
    public sealed class Hitbox : MonoBehaviour
    {
        public enum AttackRole { Generic, Punch, Smash }

        [SerializeField] private AttackRole mRole;
        public AttackRole Role => mRole;

        [SerializeField] private Collider mShape;

        public Collider Shape => mShape != null ? mShape : GetComponent<Collider>();

        private void Reset() => mShape = GetComponent<Collider>();

        public static bool SupportsShape(Collider shape) =>
            shape is BoxCollider || shape is SphereCollider || shape is CapsuleCollider ||
            shape is MeshCollider mesh && mesh.convex && mesh.sharedMesh != null;
        [SerializeField] private LayerMask mTargetLayers = (1 << 6) | (1 << 7);
        [SerializeField] private LayerMask mObstructionLayers = 1;
        [SerializeField, Range(0f, 180f)] private float mHalfAngle = 70f;

        private readonly Collider[] mCandidates = new Collider[16];

        private bool TryMeasure(Collider shape, Collider candidate, Transform owner, Vector3 center,
            Vector3 direction, float minDot, out float distance)
        {
            distance = 0f;
            if (!candidate || candidate == shape || !candidate.enabled || !candidate.gameObject.activeInHierarchy ||
                candidate.transform.IsChildOf(owner)) return false;

            if (!Physics.ComputePenetration(shape, shape.transform.position, shape.transform.rotation,
                    candidate, candidate.transform.position, candidate.transform.rotation, out _, out _))
                return false;

            Vector3 delta = candidate.bounds.center - center;
            distance = delta.magnitude;
            return (distance < 0.001f || Vector3.Dot(direction, delta / distance) > minDot) &&
                !Physics.Linecast(center, center + delta, mObstructionLayers, QueryTriggerInteraction.Ignore);
        }

        public bool Contains(Collider candidate, Transform owner, Vector3 direction)
        {
            var shape = Shape;
            return isActiveAndEnabled && SupportsShape(shape) && shape.enabled && shape.gameObject.activeInHierarchy &&
                candidate && (mTargetLayers.value & (1 << candidate.gameObject.layer)) != 0 &&
                TryMeasure(shape, candidate, owner, shape.bounds.center, direction,
                    Mathf.Cos(mHalfAngle * Mathf.Deg2Rad), out _);
        }

        internal void CollectEnemies(Transform owner, HashSet<IEnemyTarget> enemies)
        {
            var shape = Shape;
            if (!isActiveAndEnabled || !SupportsShape(shape) || !shape.enabled || !shape.gameObject.activeInHierarchy)
                return;

            Bounds bounds = shape.bounds;
            var candidates = mCandidates;
            int count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents, candidates, Quaternion.identity,
                mTargetLayers, QueryTriggerInteraction.Ignore);
            if (count == candidates.Length)
            {
                System.Array.Clear(mCandidates, 0, count);
                candidates = Physics.OverlapBox(bounds.center, bounds.extents, Quaternion.identity,
                    mTargetLayers, QueryTriggerInteraction.Ignore);
                count = candidates.Length;
            }

            for (int i = 0; i < count; i++)
            {
                var candidate = candidates[i];
                candidates[i] = null;
                if (!TryMeasure(shape, candidate, owner, bounds.center, Vector3.zero, -1f, out _)) continue;
                var enemy = candidate.GetComponentInParent<IEnemyTarget>();
                if (enemy != null && enemy.IsAlive) enemies.Add(enemy);
            }
        }

        internal IEnemyTarget FindNearestEnemy(Transform owner, Vector3 direction)
        {
            var shape = Shape;
            if (!isActiveAndEnabled || !SupportsShape(shape) || !shape.enabled || !shape.gameObject.activeInHierarchy)
                return null;

            Bounds bounds = shape.bounds;
            Vector3 center = bounds.center;
            int count = Physics.OverlapBoxNonAlloc(center, bounds.extents, mCandidates, Quaternion.identity,
                mTargetLayers, QueryTriggerInteraction.Ignore);
            float minDot = Mathf.Cos(mHalfAngle * Mathf.Deg2Rad);
            float nearestDistance = float.PositiveInfinity;
            IEnemyTarget nearest = null;
            for (int i = 0; i < count; i++)
            {
                var candidate = mCandidates[i];
                mCandidates[i] = null;
                if (!TryMeasure(shape, candidate, owner, center, direction, minDot,
                        out float distance) || distance >= nearestDistance) continue;
                var enemy = candidate.GetComponentInParent<IEnemyTarget>();
                if (enemy == null || !enemy.IsAlive) continue;
                nearest = enemy;
                nearestDistance = distance;
            }
            return nearest;
        }
    }
}
