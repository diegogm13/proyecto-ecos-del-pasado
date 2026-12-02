using System.Collections;
using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Vida del jugador. El valor vive en un FloatVariable (lo lee el HUD); aquí solo se aplican
    /// las reglas: invulnerabilidad, parpadeo, retroceso y aviso de muerte por canal de evento.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private CharacterStats stats;
        [SerializeField] private GameChannels channels;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private PlayerMovement2D movement;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip hurtClip;

        private float invulnerableUntil;
        private Coroutine flashRoutine;

        public bool IsDead { get; private set; }

        private void Awake()
        {
            if (movement == null) movement = GetComponent<PlayerMovement2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void TakeDamage(float amount, Vector2 sourcePosition)
        {
            if (IsDead || Time.time < invulnerableUntil || amount <= 0f) return;

            invulnerableUntil = Time.time + stats.invulnerabilityTime;
            channels.health.Add(-amount);
            channels.playerDamaged?.Raise();
            if (audioSource != null && hurtClip != null)
            {
                audioSource.pitch = Random.Range(0.95f, 1.05f);
                audioSource.PlayOneShot(hurtClip, 0.8f);
            }

            Vector2 away = (Vector2)transform.position - sourcePosition;
            if (away.sqrMagnitude < 0.001f) away = -movement.Facing;
            movement.ApplyKnockback(away, stats.knockbackForce);

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Flash());

            CheckDeath();
        }

        /// <summary>Pérdida de vida por hambre o sed: sin retroceso ni invulnerabilidad.</summary>
        public void Drain(float amount)
        {
            if (IsDead || amount <= 0f) return;
            channels.health.Add(-amount);
            CheckDeath();
        }

        public void Heal(float amount)
        {
            if (!IsDead) channels.health.Add(amount);
        }

        public void Revive()
        {
            IsDead = false;
            channels.health.SetInitial(stats.maxHealth);
            invulnerableUntil = Time.time + 2f;
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            GameplayLock.Pop();
        }

        private void CheckDeath()
        {
            if (channels.health.Value > 0f) return;
            IsDead = true;
            GameplayLock.Push();
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.45f, 0.45f, 0.8f);
            channels.playerDied?.Raise();
        }

        private IEnumerator Flash()
        {
            float end = Time.time + stats.invulnerabilityTime;
            while (Time.time < end && !IsDead)
            {
                spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 1f);
                yield return new WaitForSeconds(0.08f);
                spriteRenderer.color = Color.white;
                yield return new WaitForSeconds(0.08f);
            }
            if (!IsDead) spriteRenderer.color = Color.white;
        }
    }
}
