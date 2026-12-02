using System;
using UnityEngine;

namespace Ecos.Core
{
    /// <summary>
    /// Valor entero compartido guardado como asset (puntaje, vidas, jade).
    /// El HUD lo observa con OnChanged; quien lo modifica no conoce al HUD.
    /// </summary>
    [CreateAssetMenu(menuName = "Ecos/Variables/Int Variable", fileName = "IV_NuevaVariable")]
    public class IntVariable : ScriptableObject
    {
        [SerializeField] private int initialValue;
        [SerializeField] private int minValue = int.MinValue;
        [SerializeField] private int maxValue = int.MaxValue;

        [NonSerialized] private int runtimeValue;
        [NonSerialized] private bool initialized;

        public event Action<int> OnChanged;

        public int InitialValue => initialValue;

        public int Value
        {
            get
            {
                EnsureInitialized();
                return runtimeValue;
            }
            set
            {
                EnsureInitialized();
                int clamped = Mathf.Clamp(value, minValue, maxValue);
                if (clamped == runtimeValue) return;
                runtimeValue = clamped;
                OnChanged?.Invoke(runtimeValue);
            }
        }

        public void Add(int amount) => Value += amount;

        /// <summary>Restablece el valor inicial (nueva partida).</summary>
        public void ResetValue()
        {
            initialized = true;
            runtimeValue = initialValue;
            OnChanged?.Invoke(runtimeValue);
        }

        private void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            runtimeValue = initialValue;
        }

        // En el Editor los ScriptableObjects sobreviven entre sesiones de Play: se reinicia al habilitarse.
        private void OnEnable() => initialized = false;
    }
}
