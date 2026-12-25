using QFramework;
using UnityEngine;

namespace Holygrail
{
    public sealed class FloatingTextUtility : IUtility
    {
        public void Show(string text, Vector3 worldPosition, Font font)
        {
            var effect = new GameObject("Floating Text");
            effect.transform.position = worldPosition;
            var mesh = effect.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 58;
            mesh.characterSize = 0.055f;
            mesh.anchor = TextAnchor.MiddleCenter;
            if (font != null)
            {
                mesh.font = font;
                mesh.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
            effect.AddComponent<FloatingTextEffect>();
        }
    }
}
