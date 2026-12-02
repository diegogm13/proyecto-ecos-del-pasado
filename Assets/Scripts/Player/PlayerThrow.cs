using System.Collections;
using Ecos.Core;
using Ecos.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ecos.Player
{
    /// <summary>
    /// Clic derecho (GDD §4): lanza una piedra hacia el puntero. Al caer hace ruido (canal noiseMade)
    /// que distrae a los animales y, más adelante, a los soldados. Usa un solo proyectil reutilizado
    /// (sin Instantiate/Destroy por lanzamiento: no genera basura para el Garbage Collector).
    /// </summary>
    public class PlayerThrow : MonoBehaviour
    {
        [SerializeField] private CharacterStats stats;
        [SerializeField] private GameChannels channels;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMovement2D movement;
        [SerializeField] private ItemDefinition stone;
        [SerializeField] private Sprite projectileSprite;
        [SerializeField] private ParticleSystem dustParticles;
        [SerializeField] private float flightSpeed = 10f;

        private static bool hintShown;
        private readonly RaycastHit2D[] rayHits = new RaycastHit2D[6];
        private ContactFilter2D wallsOnly;
        private Transform projectile;
        private float nextThrow;
        private bool flying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => hintShown = false;

        private void Awake()
        {
            wallsOnly = new ContactFilter2D { useTriggers = false };
            wallsOnly.SetLayerMask(Physics2D.DefaultRaycastLayers);
        }

        private void OnEnable() => input.ThrowPressed += Throw;

        private void OnDisable() => input.ThrowPressed -= Throw;

        private void Throw()
        {
            if (flying || Time.time < nextThrow) return;
            if (!channels.inventory.Has(stone))
            {
                channels.Toast("No tienes piedras. Recoge piedras del suelo con E.");
                return;
            }

            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.4f;
            Vector2 direction = movement.Facing;
            float distance = stats.stoneThrowDistance;
            if (Mouse.current != null && Camera.main != null)
            {
                Vector2 target = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                Vector2 toTarget = target - origin;
                if (toTarget.sqrMagnitude > 0.04f)
                {
                    direction = toTarget.normalized;
                    distance = Mathf.Min(distance, toTarget.magnitude);
                }
            }

            // La piedra se detiene en el primer muro u obstáculo sólido.
            int count = Physics2D.Raycast(origin, direction, wallsOnly, rayHits, distance);
            for (int i = 0; i < count; i++)
            {
                if (rayHits[i].collider.transform.IsChildOf(transform)) continue;
                distance = Mathf.Max(0.3f, rayHits[i].distance - 0.2f);
                break;
            }

            channels.inventory.Remove(stone, 1);
            nextThrow = Time.time + stats.stoneCooldown;
            StartCoroutine(Fly(origin, origin + direction * distance));
        }

        private IEnumerator Fly(Vector2 from, Vector2 to)
        {
            flying = true;
            Transform p = GetProjectile();
            p.gameObject.SetActive(true);

            float duration = Mathf.Max(0.15f, Vector2.Distance(from, to) / flightSpeed);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                Vector2 pos = Vector2.Lerp(from, to, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 0.6f);   // arco
                p.position = pos;
                p.Rotate(0f, 0f, 720f * Time.deltaTime);
                yield return null;
            }

            p.gameObject.SetActive(false);
            if (dustParticles != null)
            {
                dustParticles.transform.position = to;
                dustParticles.Emit(10);
            }
            channels.noiseMade?.Raise(to);
            if (!hintShown)
            {
                hintShown = true;
                channels.Toast("La piedra hace ruido: distrae a los animales cercanos.");
            }
            flying = false;
        }

        private Transform GetProjectile()
        {
            if (projectile != null) return projectile;
            var go = new GameObject("PiedraLanzada");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = projectileSprite;
            sr.sortingOrder = 60;
            projectile = go.transform;
            return projectile;
        }
    }
}
