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
        [field: SerializeField] internal Button DrillButton { get; private set; }
        [field: SerializeField] internal Button PirateButton { get; private set; }

        private IStoryModel mStory;
        private bool mFocusPending;
        internal bool IsOpen => mCanvas.activeSelf;

        private void Start()
        {
            mStory = Global.Interface.GetModel<IStoryModel>();
            DrillButton.onClick.AddListener(mDirector.ToggleCombatDrill);
            PirateButton.onClick.AddListener(mDirector.SpawnPirate);
            SetOpen(IsOpen);
        }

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
            mStatus.text = blocked.Length > 0 ? blocked : mDirector.CombatDrillStatus;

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
