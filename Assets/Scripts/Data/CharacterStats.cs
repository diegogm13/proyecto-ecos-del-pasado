using UnityEngine;

namespace Ecos.Data
{
    /// <summary>Estadísticas de Emiliano (GDD §4 y §8). Cambiar el balance no requiere tocar código.</summary>
    [CreateAssetMenu(menuName = "Ecos/Data/Character Stats", fileName = "CS_Emiliano")]
    public class CharacterStats : ScriptableObject
    {
        [Header("Movimiento (unidades/s)")]
        public float walkSpeed = 3.2f;
        public float runSpeed = 5.2f;
        public float crouchSpeed = 1.6f;

        [Header("Vida")]
        public float maxHealth = 100f;
        [Tooltip("Invulnerabilidad tras recibir daño, en segundos.")]
        public float invulnerabilityTime = 0.8f;

        [Header("Combate")]
        [Tooltip("Golpe sin herramienta (GDD: 5).")]
        public float unarmedDamage = 5f;
        public float attackRange = 0.9f;
        public float attackCooldown = 0.45f;
        public float knockbackForce = 4f;

        [Header("Piedras (distracción)")]
        public float stoneThrowDistance = 5f;
        public float stoneNoiseRadius = 4f;
        public float stoneCooldown = 1.2f;

        [Header("Intentos")]
        [Tooltip("Intentos por partida; al agotarse aparece Game Over.")]
        public int startingLives = 3;
    }
}
