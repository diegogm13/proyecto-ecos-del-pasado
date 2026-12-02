using System;
using UnityEngine;

namespace Ecos.Core
{
    /// <summary>Valor decimal compartido como asset (vida, hambre, sed) observado por el HUD.</summary>
    [CreateAssetMenu(menuName = "Ecos/Variables/Float Variable", fileName = "FV_NuevaVariable")]
    public class FloatVariable : ScriptableObject
    {
        [SerializeField] private float initialValue;
        [SerializeField] private float minValue;
        [SerializeField] private float maxValue = 100f;

        [NonSerialized] private float runtimeValue;
        [NonSerialized] private bool initialized;

        public event Action<float> OnChanged;

        public float Max => maxValue;
        public float Min => minValue;
        public float Normalized => Mathf.InverseLerp(minValue, maxValue, Value);

        public float Value
        {
            get
            {
                EnsureInitialized();
                return runtimeValue;
            }
            set
            {
                EnsureInitialized();
                float clamped = Mathf.Clamp(value, minValue, maxValue);
                if (Mathf.Approximately(clamped, runtimeValue)) return;
                runtimeValue = clamped;
                OnChanged?.Invoke(runtimeValue);
            }
        }

        public void Add(float amount) => Value += amount;

        public void SetInitial(float value)
        {
            initialized = true;
            runtimeValue = Mathf.Clamp(value, minValue, maxValue);
            OnChanged?.Invoke(runtimeValue);
        }

        public void ResetValue() => SetInitial(initialValue);

        private void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            runtimeValue = initialValue;
        }

        private void OnEnable() => initialized = false;
    }
}
