using QFramework;
using UnityEngine;

namespace Holygrail
{
    public partial class CameraController : ViewController
    {
        public float PivotHeight = 1.55f;
        public float Distance = 4.8f;
        public float MouseSensitivity = 2.2f;
        public float MinPitch = -15f;
        public float MaxPitch = 60f;
        public float FollowSharpness = 14f;
        public LayerMask CollisionMask = 1;
        public bool UnlockCursorOnStart;

        private IStoryModel mStory;
        private float mYaw;
        private float mPitch = 16f;
        private bool mDialogueWasActive;
        private bool mCursorWasLocked;
        private Vector3 mCurrentPivot;
        private int mIgnoreLookFrames;
        private bool mDebugFocused;

        public void SetDebugFocus(bool focused)
        {
            mDebugFocused = focused;
            if (focused || (mStory != null && mStory.IsDialogueActive.Value))
            {
                UnlockCursor();
            }
            else
            {
                LockCursor();
            }
        }

        private void OnEnable()
        {
            mStory = this.GetModel<IStoryModel>();
            if (mDebugFocused || mStory.IsDialogueActive.Value)
            {
                UnlockCursor();
            }
        }

        private void Start()
        {
            if (Player == null)
            {
                Debug.LogError("[CameraController] Player bind is missing.");
                enabled = false;
                return;
            }

            mYaw = Player.transform.eulerAngles.y;
            mCurrentPivot = Player.transform.position + Vector3.up * PivotHeight;

            if (UnlockCursorOnStart || mDebugFocused)
            {
                UnlockCursor();
            }
            else
            {
                LockCursor();
            }
            SnapToTarget();
        }

        private void Update()
        {
            if (Player == null)
            {
                return;
            }

            bool dialogueActive = mStory.IsDialogueActive.Value;
            if (dialogueActive != mDialogueWasActive)
            {
                mDialogueWasActive = dialogueActive;
                if (dialogueActive)
                {
                    mCursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
                    UnlockCursor();
                }
                else if (mCursorWasLocked && !mDebugFocused)
                {
                    LockCursor();
                }
            }

            if (!dialogueActive && !mDebugFocused)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    if (Cursor.lockState == CursorLockMode.Locked)
                    {
                        UnlockCursor();
                    }
                    else
                    {
                        LockCursor();
                    }
                }

                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    if (mIgnoreLookFrames > 0)
                    {
                        mIgnoreLookFrames--;
                    }
                    else
                    {
                        mYaw += Input.GetAxis("Mouse X") * MouseSensitivity;
                        mPitch -= Input.GetAxis("Mouse Y") * MouseSensitivity;
                        mPitch = Mathf.Clamp(mPitch, MinPitch, MaxPitch);
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (Player != null)
            {
                SnapToTarget();
            }
        }

        private void SnapToTarget()
        {
            Vector3 pivot = Player.transform.position + Vector3.up * PivotHeight;
            mCurrentPivot = Vector3.Lerp(mCurrentPivot, pivot, 1f - Mathf.Exp(-FollowSharpness * Time.deltaTime));

            Quaternion rotation = Quaternion.Euler(mPitch, mYaw, 0f);
            Vector3 desiredPosition = mCurrentPivot - rotation * Vector3.forward * Distance;

            Vector3 direction = desiredPosition - mCurrentPivot;
            float length = direction.magnitude;
            if (length > 0.01f)
            {
                RaycastHit hit;
                if (Physics.SphereCast(mCurrentPivot, 0.22f, direction.normalized, out hit, length,
                        CollisionMask, QueryTriggerInteraction.Ignore))
                {
                    desiredPosition = mCurrentPivot + direction.normalized * Mathf.Max(0.6f, hit.distance - 0.05f);
                }
            }

            transform.position = desiredPosition;
            transform.rotation = Quaternion.LookRotation(mCurrentPivot - transform.position, Vector3.up);
        }

        private void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            mIgnoreLookFrames = 2;
        }

        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
