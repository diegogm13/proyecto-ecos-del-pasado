using Ecos.Core;
using Ecos.Data;
using Ecos.Player;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

namespace Ecos.Enemies
{
    public enum SoldierState { Patrol, Suspicious, Chase, Attack, Search, Return, Stunned }

    /// <summary>
    /// Soldado español (GDD §4 y §6): patrulla una ruta fija con un cono de visión visible en el suelo.
    /// Si ve al jugador se llena una alerta (1.5 s, o 0.75 s si corre); si el jugador se esconde a tiempo
    /// solo revisa la zona y vuelve a su ruta; si la alerta se llena, el cono se pone rojo y lo persigue
    /// hasta perderlo de vista. Las piedras lo distraen. Al ser derrotado queda aturdido 10 s.
    /// Misma estructura que la FSM de TerrainExplorer y el jaguar: estados + NavMeshAgent.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Soldier : MonoBehaviour, IDamageable
    {
        private static readonly int FaceX = Animator.StringToHash("FaceX");
        private static readonly int FaceY = Animator.StringToHash("FaceY");
        private static readonly int Speed = Animator.StringToHash("Speed");

        [SerializeField] private EnemyStats stats;
        [SerializeField] private GameChannels channels;
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private MeshFilter coneFilter;
        [SerializeField] private MeshRenderer coneRenderer;
        [SerializeField] private TMP_Text alertIcon;
        [SerializeField] private Transform[] route;

        [Header("Configuración")]
        [SerializeField] private float hearingRadius = 8f;
        [SerializeField] private float lookAroundSeconds = 2.5f;
        [SerializeField] private int coneSegments = 18;

        private static readonly Color PatrolColor = new(1f, 0.9f, 0.3f, 0.22f);
        private static readonly Color SuspiciousColor = new(1f, 0.6f, 0.1f, 0.32f);
        private static readonly Color ChaseColor = new(1f, 0.15f, 0.1f, 0.38f);
        private static bool spottedHintShown;

        private NavMeshAgent agent;
        private SoldierState state = SoldierState.Patrol;
        private Transform player;
        private IDamageable playerDamageable;
        private PlayerStealth stealth;
        private PlayerMovement2D playerMovement;
        private Vector2 facing = Vector2.down;
        private Vector2 lastSeenPosition;
        private float lastSeenTime;
        private float alert;
        private float health;
        private float nextAttack;
        private float stunnedUntil;
        private float searchUntil = -1f;
        private float arrivedAt = -1f;
        private int routeIndex;
        private Mesh coneMesh;
        private Color coneColor;
        private ContactFilter2D wallFilter;
        private readonly RaycastHit2D[] rayHits = new RaycastHit2D[6];

        public SoldierState State => state;
        public bool IsDead => state == SoldierState.Stunned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => spottedHintShown = false;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.updateRotation = false;   // en 2D solo se mueve el sprite
            agent.updateUpAxis = false;
            health = stats.maxHealth;
            wallFilter = new ContactFilter2D { useTriggers = false };
            wallFilter.SetLayerMask(Physics2D.DefaultRaycastLayers);
            BuildCone();
        }

        private void OnEnable() => channels.noiseMade?.Register(OnNoise);

        private void OnDisable() => channels.noiseMade?.Unregister(OnNoise);

        private void Start()
        {
            nextPerception = Time.time + Random.Range(0f, PerceptionInterval);
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                player = p.transform;
                playerDamageable = p.GetComponent<IDamageable>();
                stealth = p.GetComponent<PlayerStealth>();
                playerMovement = p.GetComponent<PlayerMovement2D>();
            }
            EnterPatrol();
        }

        private bool AgentReady => agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;

        // Marcador con nombre para medir este script en el Profiler (Análisis de Optimización).
        private static readonly ProfilerMarker UpdateMarker = new("Ecos.Soldier.Update");
        private static readonly ProfilerMarker PerceptionMarker = new("Ecos.Soldier.Percepcion");
        private const float PerceptionInterval = 0.1f;
        private float nextPerception;
        private bool seesCached;

        private void Update()
        {
            using (UpdateMarker.Auto()) Tick();
        }

        private void Tick()
        {
            if (player == null || !AgentReady) return;

            if (state == SoldierState.Stunned)
            {
                if (Time.time < stunnedUntil) return;
                health = stats.maxHealth;
                if (body != null) body.color = Color.white;
                coneRenderer.enabled = true;
                EnterReturn();
            }

            // Optimización: la percepción (ángulo + raycast) se evalúa cada 0.1 s y no en cada cuadro.
            // Cada soldado arranca con un desfase aleatorio para que no todos lancen su raycast en el mismo cuadro.
            if (Time.time >= nextPerception)
            {
                nextPerception = Time.time + PerceptionInterval;
                using (PerceptionMarker.Auto()) seesCached = CanSeePlayer();
            }
            bool sees = seesCached;
            if (sees)
            {
                lastSeenPosition = player.position;
                lastSeenTime = Time.time;
            }

            switch (state)
            {
                case SoldierState.Patrol: UpdatePatrol(sees); break;
                case SoldierState.Suspicious: UpdateSuspicious(sees); break;
                case SoldierState.Chase: UpdateChase(sees); break;
                case SoldierState.Attack: UpdateAttack(); break;
                case SoldierState.Search: UpdateSearch(sees); break;
                case SoldierState.Return: UpdateReturn(sees); break;
            }

            UpdateFacing();
            Animate();
            UpdateCone();
        }

        // ───────── Percepción ─────────

        private bool CanSeePlayer()
        {
            if (stealth != null && stealth.IsHidden) return false;

            Vector2 eye = (Vector2)transform.position + Vector2.up * 0.5f;
            Vector2 target = (Vector2)player.position + Vector2.up * 0.4f;
            Vector2 toPlayer = target - eye;
            float distance = toPlayer.magnitude;
            float range = stats.detectionRadius * (stealth != null && stealth.IsQuiet ? 0.7f : 1f);
            if (distance > range) return false;
            if (distance > 0.8f && Vector2.Angle(facing, toPlayer) > stats.visionAngle * 0.5f) return false;

            // Línea de vista: muros, árboles y casas bloquean la visión.
            int count = Physics2D.Raycast(eye, toPlayer.normalized, wallFilter, rayHits, distance);
            for (int i = 0; i < count; i++)
            {
                Transform t = rayHits[i].collider.transform;
                if (t.IsChildOf(transform) || t.IsChildOf(player)) continue;
                return false;
            }
            return true;
        }

        private float AlertTime() =>
            stats.alertTime * (playerMovement != null && playerMovement.IsRunning ? 0.5f : 1f);

        // Una piedra que cae cerca lo distrae: va a revisar el lugar del ruido.
        private void OnNoise(Vector2 position)
        {
            if (state == SoldierState.Chase || state == SoldierState.Attack || state == SoldierState.Stunned) return;
            if (Vector2.Distance(position, transform.position) > hearingRadius) return;
            EnterSearch(position);
        }

        // ───────── Estados ─────────

        private void EnterPatrol()
        {
            state = SoldierState.Patrol;
            agent.speed = stats.patrolSpeed;
            agent.isStopped = false;
            arrivedAt = -1f;
            alert = 0f;
            if (route != null && route.Length > 0) agent.SetDestination(route[routeIndex].position);
        }

        private void EnterSuspicious()
        {
            state = SoldierState.Suspicious;
            agent.isStopped = true;
        }

        private void EnterChase()
        {
            state = SoldierState.Chase;
            alert = 1f;
            agent.isStopped = false;
            agent.speed = stats.chaseSpeed;
            if (!spottedHintShown)
            {
                spottedHintShown = true;
                channels.Toast("¡Te descubrieron! Corre y escóndete agachado (Ctrl) junto a un arbusto.");
            }
        }

        private void EnterSearch(Vector2 position)
        {
            state = SoldierState.Search;
            agent.isStopped = false;
            agent.speed = stats.patrolSpeed;
            searchUntil = -1f;
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
        }

        private void EnterReturn()
        {
            state = SoldierState.Return;
            agent.isStopped = false;
            agent.speed = stats.patrolSpeed;
            alert = 0f;
            if (route != null && route.Length > 0) agent.SetDestination(route[routeIndex].position);
        }

        private void UpdatePatrol(bool sees)
        {
            if (sees) { EnterSuspicious(); return; }
            if (route == null || route.Length == 0 || !HasArrived()) return;

            if (arrivedAt < 0f) arrivedAt = Time.time;
            if (Time.time - arrivedAt < stats.waypointWait) return;
            routeIndex = (routeIndex + 1) % route.Length;
            agent.SetDestination(route[routeIndex].position);
            arrivedAt = -1f;
        }

        // Se detiene y lo mira mientras se llena la alerta; si el jugador se esconde, revisa la zona.
        private void UpdateSuspicious(bool sees)
        {
            if (sees)
            {
                alert += Time.deltaTime / Mathf.Max(0.05f, AlertTime());
                if (alert >= 1f) EnterChase();
                return;
            }
            alert -= Time.deltaTime / Mathf.Max(0.05f, stats.alertTime);
            if (alert <= 0f) EnterSearch(lastSeenPosition);
        }

        private void UpdateChase(bool sees)
        {
            agent.SetDestination(sees ? (Vector2)player.position : lastSeenPosition);
            if (sees && Vector2.Distance(transform.position, player.position) <= stats.attackRange)
            {
                state = SoldierState.Attack;
                agent.ResetPath();
                return;
            }
            if (!sees && Time.time - lastSeenTime > stats.loseSightTime) EnterSearch(lastSeenPosition);
        }

        private void UpdateAttack()
        {
            if (Vector2.Distance(transform.position, player.position) > stats.attackRange + 0.3f)
            {
                state = SoldierState.Chase;
                agent.isStopped = false;
                return;
            }
            if (Time.time < nextAttack) return;
            nextAttack = Time.time + stats.attackCooldown;
            playerDamageable?.TakeDamage(stats.damage, transform.position);
        }

        // Revisa el lugar: llega, mira alrededor unos segundos y vuelve a su ruta.
        private void UpdateSearch(bool sees)
        {
            if (sees) { EnterSuspicious(); return; }
            if (!HasArrived()) return;
            if (searchUntil < 0f) searchUntil = Time.time + lookAroundSeconds;
            facing = Quaternion.Euler(0f, 0f, 140f * Time.deltaTime) * facing;
            if (Time.time >= searchUntil) EnterReturn();
        }

        private void UpdateReturn(bool sees)
        {
            if (sees) { EnterSuspicious(); return; }
            if (HasArrived()) EnterPatrol();
        }

        private bool HasArrived() =>
            !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.15f;

        // ───────── Presentación ─────────

        private void UpdateFacing()
        {
            if (state == SoldierState.Suspicious || state == SoldierState.Attack)
            {
                Vector2 toPlayer = (Vector2)(player.position - transform.position);
                if (toPlayer.sqrMagnitude > 0.01f) facing = toPlayer.normalized;
            }
            else if (agent.velocity.sqrMagnitude > 0.01f)
            {
                facing = ((Vector2)agent.velocity).normalized;
            }
        }

        private void Animate()
        {
            if (animator == null) return;
            animator.SetFloat(FaceX, facing.x);
            animator.SetFloat(FaceY, facing.y);
            animator.SetFloat(Speed, agent.velocity.sqrMagnitude > 0.01f ? 1f : 0f);
        }

        private void UpdateCone()
        {
            float angle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
            coneFilter.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

            Color target = state switch
            {
                SoldierState.Chase or SoldierState.Attack => ChaseColor,
                SoldierState.Suspicious or SoldierState.Search => SuspiciousColor,
                _ => PatrolColor,
            };
            if (target != coneColor) SetConeColor(target);

            if (alertIcon != null)
            {
                alertIcon.text = state switch
                {
                    SoldierState.Chase or SoldierState.Attack => "!",
                    SoldierState.Suspicious or SoldierState.Search => "?",
                    _ => string.Empty,
                };
                alertIcon.color = state == SoldierState.Chase || state == SoldierState.Attack ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.8f, 0.2f);
            }
        }

        // Abanico de visión: radio de detección y ángulo de visión de EnemyStats, apuntando a +X.
        private void BuildCone()
        {
            coneMesh = new Mesh { name = "ConoVision" };
            var vertices = new Vector3[coneSegments + 2];
            var triangles = new int[coneSegments * 3];
            vertices[0] = Vector3.zero;
            float half = stats.visionAngle * 0.5f;
            for (int i = 0; i <= coneSegments; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)coneSegments) * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * stats.detectionRadius;
            }
            for (int i = 0; i < coneSegments; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 2;
                triangles[i * 3 + 2] = i + 1;
            }
            coneMesh.vertices = vertices;
            coneMesh.triangles = triangles;
            coneFilter.sharedMesh = coneMesh;
            SetConeColor(PatrolColor);
        }

        private void SetConeColor(Color c)
        {
            coneColor = c;
            var colors = new Color[coneMesh.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = i == 0 ? c : new Color(c.r, c.g, c.b, c.a * 0.35f);
            coneMesh.colors = colors;
        }

        public void TakeDamage(float amount, Vector2 sourcePosition)
        {
            if (state == SoldierState.Stunned) return;

            health -= amount;
            if (health > 0f)
            {
                lastSeenPosition = player.position;
                lastSeenTime = Time.time;
                EnterChase();
                return;
            }

            // Derrotado: queda aturdido y luego vuelve a patrullar (GDD §8).
            state = SoldierState.Stunned;
            stunnedUntil = Time.time + stats.stunDuration;
            agent.ResetPath();
            if (body != null) body.color = new Color(0.6f, 0.6f, 0.7f);
            coneRenderer.enabled = false;
            if (alertIcon != null) alertIcon.text = "zZ";
            channels.AddScore(stats.scoreOnDefeat, $"{stats.displayName} aturdido");
        }
    }
}
