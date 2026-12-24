using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Holygrail
{
    public partial class GameUI : ViewController
    {
        private IStoryModel mStory;
        private IStoryRuleSystem mRules;

        private Text mObjectiveText;
        private Text mPromptText;
        private Text mEndingTitleText;
        private Text mEndingSummaryText;
        private GameObject mPromptRoot;
        private GameObject mEndingRoot;

        private Canvas mLabelCanvas;
        private Camera mCamera;
        private NpcInteractable[] mNpcs;
        private Text[] mLabels;

        private readonly Color mTextColor = new Color(0.89f, 0.94f, 0.99f, 1f);
        private readonly Color mMutedColor = new Color(0.62f, 0.71f, 0.82f, 1f);
        private readonly Color mOrange = new Color(1f, 0.58f, 0.27f, 1f);
        private readonly Color mTeal = new Color(0.31f, 0.89f, 0.82f, 1f);

        private void Start()
        {
            mStory = this.GetModel<IStoryModel>();
            mRules = this.GetSystem<IStoryRuleSystem>();
            mCamera = Camera.main;
            mNpcs = FindObjectsOfType<NpcInteractable>();

            BuildHud();
            BuildLabels();
            Bind();

            Application.targetFrameRate = 60;
        }

        private void Bind()
        {
            mStory.HasMetOrange.RegisterWithInitValue(_ => RefreshObjective())
                .UnRegisterWhenGameObjectDestroyed(gameObject);
            mStory.HasMetTeal.RegisterWithInitValue(_ => RefreshObjective())
                .UnRegisterWhenGameObjectDestroyed(gameObject);
            mStory.StoryCompleted.RegisterWithInitValue(_ => RefreshObjective())
                .UnRegisterWhenGameObjectDestroyed(gameObject);

            mStory.NearbyPrompt.RegisterWithInitValue(_ => RefreshPrompt())
                .UnRegisterWhenGameObjectDestroyed(gameObject);
            mStory.IsDialogueActive.RegisterWithInitValue(_ => RefreshPrompt())
                .UnRegisterWhenGameObjectDestroyed(gameObject);
            mStory.StoryCompleted.RegisterWithInitValue(_ => RefreshPrompt())
                .UnRegisterWhenGameObjectDestroyed(gameObject);

            mStory.StoryCompleted.RegisterWithInitValue(_ => RefreshEnding())
                .UnRegisterWhenGameObjectDestroyed(gameObject);
            mStory.IsDialogueActive.RegisterWithInitValue(_ => RefreshEnding())
                .UnRegisterWhenGameObjectDestroyed(gameObject);
            mStory.LastEndingTitle.RegisterWithInitValue(_ => RefreshEnding())
                .UnRegisterWhenGameObjectDestroyed(gameObject);
            mStory.LastEndingSummary.RegisterWithInitValue(_ => RefreshEnding())
                .UnRegisterWhenGameObjectDestroyed(gameObject);

            RefreshObjective();
            RefreshPrompt();
            RefreshEnding();
        }

        private void RefreshObjective()
        {
            if (mObjectiveText != null && mRules != null)
            {
                mObjectiveText.text = mRules.CurrentObjective;
            }
        }

        private void RefreshPrompt()
        {
            if (mPromptRoot == null)
            {
                return;
            }

            bool visible = !mStory.IsDialogueActive.Value &&
                           !mStory.StoryCompleted.Value &&
                           !string.IsNullOrEmpty(mStory.NearbyPrompt.Value);

            mPromptRoot.SetActive(visible);
            if (visible)
            {
                mPromptText.text = mStory.NearbyPrompt.Value;
            }
        }

        private void RefreshEnding()
        {
            if (mEndingRoot == null)
            {
                return;
            }

            bool visible = mStory.StoryCompleted.Value && !mStory.IsDialogueActive.Value;
            mEndingRoot.SetActive(visible);

            if (visible)
            {
                mEndingTitleText.text = mStory.LastEndingTitle.Value;
                mEndingSummaryText.text = mStory.LastEndingSummary.Value;
            }
        }

        private void Update()
        {
            if (mStory != null && mStory.StoryCompleted.Value &&
                !mStory.IsDialogueActive.Value && Input.GetKeyDown(KeyCode.R))
            {
                this.SendCommand<ResetStoryCommand>();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        private void LateUpdate()
        {
            if (mCamera == null)
            {
                mCamera = Camera.main;
            }

            if (mCamera == null || mLabels == null || mStory == null)
            {
                return;
            }

            bool hide = mStory.IsDialogueActive.Value || mStory.StoryCompleted.Value;

            for (int i = 0; i < mNpcs.Length; i++)
            {
                var npc = mNpcs[i];
                var label = mLabels[i];
                if (npc == null || label == null)
                {
                    continue;
                }

                Vector3 world = npc.transform.position + Vector3.up * npc.LabelHeight;
                Vector3 screen = mCamera.WorldToScreenPoint(world);
                float distance = Vector3.Distance(mCamera.transform.position, world);
                bool visible = !hide && screen.z > 0.1f && distance <= 32f;

                label.gameObject.SetActive(visible);
                if (visible)
                {
                    float scale = mLabelCanvas.scaleFactor;
                    label.rectTransform.anchoredPosition = new Vector2(screen.x / scale, screen.y / scale);
                }
            }
        }

        private void BuildHud()
        {
            var canvasGo = new GameObject("Story HUD", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BuildObjectivePanel(canvasGo.transform);
            BuildPrompt(canvasGo.transform);
            BuildEndingCard(canvasGo.transform);
        }

        private void BuildObjectivePanel(Transform parent)
        {
            GameObject panel = CreatePanel(parent, "Objective Panel",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(820f, 64f), new Color(0.018f, 0.032f, 0.055f, 0.72f));

            AddTopAccent(panel.transform, mTeal);
            mObjectiveText = CreateText(panel.transform, "Objective", "", 24, mTextColor,
                TextAnchor.MiddleCenter, new Vector2(20f, -12f), new Vector2(780f, 40f), FontStyle.Bold);
        }

        private void BuildPrompt(Transform parent)
        {
            mPromptRoot = CreatePanel(parent, "Interact Prompt",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 92f), new Vector2(560f, 56f), new Color(0.02f, 0.045f, 0.075f, 0.92f));

            AddLeftAccent(mPromptRoot.transform, mOrange);
            mPromptText = CreateText(mPromptRoot.transform, "Prompt Text", "", 23, mTextColor,
                TextAnchor.MiddleLeft, new Vector2(26f, -2f), new Vector2(520f, 52f), FontStyle.Bold);
        }

        private void BuildEndingCard(Transform parent)
        {
            mEndingRoot = CreatePanel(parent, "Ending Card",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 30f), new Vector2(900f, 290f), new Color(0.012f, 0.024f, 0.042f, 0.95f));

            AddTopAccent(mEndingRoot.transform, mOrange);
            AddBottomAccent(mEndingRoot.transform, mTeal);

            mEndingTitleText = CreateText(mEndingRoot.transform, "Ending Title", "", 38, mTextColor,
                TextAnchor.MiddleCenter, new Vector2(30f, -34f), new Vector2(840f, 58f), FontStyle.Bold);

            mEndingSummaryText = CreateText(mEndingRoot.transform, "Ending Summary", "", 22, mMutedColor,
                TextAnchor.UpperCenter, new Vector2(70f, -112f), new Vector2(760f, 140f));

            mEndingRoot.SetActive(false);
        }

        private void BuildLabels()
        {
            var canvasGo = new GameObject("NPC World Labels", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            mLabelCanvas = canvasGo.GetComponent<Canvas>();
            mLabelCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            mLabelCanvas.sortingOrder = 2;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            mLabels = new Text[mNpcs.Length];
            for (int i = 0; i < mNpcs.Length; i++)
            {
                var npc = mNpcs[i];
                var labelGo = new GameObject(npc.NpcId + " Label", typeof(RectTransform), typeof(Text), typeof(Outline));
                labelGo.transform.SetParent(mLabelCanvas.transform, false);

                var rect = labelGo.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(520f, 90f);

                var text = labelGo.GetComponent<Text>();
                text.font = UIFont;
                text.fontSize = 26;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = npc.LabelColor;
                text.raycastTarget = false;
                text.supportRichText = true;
                text.text = npc.DisplayName + "\n<size=18><color=#D7E3F4>" + npc.RoleText + "</color></size>";

                var outline = labelGo.GetComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);

                mLabels[i] = text;
            }
        }

        private GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPosition, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return go;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, Color color,
            TextAnchor alignment, Vector2 anchoredPosition, Vector2 size, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var text = go.GetComponent<Text>();
            text.font = UIFont != null ? UIFont : Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 1.05f;
            return text;
        }

        private static void AddTopAccent(Transform parent, Color color)
        {
            var go = new GameObject("Top Accent", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 3f);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void AddBottomAccent(Transform parent, Color color)
        {
            var go = new GameObject("Bottom Accent", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 3f);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void AddLeftAccent(Transform parent, Color color)
        {
            var go = new GameObject("Left Accent", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(4f, 0f);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }
    }
}
