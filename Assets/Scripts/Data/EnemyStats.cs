using UnityEngine;

namespace Ecos.Data
{
    public enum DefeatBehaviour { Flee, Stun }

    /// <summary>Estadísticas de cada tipo de enemigo (GDD §6 y §8): serpiente, jaguar, soldado.</summary>
    [CreateAssetMenu(menuName = "Ecos/Data/Enemy Stats", fileName = "ES_NuevoEnemigo")]
    public class EnemyStats : ScriptableObject
    {
        public string displayName = "Enemigo";

        [Header("Vida y daño")]
        public float maxHealth = 15f;
        public float damage = 10f;
        public float attackRange = 0.8f;
        public float attackCooldown = 1.2f;

        [Header("Percepción")]
        public float detectionRadius = 3f;
        [Range(10f, 360f)] public float visionAngle = 360f;
        [Tooltip("Segundos para llenar la alerta (GDD soldado: 1.5; corriendo se reduce a la mitad).")]
        public float alertTime = 0f;
        public float loseSightTime = 2.5f;

        [Header("Movimiento")]
        public bool stationary;
        public float patrolSpeed = 1.5f;
        public float chaseSpeed = 3f;
        public float waypointWait = 1f;

        [Header("Al ser derrotado")]
        public DefeatBehaviour onDefeat = DefeatBehaviour.Flee;
        public float stunDuration = 10f;
        public float fleeDistance = 8f;

        [Header("Recompensa")]
        public int scoreOnDefeat = 50;
    }
}
