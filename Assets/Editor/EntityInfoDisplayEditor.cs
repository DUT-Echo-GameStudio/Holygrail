using UnityEditor;
using UnityEngine;

namespace Holygrail.EditorTools
{
    [CustomEditor(typeof(EntityInfoDisplay))]
    public sealed class EntityInfoDisplayEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (GUILayout.Button("重置显示项"))
            {
                var display = (EntityInfoDisplay)target;
                Undo.RecordObject(display, "Reset Entity Info Display");
                display.ResetDisplayItems();
                PrefabUtility.RecordPrefabInstancePropertyModifications(display);
                EditorUtility.SetDirty(display);
            }
        }
    }
}
