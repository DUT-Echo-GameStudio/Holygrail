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
        private static bool sVisible = true;
        private static int sLastToggleFrame = -1;
        internal static bool Visible => sVisible && (Application.isEditor || Debug.isDebugBuild);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetVisibility()
        {
            sVisible = true;
            sLastToggleFrame = -1;
        }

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
        [SerializeField] private Material mOutlineMaterial;
        [SerializeField] private Material mThroughWallsMaterial;
        [SerializeField, InspectorName("穿墙显示")] private bool mShowThroughWalls;
        [SerializeField, Min(0.1f)] private float mTextSize = 1.3f;
        [SerializeField] private List<DisplayItem> mDisplayItems = new List<DisplayItem>();
        [SerializeField, HideInInspector] private bool mHasFieldList;

        private readonly StringBuilder sb = new StringBuilder(128);
        private TextMeshPro mText;
        private Camera mCamera;
        private float mNextRefresh;
        private Collider[] mParentColliders;
        private float mHeight;

        private Transform EntityRoot => mEntityRoot != null ? mEntityRoot :
            transform.parent != null ? transform.parent : transform;

        private void Reset()
        {
#if UNITY_EDITOR
            mFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/EntityInfo SDF.asset");
            mOutlineMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/EntityInfo Outline.mat");
            mThroughWallsMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/EntityInfo Overlay.mat");
#endif
            ResetDisplayItems();
        }

        public void ResetDisplayItems()
        {
            mDisplayItems.Clear();
            foreach (var source in EntityRoot.GetComponentsInChildren<MonoBehaviour>(true))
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
            CacheParentColliders();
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
            }
            ApplyMaterial();
            mText.gameObject.SetActive(Visible);
            mNextRefresh = 0f;
        }

        private void OnTransformParentChanged()
        {
            if (mText != null) CacheParentColliders();
        }

        private void CacheParentColliders()
        {
            mParentColliders = EntityRoot.GetComponents<Collider>();
        }

        private void ApplyMaterial()
        {
            var material = mShowThroughWalls ? mThroughWallsMaterial : mOutlineMaterial;
            if (material != null && mText.fontSharedMaterial != material)
            {
                mText.fontSharedMaterial = material;
                mText.UpdateMeshPadding();
            }
        }

        private void Update()
        {
            if (sLastToggleFrame == Time.frameCount || !Input.GetKeyDown(KeyCode.F2)) return;
            sLastToggleFrame = Time.frameCount;
            ToggleDisplay();
        }

        internal static void ToggleDisplay() => sVisible = !sVisible;

        private void LateUpdate()
        {
            if (mText.gameObject.activeSelf != Visible) mText.gameObject.SetActive(Visible);
            if (!Visible) return;

            float baseHeight = EntityRoot.position.y;
            float top = float.NegativeInfinity;
            foreach (var collider in mParentColliders)
            {
                if (collider != null && collider.enabled && !collider.isTrigger &&
                    collider.gameObject.activeInHierarchy)
                {
                    top = Mathf.Max(top, collider.bounds.max.y);
                }
            }
            mHeight = float.IsNegativeInfinity(top) ? 0f : top - baseHeight;
            var position = transform.position;
            position.y = baseHeight + mHeight;
            mText.transform.position = position;
            if (mCamera == null || !mCamera.isActiveAndEnabled) mCamera = Camera.main;
            if (mCamera != null)
            {
                mText.transform.rotation = mCamera.transform.rotation;
            }
            if (Time.unscaledTime < mNextRefresh) return;
            // 节流，用不着太频繁刷新
            mNextRefresh = Time.unscaledTime + 0.1f;
            ApplyMaterial();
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
