using Holygrail;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Hitbox))]
internal sealed class HitboxEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var shape = ((Hitbox)target).Shape;
        if (!Hitbox.SupportsShape(shape))
            EditorGUILayout.HelpBox("Assign a Box, Sphere, Capsule or convex Mesh Collider.", MessageType.Warning);
        else if (!shape.isTrigger)
            EditorGUILayout.HelpBox("Use a trigger Collider for attack volumes to avoid blocking movement.",
                MessageType.Warning);
    }
}
