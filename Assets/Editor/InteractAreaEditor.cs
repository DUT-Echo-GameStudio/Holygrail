using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Holygrail.EditorTools
{
    [CustomEditor(typeof(InteractArea))]
    public sealed class InteractAreaEditor : Editor
    {
        private readonly BoxBoundsHandle mHandle = new BoxBoundsHandle();

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var box = ((InteractArea)target).Bounds;
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                EditorGUI.BeginChangeCheck();
                var center = EditorGUILayout.Vector3Field("Center (XYZ)", box.center);
                var size = EditorGUILayout.Vector3Field("Size (XYZ)", box.size);
                if (EditorGUI.EndChangeCheck())
                {
                    SaveBounds(box, center, size);
                }
            }
        }

        private void OnSceneGUI()
        {
            if (Application.isPlaying)
            {
                return;
            }
            var box = ((InteractArea)target).Bounds;
            mHandle.center = box.center;
            mHandle.size = box.size;
            using (new Handles.DrawingScope(new Color(0.2f, 0.9f, 0.75f), box.transform.localToWorldMatrix))
            {
                EditorGUI.BeginChangeCheck();
                mHandle.DrawHandle();
                if (EditorGUI.EndChangeCheck())
                {
                    SaveBounds(box, mHandle.center, mHandle.size);
                }
            }
        }

        private static void SaveBounds(BoxCollider box, Vector3 center, Vector3 size)
        {
            Undo.RecordObject(box, "Edit Interact Area");
            box.center = center;
            box.size = Vector3.Max(size, Vector3.one * 0.01f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            EditorUtility.SetDirty(box);
        }
    }
}
