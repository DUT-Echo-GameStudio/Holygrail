using System;
using UnityEngine;

namespace Holygrail
{
    [RequireComponent(typeof(SphereCollider)), DisallowMultipleComponent]
    public sealed class DetectionArea : MonoBehaviour
    {
        [SerializeField, Min(0)] private float mRadius = 32f;
        [SerializeField, Range(0, 180)] private float mVerticalViewAngle = 180f;
        [SerializeField, Range(0, 360)] private float mViewAngle = 120f;
        [SerializeField, Min(0)] private float mExtendedRadius = 48f;
        private SphereCollider mSphere;
        private bool mExtended;
        public event Action<Transform> TargetDetected;
        public float ViewAngle => mViewAngle;
        private SphereCollider Sphere => mSphere ? mSphere : (mSphere = GetComponent<SphereCollider>());
        public float Radius => Sphere.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x),
            Mathf.Abs(transform.lossyScale.y), Mathf.Abs(transform.lossyScale.z));

        private Vector3 Eye => transform.position + Vector3.up * 1.55f;
        private float ActiveRadius => mExtended ? mExtendedRadius : mRadius;

        public bool Extended
        {
            set
            {
                mExtended = value;
                if (Sphere.radius != ActiveRadius) Sphere.radius = ActiveRadius;
            }
        }

        private void Awake()
        {
            Sphere.isTrigger = true;
            Sphere.radius = ActiveRadius;
        }

        private void Reset() => Awake();

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Sphere && Sphere.radius != ActiveRadius) Sphere.radius = ActiveRadius;
        }

        private Vector3 Boundary(float yaw, float pitch)
        {
            var direction = transform.rotation * Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
            // The collider is centred at the feet. Intersect each eye ray with its surface.
            var offset = Eye - transform.TransformPoint(Sphere.center);
            float dot = Vector3.Dot(offset, direction);
            float length = Mathf.Sqrt(Mathf.Max(0f, dot * dot + Radius * Radius - offset.sqrMagnitude)) - dot;
            return Eye + direction * Mathf.Max(0f, length);
        }

        private void OnDrawGizmos()
        {
            if (!isActiveAndEnabled || !Sphere || !Sphere.enabled) return;
            float yaw = ViewAngle * 0.5f;
            float pitch = mVerticalViewAngle * 0.5f;
            var depth = UnityEditor.Handles.zTest;
            try
            {
                UnityEditor.Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;
                using (new UnityEditor.Handles.DrawingScope(Color.cyan))
                {
                    for (int i = -2; i <= 2; i++)
                    {
                        float horizontal = yaw * i / 2f;
                        float vertical = pitch * i / 2f;
                        var meridian = Boundary(horizontal, -pitch);
                        var parallel = Boundary(-yaw, vertical);
                        if (Mathf.Abs(i) == 2)
                            UnityEditor.Handles.DrawLine(Eye, Boundary(horizontal, 0f), 2f);
                        for (int j = 1; j <= 32; j++)
                        {
                            float t = j / 16f - 1f;
                            var nextUp = Boundary(horizontal, pitch * t);
                            var nextAcross = Boundary(yaw * t, vertical);
                            UnityEditor.Handles.DrawLine(meridian, nextUp);
                            UnityEditor.Handles.DrawLine(parallel, nextAcross);
                            meridian = nextUp;
                            parallel = nextAcross;
                        }
                    }
                    UnityEditor.Handles.DrawLine(Eye, Boundary(0f, pitch), 2f);
                    UnityEditor.Handles.DrawLine(Eye, Boundary(0f, -pitch), 2f);
                }
            }
            finally
            {
                UnityEditor.Handles.zTest = depth;
            }
        }
#endif

        public bool Contains(Vector3 point)
        {
            return isActiveAndEnabled && Sphere.enabled &&
                (point - transform.TransformPoint(mSphere.center)).sqrMagnitude <= Radius * Radius;
        }

        // The current encounter has a single assigned target. Sample the trigger volume
        // directly so a stationary player is detected even without a Rigidbody.
        public void Scan(Transform target)
        {
            if (!isActiveAndEnabled || !Sphere.enabled) return;
            if (!target || !Contains(target.position)) return;
            if (Visible(target.position + Vector3.up) || Visible(target.position + Vector3.up * 1.65f))
                TargetDetected?.Invoke(target);
        }

        private bool Visible(Vector3 point)
        {
            var eye = Eye;
            var delta = transform.InverseTransformDirection(point - eye);
            float horizontal = Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
            float yaw = horizontal < 0.001f ? 0f : Mathf.Abs(Mathf.Atan2(delta.x, delta.z)) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(Mathf.Abs(delta.y), horizontal) * Mathf.Rad2Deg;
            if (yaw > ViewAngle * 0.5f || pitch > mVerticalViewAngle * 0.5f)
            {
                Debug.DrawRay(eye, point - eye, Color.yellow, 0.06f, false);
                return false;
            }
            bool blocked = Physics.Linecast(eye, point, out var hit, 1, QueryTriggerInteraction.Ignore);
            Debug.DrawRay(eye, (blocked ? hit.point : point) - eye, blocked ? Color.red : Color.green, 0.06f, false);
            return !blocked;
        }
    }
}
