using System;
using System.Collections.Generic;
using System.Reflection;
using Holygrail;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[CustomEditor(typeof(VfxController))]
internal sealed class VfxControllerEditor : Editor
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public override void OnInspectorGUI()
    {
        var controller = (VfxController)target;
        serializedObject.Update();
        var animator = serializedObject.FindProperty("mAnimator");
        EditorGUILayout.PropertyField(animator);
        var bindings = serializedObject.FindProperty("mBindings");
        for (int i = 0; i < bindings.arraySize; i++)
        {
            var row = bindings.GetArrayElementAtIndex(i);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.PropertyField(row.FindPropertyRelative("mEffect"), new GUIContent("VFX"));
                var trigger = row.FindPropertyRelative("mTrigger");
                EditorGUILayout.PropertyField(trigger, new GUIContent("Condition"));
                var name = row.FindPropertyRelative("mName");
                switch ((VfxController.TriggerKind)trigger.intValue)
                {
                    case VfxController.TriggerKind.ParentVariable:
                        DrawVariable(controller, row, name);
                        break;
                    case VfxController.TriggerKind.AnimatorTrigger:
                        var source = animator.objectReferenceValue as Animator;
                        DrawSelection(name, "Trigger", TriggerNames(source ? source :
                            controller.GetComponentInParent<Animator>(true)));
                        EditorGUILayout.HelpBox("Use SetAnimatorTrigger or call NotifyAnimatorTrigger after Animator.SetTrigger.",
                            MessageType.Info);
                        break;
                }
                if (GUILayout.Button("Remove Binding"))
                {
                    bindings.DeleteArrayElementAtIndex(i);
                    break;
                }
            }
        }
        serializedObject.ApplyModifiedProperties();
        if (GUILayout.Button("Bind Child VFX"))
        {
            Undo.RecordObject(controller, "Bind Child VFX");
            controller.BindChildren();
            PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            EditorUtility.SetDirty(controller);
        }
    }

    private static void DrawVariable(VfxController controller, SerializedProperty row, SerializedProperty name)
    {
        var sourceProperty = row.FindPropertyRelative("mSource");
        var sources = new List<MonoBehaviour> { null };
        var labels = new List<string> { "(None)" };
        for (var node = controller.transform.parent; node != null; node = node.parent)
            foreach (var source in node.GetComponents<MonoBehaviour>())
                if (source && VariableNames(source).Count > 0)
                {
                    sources.Add(source);
                    labels.Add($"{node.name} / {source.GetType().Name}");
                }

        int current = sources.IndexOf(sourceProperty.objectReferenceValue as MonoBehaviour);
        EditorGUI.BeginChangeCheck();
        int choice = EditorGUILayout.Popup("Parent Component", Mathf.Max(0, current), labels.ToArray());
        if (EditorGUI.EndChangeCheck())
        {
            sourceProperty.objectReferenceValue = sources[choice];
            name.stringValue = string.Empty;
        }
        DrawSelection(name, "Variable", VariableNames(sourceProperty.objectReferenceValue as MonoBehaviour));
        var comparison = row.FindPropertyRelative("mComparison");
        comparison.intValue = EditorGUILayout.Popup("Operator", comparison.intValue, new[] { "=", "<", ">" });
        EditorGUILayout.PropertyField(row.FindPropertyRelative("mValue"), new GUIContent("Value"));
        EditorGUILayout.LabelField("Bool values: false = 0, true = 1", EditorStyles.miniLabel);
        EditorGUILayout.PropertyField(row.FindPropertyRelative("mStopWhenUnmatched"),
            new GUIContent("Stop When Unmatched"));
    }

    private static List<string> VariableNames(MonoBehaviour source)
    {
        var names = new List<string>();
        if (!source) return names;
        foreach (var field in source.GetType().GetFields(Members))
            if (VfxController.IsVariableType(field.FieldType)) names.Add(field.Name);
        foreach (var property in source.GetType().GetProperties(Members))
            if (VfxController.IsVariableType(property.PropertyType) && property.CanRead &&
                property.GetIndexParameters().Length == 0) names.Add(property.Name);
        names.Sort(StringComparer.Ordinal);
        return names;
    }

    private static List<string> TriggerNames(Animator animator)
    {
        var names = new List<string>();
        var asset = animator ? animator.runtimeAnimatorController : null;
        while (asset is AnimatorOverrideController overrides) asset = overrides.runtimeAnimatorController;
        if (asset is AnimatorController controller)
            foreach (var parameter in controller.parameters)
                if (parameter.type == AnimatorControllerParameterType.Trigger) names.Add(parameter.name);
        return names;
    }

    private static void DrawSelection(SerializedProperty property, string label, List<string> names)
    {
        var labels = new List<string> { "(None)" };
        labels.AddRange(names);
        int current = names.IndexOf(property.stringValue) + 1;
        if (current == 0 && !string.IsNullOrEmpty(property.stringValue))
        {
            current = labels.Count;
            labels.Add(property.stringValue + " (Unavailable)");
        }
        EditorGUI.BeginChangeCheck();
        int choice = EditorGUILayout.Popup(label, current, labels.ToArray());
        if (EditorGUI.EndChangeCheck() && choice <= names.Count)
            property.stringValue = choice == 0 ? string.Empty : names[choice - 1];
    }
}
