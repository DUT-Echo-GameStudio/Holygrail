using UnityEngine;

namespace Holygrail
{
    internal sealed class FloatingTextEffect : MonoBehaviour
    {
        private Camera mCamera;
        private float mRemaining = 1.1f;

        private void Awake()
        {
            mCamera = Camera.main;
            FaceCamera();
        }

        private void LateUpdate()
        {
            float delta = Time.unscaledDeltaTime;
            mRemaining -= delta;
            if (mRemaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            transform.position += Vector3.up * (0.5f * delta);
            FaceCamera();
        }

        private void FaceCamera()
        {
            if (mCamera != null)
            {
                transform.rotation = mCamera.transform.rotation;
            }
        }
    }
}
