using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;

namespace Holygrail
{
    [DisallowMultipleComponent]
    public sealed class EntityInfoDisplay : MonoBehaviour
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Serializable]
        private sealed class DisplayItem
        {
            [SerializeField] private MonoBehaviour mSource;
            [SerializeField] private string mMember;
            [SerializeField] private string mLabel;
            private MemberInfo mMemberInfo;

            public DisplayItem(MonoBehaviour source, MemberInfo member, string label)
            {
                mSource = source;
                mMember = member.Name;
                mLabel = label;
                mMemberInfo = member;
            }

            public void RestoreMemberReference()
            {
                mMemberInfo = mSource == null || string.IsNullOrEmpty(mMember) ? null :
                    Array.Find(mSource.GetType().GetMember(mMember, Members), member => GetDisplayAttribute(member) != null);
            }

            public void AppendTo(StringBuilder text)
            {
                if (mSource == null || mMemberInfo == null)
                {
                    return;
                }

                object value = mMemberInfo is FieldInfo field
                    ? field.GetValue(mSource)
                    : ((PropertyInfo)mMemberInfo).GetValue(mSource);
                if (text.Length > 0) text.AppendLine();
                text.Append(mLabel).Append("  ");
                if (value is float number) text.Append(number.ToString("0.##"));
                else text.Append(value);
            }
        }

        [SerializeField] private Transform mEntityRoot;
        [SerializeField] private TMP_FontAsset mFont;
        [SerializeField] private float mHeight = 2.25f;
        [SerializeField, Min(0.1f)] private float mTextSize = 1.3f;
        [SerializeField] private List<DisplayItem> mDisplayItems = new List<DisplayItem>();
        [SerializeField, HideInInspector] private bool mHasFieldList;

        private readonly StringBuilder sb = new StringBuilder(128);
        private TextMeshPro mText;
        private Camera mCamera;
        private float mNextRefresh;

        public void Configure(Transform entityRoot, TMP_FontAsset font, float height)
        {
            mEntityRoot = entityRoot;
            mFont = font;
            mHeight = height;
            ResetDisplayItems();
        }

        private void Reset()
        {
            mEntityRoot = transform.parent != null ? transform.parent : transform;
#if UNITY_EDITOR
            mFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/EntityInfo SDF.asset");
#endif
            ResetDisplayItems();
        }

        public void ResetDisplayItems()
        {
            mDisplayItems.Clear();
            var root = mEntityRoot != null ? mEntityRoot : transform;
            foreach (var source in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (source == null) continue;
                foreach (var member in source.GetType().GetMembers(Members))
                {
                    var info = GetDisplayAttribute(member);
                    if (info != null)
                    {
                        mDisplayItems.Add(new DisplayItem(source, member, info.Label));
                    }
                }
            }
            mHasFieldList = true;
            mNextRefresh = 0f;
        }

        private void Awake()
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }
            if (!mHasFieldList)
            {
                ResetDisplayItems();
                return;
            }

            // Unity 只序列化组件引用和成员名，反射对象需要在加载后恢复。
            foreach (var item in mDisplayItems) item?.RestoreMemberReference();
        }

        private void OnEnable()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            if (mText == null)
            {
                var label = new GameObject("Entity Info TMP");
                label.transform.SetParent(transform, false);
                mText = label.AddComponent<TextMeshPro>();
                if (mFont != null) mText.font = mFont;
                mText.fontSize = mTextSize;
                mText.fontStyle = FontStyles.Bold;
                mText.alignment = TextAlignmentOptions.Bottom;
                mText.rectTransform.pivot = new Vector2(0.5f, 0f);
                mText.rectTransform.sizeDelta = new Vector2(3f, 1f);
                mText.enableWordWrapping = false;
                mText.richText = false;
                // label.SetActive(false);
            }
            mNextRefresh = 0f;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F2))
            {
                ToggleDisplay();
            }
        }

        internal void ToggleDisplay()
        {
            if (mText != null) mText.gameObject.SetActive(!mText.gameObject.activeSelf);
        }

        private void LateUpdate()
        {
            mText.transform.position = transform.position + Vector3.up * mHeight;
            if (mCamera == null || !mCamera.isActiveAndEnabled) mCamera = Camera.main;
            if (mCamera != null)
            {
                mText.transform.rotation = mCamera.transform.rotation;
            }
            if (Time.unscaledTime < mNextRefresh) return;
            // 节流，用不着太频繁刷新
            mNextRefresh = Time.unscaledTime + 0.1f;
            sb.Clear();
            foreach (var item in mDisplayItems) item?.AppendTo(sb);
            string content = sb.ToString();
            if (mText.text != content) mText.text = content;
        }

        private void OnDisable()
        {
            if (mText != null) mText.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (mText != null) Destroy(mText.gameObject);
        }

        private static EntityInfoAttribute GetDisplayAttribute(MemberInfo member)
        {
            return member is FieldInfo ||
                member is PropertyInfo property && property.CanRead && property.GetIndexParameters().Length == 0
                ? member.GetCustomAttribute<EntityInfoAttribute>()
                : null;
        }
    }
}
