using System.Collections;
using Ecos.Core;
using Ecos.Data;
using Ecos.World;
using UnityEngine;

namespace Ecos.Enemies
{
    /// <summary>
    /// Serpiente de la hierba alta (GDD §6, guion viñeta 08). Permanece oculta entre la hierba.
    /// Solo asoma cuando el jugador está dentro del pastizal (GrassZone); si entra en su radio,
    /// muerde (10 de daño) y huye.
    /// Estados: Oculta → Ataca → Huye → Ausente → Oculta.
    /// </summary>
    public class Snake : MonoBehaviour, IDamageable
    {
        private enum State { Hidden, Striking, Fleeing, Gone }

        [SerializeField] private EnemyStats stats;
        [SerializeField] private GameChannels channels;
        [SerializeField] private SpriteRenderer snakeRenderer;
        [SerializeField] private Sprite[] snakeFrames;
        [Tooltip("Pastizal de la serpiente: los ojos solo asoman si el jugador está dentro.")]
        [SerializeField] private GrassZone grassZone;
        [Tooltip("Ojos de la serpiente asomándose entre la hierba.")]
        [SerializeField] private SpriteRenderer eyesRenderer;
        [SerializeField] private float respawnSeconds = 25f;

        private static bool hintShown;
        private State state = State.Hidden;
        private Transform player;
        private IDamageable playerDamageable;
        private Vector3 home;
        private float health;
        private float nextCheck;

        public bool IsDead => state == State.Gone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => hintShown = false;

        private void Awake()
        {
            home = transform.position;
            health = stats.maxHealth;
            snakeRenderer.enabled = false;
            SetEyes(false);
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p == null) return;
            player = p.transform;
            playerDamageable = p.GetComponent<IDamageable>();
        }

        // Los ojos parpadean mientras el jugador está en el pastizal aunque aún no esté cerca.
        private void SetEyes(bool on)
        {
            if (eyesRenderer == null) return;
            bool blink = Mathf.Repeat(Time.time, 2.2f) < 0.12f;
            eyesRenderer.enabled = on && !blink;
        }

        private void Update()
        {
            if (player == null || state != State.Hidden) return;

            bool inGrass = grassZone != null && grassZone.PlayerInside;
            SetEyes(inGrass);

            // Revisión periódica en lugar de cada frame (optimización).
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.1f;
            float dist = Vector2.Distance(player.position, transform.position);
            if (dist <= stats.detectionRadius && !GameplayLock.IsLocked) StartCoroutine(Strike());
        }

        private IEnumerator Strike()
        {
            state = State.Striking;
            SetEyes(false);
            snakeRenderer.enabled = true;
            snakeRenderer.color = Color.white;
            transform.position = home;

            // Anticipación: se levanta antes de morder (da tiempo a reaccionar).
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                snakeRenderer.sprite = snakeFrames[(int)(t * 12f) % snakeFrames.Length];
                yield return null;
            }
            snakeRenderer.sprite = snakeFrames[^1];

            if (Vector2.Distance(player.position, transform.position) <= stats.detectionRadius + 0.5f)
            {
                playerDamageable?.TakeDamage(stats.damage, transform.position);
                if (!hintShown)
                {
                    hintShown = true;
                    channels.Toast("Observa la hierba que se mueve.");
                }
            }
            yield return new WaitForSeconds(0.25f);
            yield return Flee();
        }

        private IEnumerator Flee()
        {
            state = State.Fleeing;
            Vector3 away = (transform.position - player.position).normalized;
            if (away.sqrMagnitude < 0.01f) away = Vector3.right;
            Vector3 from = transform.position, to = from + away * 2.5f;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                float k = t / 0.8f;
                transform.position = Vector3.Lerp(from, to, k);
                snakeRenderer.color = new Color(1f, 1f, 1f, 1f - k);
                snakeRenderer.sprite = snakeFrames[(int)(t * 10f) % snakeFrames.Length];
                yield return null;
            }
            snakeRenderer.enabled = false;
            SetEyes(false);
            transform.position = home;
            state = State.Gone;

            yield return new WaitForSeconds(respawnSeconds);
            health = stats.maxHealth;
            state = State.Hidden;
        }

        public void TakeDamage(float amount, Vector2 sourcePosition)
        {
            if (state == State.Gone || state == State.Fleeing) return;
            health -= amount;
            if (health > 0f) return;
            channels.AddScore(stats.scoreOnDefeat, $"{stats.displayName} ahuyentada");
            StopAllCoroutines();
            snakeRenderer.enabled = true;
            StartCoroutine(Flee());
        }
    }
}
