using System.Collections;
using System.Collections.Generic;
using Ecos.Core;
using Ecos.Data;
using UnityEngine;

namespace Ecos.Player
{
    /// <summary>
    /// Clic izquierdo (GDD §4 y §8): usa el arma equipada (cuchillo 12, antorcha 8) o da un golpe de 5
    /// si no hay ninguna. Daña a todo IDamageable frente al jugador y lanza partículas en el impacto.
    /// </summary>
    public class PlayerAttack : MonoBehaviour
    {
        [SerializeField] private CharacterStats stats;
        [SerializeField] private GameChannels channels;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMovement2D movement;
        [SerializeField] private Transform visual;
        [SerializeField] private ParticleSystem hitParticles;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip swingClip;
        [SerializeField] private AudioClip hitClip;

        private readonly Collider2D[] hits = new Collider2D[8];
        private readonly HashSet<IDamageable> struck = new();
        private ContactFilter2D filter;
        private float nextAttack;

        private void Awake()
        {
            filter = new ContactFilter2D { useTriggers = true };
            filter.NoFilter();
        }

        private void OnEnable() => input.AttackPressed += Attack;

        private void OnDisable() => input.AttackPressed -= Attack;

        private void Attack()
        {
            if (Time.time < nextAttack) return;
            nextAttack = Time.time + stats.attackCooldown;

            ItemDefinition weapon = channels.inventory.Equipped;
            float damage = weapon != null ? weapon.amount : stats.unarmedDamage;

            // Zona del golpe: frente al jugador (el pivote está en los pies).
            Vector2 center = (Vector2)transform.position + Vector2.up * 0.3f + movement.Facing * (stats.attackRange * 0.7f);
            float radius = stats.attackRange * 0.6f;

            struck.Clear();
            int count = Physics2D.OverlapCircle(center, radius, filter, hits);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = hits[i];
                if (col.transform.IsChildOf(transform)) continue;   // no golpearse a sí mismo
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || !struck.Add(target)) continue;

                target.TakeDamage(damage, transform.position);
                Burst(col.ClosestPoint(center), 14);
            }

            if (struck.Count == 0) Burst(center, 5);   // golpe al aire: un destello pequeño
            PlaySound(swingClip, 0.6f);
            if (struck.Count > 0) PlaySound(hitClip, 0.9f);
            StartCoroutine(Lunge());
        }

        private void PlaySound(AudioClip clip, float volume)
        {
            if (audioSource == null || clip == null) return;
            audioSource.pitch = Random.Range(0.93f, 1.07f);
            audioSource.PlayOneShot(clip, volume);
        }

        private void Burst(Vector2 position, int amount)
        {
            if (hitParticles == null) return;
            hitParticles.transform.position = position;
            hitParticles.Emit(amount);
        }

        // Pequeño impulso del sprite hacia adelante: se lee como un golpe sin animación propia.
        private IEnumerator Lunge()
        {
            if (visual == null) yield break;
            Vector3 rest = visual.localPosition;
            visual.localPosition = rest + (Vector3)(movement.Facing * 0.12f);
            yield return new WaitForSeconds(0.08f);
            visual.localPosition = rest;
        }
    }
}
