using UnityEngine;
using UnityEngine.Serialization;

namespace Holygrail
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class InteractArea : MonoBehaviour
    {
        [FormerlySerializedAs("mNpc")]
        [SerializeField] private MonoBehaviour mTarget;
        private BoxCollider mBounds;

        public BoxCollider Bounds => mBounds != null ? mBounds : (mBounds = GetComponent<BoxCollider>());

        public void Configure(MonoBehaviour target) => mTarget = target;

        internal bool TryGetTarget(Vector3 position, out IInteractable target)
        {
            target = null;
            if (!isActiveAndEnabled || mTarget == null || !mTarget.isActiveAndEnabled ||
                !(mTarget is IInteractable interactable))
            {
                return false;
            }
            var point = transform.InverseTransformPoint(position) - Bounds.center;
            var half = Bounds.size * 0.5f;
            if (Mathf.Abs(point.x) > half.x || Mathf.Abs(point.y) > half.y || Mathf.Abs(point.z) > half.z)
            {
                return false;
            }
            target = interactable;
            return true;
        }

        private void Reset()
        {
            mTarget = GetComponentInParent<IInteractable>() as MonoBehaviour;
            Bounds.isTrigger = true;
        }

        private void OnDrawGizmosSelected()
        {
            var previous = Gizmos.matrix;
            var color = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.2f, 0.9f, 0.75f);
            Gizmos.DrawWireCube(Bounds.center, Bounds.size);
            Gizmos.matrix = previous;
            Gizmos.color = color;
        }
    }
}
