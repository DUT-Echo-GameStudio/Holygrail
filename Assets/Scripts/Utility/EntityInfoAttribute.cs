using System;
using UnityEngine;

namespace Holygrail
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class EntityInfoAttribute : PropertyAttribute
    {
        public string Label { get; }
        public EntityInfoAttribute(string label) => Label = label;
    }
}
