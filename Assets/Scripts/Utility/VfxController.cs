using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.VFX;

namespace Holygrail
{
    [DisallowMultipleComponent, AddComponentMenu("Holygrail/VFX Controller")]
    public sealed class VfxController : MonoBehaviour
    {
        public enum TriggerKind { ParentVariable = 1, AnimatorTrigger = 2 }
        public enum Comparison { Equal, Less, Greater }
        private const BindingFlags VariableFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string IdleEvent = "VfxControllerIdle";

        [Serializable]
        private sealed class Binding
        {
            public Component mEffect;
            public TriggerKind mTrigger;
            public string mName;
            public MonoBehaviour mSource;
            public Comparison mComparison;
            public double mValue = 1;
            public bool mStopWhenUnmatched;

            [NonSerialized] public Func<double> ReadVariable;
            [NonSerialized] public bool IsFloat;
            [NonSerialized] public bool Matched;
        }

        [SerializeField] private Animator mAnimator;
        [SerializeField] private List<Binding> mBindings = new List<Binding>();

        private void Awake()
        {
            if (!mAnimator) mAnimator = GetComponentInParent<Animator>();
            foreach (var binding in mBindings)
            {
                if (binding.mEffect is VisualEffect graph) graph.initialEventName = IdleEvent;
                if (binding.mEffect is ParticleSystem particles)
                {
                    var main = particles.main;
                    main.playOnAwake = false;
                }
                Stop(binding, true);
                if (binding.mTrigger == TriggerKind.ParentVariable && binding.mSource)
                    binding.ReadVariable = CreateVariableReader(binding.mSource, binding.mName, out binding.IsFloat);
            }
        }

        private void LateUpdate()
        {
            foreach (var binding in mBindings)
            {
                if (binding.ReadVariable == null) continue;
                double threshold = binding.IsFloat ? (float)binding.mValue : binding.mValue;
                bool matches = binding.mSource && Compare(binding.ReadVariable(), binding.mComparison, threshold);
                if (matches == binding.Matched) continue;
                binding.Matched = matches;
                if (matches) Play(binding);
                else if (binding.mStopWhenUnmatched) Stop(binding, false);
            }
        }

        private void OnDisable()
        {
            foreach (var binding in mBindings)
            {
                binding.Matched = false;
                Stop(binding, true);
            }
        }

        public void SetAnimatorTrigger(Animator animator, string parameter, Vector3? worldPosition = null)
        {
            animator.SetTrigger(parameter);
            NotifyAnimatorTrigger(animator, parameter, worldPosition);
        }

        // The Animator may consume a Trigger before LateUpdate. Play VFX at the call site.
        public void NotifyAnimatorTrigger(Animator animator, string parameter, Vector3? worldPosition = null)
        {
            if (!isActiveAndEnabled || animator != mAnimator) return;
            foreach (var binding in mBindings)
                if (binding.mTrigger == TriggerKind.AnimatorTrigger && binding.mName == parameter)
                    Play(binding, worldPosition);
        }

        private static bool Compare(double value, Comparison comparison, double threshold)
        {
            switch (comparison)
            {
                case Comparison.Less: return value < threshold;
                case Comparison.Greater: return value > threshold;
                default:
                        return value == threshold;
            }
        }

        public static bool IsVariableType(Type type) => type == typeof(bool) || type == typeof(int) ||
            type == typeof(float) || type == typeof(double);

        private static double ToNumber(object value)
        {
            if (value is bool flag) return flag ? 1d : 0d;
            return Convert.ToDouble(value);
        }

        private static Func<double> CreateVariableReader(MonoBehaviour source, string member, out bool isFloat)
        {
            isFloat = false;
            if (string.IsNullOrEmpty(member)) return null;
            var type = source.GetType();
            var property = type.GetProperty(member, VariableFlags);
            if (property != null && property.CanRead && IsVariableType(property.PropertyType) &&
                property.GetIndexParameters().Length == 0)
            {
                isFloat = property.PropertyType == typeof(float);
                return () => ToNumber(property.GetValue(source));
            }

            var field = type.GetField(member, VariableFlags);
            if (field != null && IsVariableType(field.FieldType))
            {
                isFloat = field.FieldType == typeof(float);
                return () => ToNumber(field.GetValue(source));
            }
            return null;
        }

        private static void Play(Binding binding, Vector3? worldPosition = null)
        {
            if (!binding.mEffect || !binding.mEffect.gameObject.activeInHierarchy) return;
            if (worldPosition.HasValue) binding.mEffect.transform.position = worldPosition.Value;
            if (binding.mEffect is VisualEffect graph) graph.Play();
            else if (binding.mEffect is ParticleSystem particles) particles.Play();
        }

        private static void Stop(Binding binding, bool clear)
        {
            if (binding.mEffect is VisualEffect graph && graph)
            {
                graph.Stop();
                if (clear) graph.Reinit();
            }
            else if (binding.mEffect is ParticleSystem particles && particles)
                particles.Stop(true, clear ? ParticleSystemStopBehavior.StopEmittingAndClear :
                    ParticleSystemStopBehavior.StopEmitting);
        }

        public void BindChildren()
        {
            foreach (var child in GetComponentsInChildren<Component>(true))
            {
                if (!(child is ParticleSystem) && !(child is VisualEffect)) continue;
                if (child.GetComponentInParent<VfxController>(true) != this ||
                    mBindings.Exists(binding => binding.mEffect == child)) continue;
                mBindings.Add(new Binding { mEffect = child, mTrigger = TriggerKind.ParentVariable });
            }
        }

        private void Reset()
        {
            mAnimator = GetComponentInParent<Animator>();
            BindChildren();
        }
    }
}
