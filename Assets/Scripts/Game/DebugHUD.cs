using QFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Holygrail
{
    public sealed class DebugHUD : MonoBehaviour
    {
        [SerializeField] private DirectorController mDirector;
        [SerializeField] private CameraController mCamera;
        [SerializeField] private GameObject mCanvas;
        [SerializeField] private Text mStatus;
        [SerializeField] private PlayerCombat mPlayerCombat;
        [SerializeField] private Toggle mInvincibleToggle;
        [SerializeField] private Toggle mDamage999Toggle;
        [SerializeField] private Toggle mInvisibleToggle;
        [field: SerializeField] internal Button DrillButton { get; private set; }
        [field: SerializeField] internal Button PirateButton { get; private set; }
        [field: SerializeField] internal Button SkeletonButton { get; private set; }

        private IStoryModel mStory;
        private bool mFocusPending;
        internal bool IsOpen => mCanvas.activeSelf;

        private void OnEnable()
        {
            mStory = Global.Interface.GetModel<IStoryModel>();
            DrillButton.onClick.AddListener(mDirector.ToggleCombatDrill);
            PirateButton.onClick.AddListener(mDirector.SpawnPirate);
            if (SkeletonButton != null) SkeletonButton.onClick.AddListener(mDirector.SpawnSkeleton);
            if (mPlayerCombat != null && mInvincibleToggle != null && mDamage999Toggle != null)
            {
                mInvincibleToggle.SetIsOnWithoutNotify(mPlayerCombat.DebugInvincible);
                mDamage999Toggle.SetIsOnWithoutNotify(mPlayerCombat.DebugDamage999);
                mInvincibleToggle.onValueChanged.AddListener(SetInvincible);
                mDamage999Toggle.onValueChanged.AddListener(SetDamage999);
            }
            if (mPlayerCombat != null && mInvisibleToggle != null)
            {
                mInvisibleToggle.SetIsOnWithoutNotify(mPlayerCombat.DebugInvisible);
                mInvisibleToggle.onValueChanged.AddListener(SetInvisible);
            }
            SetOpen(IsOpen);
        }

        private void OnDisable()
        {
            if (mDirector != null)
            {
                if (DrillButton != null) DrillButton.onClick.RemoveListener(mDirector.ToggleCombatDrill);
                if (PirateButton != null) PirateButton.onClick.RemoveListener(mDirector.SpawnPirate);
                if (SkeletonButton != null) SkeletonButton.onClick.RemoveListener(mDirector.SpawnSkeleton);
            }
            if (mInvincibleToggle != null) mInvincibleToggle.onValueChanged.RemoveListener(SetInvincible);
            if (mDamage999Toggle != null) mDamage999Toggle.onValueChanged.RemoveListener(SetDamage999);
            if (mInvisibleToggle != null) mInvisibleToggle.onValueChanged.RemoveListener(SetInvisible);
        }

        private void SetInvincible(bool value) => mPlayerCombat.DebugInvincible = value;
        private void SetInvisible(bool value) => mPlayerCombat.SetDebugInvisible(value);
        private void SetDamage999(bool value) => mPlayerCombat.DebugDamage999 = value;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                SetOpen(!IsOpen);
            }
            if (!IsOpen)
            {
                return;
            }

            var blocked = mDirector.CombatDrillBlockedReason;
            DrillButton.interactable = mDirector.IsCombatDrillRunning || blocked.Length == 0;
            PirateButton.interactable = !mStory.IsDialogueActive.Value;
            if (SkeletonButton != null) SkeletonButton.interactable = PirateButton.interactable;
            if (mStatus != null)
            {
                mStatus.text = blocked.Length > 0 ? blocked : mDirector.CombatDrillStatus;
            }

            if (mFocusPending && EventSystem.current != null && !mStory.IsDialogueActive.Value)
            {
                EventSystem.current.SetSelectedGameObject(DrillButton.gameObject);
                mFocusPending = false;
            }
        }

        internal void SetOpen(bool open)
        {
            mCanvas.SetActive(open);
            mCamera.SetDebugFocus(open);
            mFocusPending = open;
            var events = EventSystem.current;
            if (events == null || mStory.IsDialogueActive.Value)
            {
                return;
            }

            var selection = events.currentSelectedGameObject;
            if (open || (selection != null && selection.transform.IsChildOf(mCanvas.transform)))
            {
                events.SetSelectedGameObject(open ? DrillButton.gameObject : null);
            }
        }
    }
}
