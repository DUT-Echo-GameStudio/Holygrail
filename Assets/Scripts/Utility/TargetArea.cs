using UnityEngine;

namespace Holygrail
{
    [DisallowMultipleComponent]
    public sealed class TargetArea : MonoBehaviour
    {
        [SerializeField, Min(0)] private float mRadius = 12f;
        [SerializeField, Min(0)] private float mExtendedRadius = 20f;

        public bool Extended { get; set; }
        public float Radius => Extended ? mExtendedRadius : mRadius;

        public bool Contains(Vector3 position)
        {
            return isActiveAndEnabled && (position - transform.position).sqrMagnitude <= Radius * Radius;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            using (new UnityEditor.Handles.DrawingScope(Color.red))
                UnityEditor.Handles.DrawWireDisc(transform.position + Vector3.up * 0.05f, Vector3.up, Radius);
        }
#endif
    }
}
