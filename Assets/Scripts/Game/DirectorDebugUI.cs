using System;
using QFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Holygrail
{
    public sealed class DirectorDebugUI : MonoBehaviour
    {
        [SerializeField] private DirectorController mDirector;
        [SerializeField] private Font mFont;
        [SerializeField] private CameraController mCamera;

        private Text mStatus;
        private GameObject mCanvas;
        private IStoryModel mStory;
        private bool mFocusPending;
        internal Button DrillButton { get; private set; }
        internal Button PirateButton { get; private set; }
        internal bool IsOpen => mCanvas != null && mCanvas.activeSelf;

        public void Configure(DirectorController director, Font font, CameraController camera)
        {
            mDirector = director;
            mFont = font;
            mCamera = camera;
        }

        private void Start()
        {
            var canvasObject = new GameObject("Director Debug Canvas", typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            mCanvas = canvasObject;
            mStory = Global.Interface.GetModel<IStoryModel>();
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var panel = CreateRect(canvas.transform, "Debug UI", new Vector2(1, 1),
                new Vector2(-16, -16), new Vector2(336, 208));
            var background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(0.04f, 0.07f, 0.12f, 0.96f);
            background.raycastTarget = false;

            AddText(panel, "标题", "Debug UI", 19, 12, 10, 150, 24).fontStyle = FontStyle.Bold;
            var shortcut = AddText(panel, "快捷键", "F1 开关", 13, 190, 10, 132, 24);
            shortcut.alignment = TextAnchor.MiddleRight;
            shortcut.color = new Color(0.68f, 0.76f, 0.82f);
            AddText(panel, "分栏", "NPC行为控制", 15, 12, 40, 310, 22).fontStyle = FontStyle.Bold;
            DrillButton = AddRow(panel, 68, "橙绿打架", mDirector.ToggleCombatDrill);
            PirateButton = AddRow(panel, 104, "生成海盗", mDirector.SpawnPirate);
            mStatus = AddText(panel, "状态", "", 14, 12, 150, 310, 49);
            SetOpen(true);
            Refresh();
        }

        private Button AddRow(Transform panel, float y, string label, Action execute)
        {
            var row = CreateRect(panel, label, new Vector2(0, 1),
                new Vector2(12, -y), new Vector2(312, 30));
            var background = row.gameObject.AddComponent<Image>();
            background.color = new Color(0.10f, 0.15f, 0.22f);
            background.raycastTarget = false;
            AddText(row, "条目", "•  " + label, 15, 8, 4, 220, 22);
            var button = CreateRect(row, "执行", new Vector2(1, 1), new Vector2(-4, -2), new Vector2(68, 26));
            var image = button.gameObject.AddComponent<Image>();
            image.color = new Color(0.16f, 0.36f, 0.43f);
            var control = button.gameObject.AddComponent<Button>();
            control.targetGraphic = image;
            control.onClick.AddListener(() => execute());
            AddText(button, "按钮文字", "执行", 14, 0, 0, 68, 26).alignment = TextAnchor.MiddleCenter;
            return control;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                SetOpen(!IsOpen);
            }
            if (IsOpen)
            {
                Refresh();
                if (mFocusPending && EventSystem.current != null && !mStory.IsDialogueActive.Value)
                {
                    EventSystem.current.SetSelectedGameObject(DrillButton.gameObject);
                    mFocusPending = false;
                }
            }
        }

        internal void SetOpen(bool open)
        {
            mCanvas.SetActive(open);
            mCamera.SetDebugFocus(open);
            mFocusPending = open;
            if (EventSystem.current != null && !mStory.IsDialogueActive.Value)
            {
                var selection = EventSystem.current.currentSelectedGameObject;
                if (open || (selection != null && selection.transform.IsChildOf(mCanvas.transform)))
                {
                    EventSystem.current.SetSelectedGameObject(open ? DrillButton.gameObject : null);
                }
            }
        }

        private void Refresh()
        {
            bool running = mDirector.IsCombatDrillRunning;
            var blocked = mDirector.CombatDrillBlockedReason;
            DrillButton.interactable = running || blocked.Length == 0;
            PirateButton.interactable = !mStory.IsDialogueActive.Value;
            mStatus.text = blocked.Length > 0 ? blocked : mDirector.CombatDrillStatus;
        }

        private Text AddText(Transform parent, string name, string content, int size,
            float x, float y, float width, float height)
        {
            var rect = CreateRect(parent, name, new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height));
            var text = rect.gameObject.AddComponent<Text>();
            text.font = mFont;
            text.fontSize = size;
            text.color = new Color(0.91f, 0.96f, 0.98f);
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 anchor,
            Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
