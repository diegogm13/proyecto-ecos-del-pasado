using UnityEngine;

namespace Ecos.Data
{
    /// <summary>Reglas de supervivencia (GDD §4): hambre, sed y regeneración.</summary>
    [CreateAssetMenu(menuName = "Ecos/Data/Survival Config", fileName = "SC_Supervivencia")]
    public class SurvivalConfig : ScriptableObject
    {
        [Header("Valores iniciales (Guion técnico, viñeta 04)")]
        public float startHunger = 95f;
        public float startThirst = 70f;

        [Header("Desgaste (segundos por punto)")]
        public float hungerSecondsPerPoint = 6f;
        public float thirstSecondsPerPoint = 4f;
        [Tooltip("Al correr la sed baja al doble de velocidad.")]
        public float runThirstMultiplier = 2f;

        [Header("Daño por inanición")]
        public float starvationDamagePerSecond = 1f;

        [Header("Regeneración")]
        public float regenThreshold = 50f;
        public float regenSecondsPerPoint = 3f;
    }
}
