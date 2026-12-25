using UnityEngine;

namespace Holygrail
{
    [CreateAssetMenu(menuName = "HolyGrail/Behaviour", fileName = "Behaviour")]
    public sealed class Behaviour : ScriptableObject
    {
        public DirectorBehavior Action;
        [Min(0)] public float Weight = 1f;
        [Min(0.05f)] public float Duration = 0.5f;
        [Min(0)] public float Speed = 2f;
        [Min(0)] public float Range = 1.65f;
        [Min(0)] public float StaminaCost;
    }
}
