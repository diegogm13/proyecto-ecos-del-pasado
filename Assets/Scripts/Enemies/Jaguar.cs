using Ecos.Core;
using Ecos.Data;
using Ecos.Player;
using Ecos.World;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

namespace Ecos.Enemies
{
    public enum JaguarState { Hidden, Patrol, Chase, Attack, Return, Flee, Defeated }

    /// <summary>
    /// Jaguar de la Zona 2 (GDD §6): sale solo de noche y patrulla cerca de la selva. Persigue al
    /// jugador por NavMesh 2D (esquivando obstáculos) y huye de las fogatas. Estructura igual a la
    /// FSM de TerrainExplorer: estados, NavMeshAgent y transiciones en un solo lugar.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Jaguar : MonoBehaviour, IDamageable
    {
        [SerializeField] private EnemyStats stats;
        [SerializeField] private GameChannels channels;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] rightFrames;
        [SerializeField] private Sprite[] leftFrames;

        [Header("Configuración")]
        [SerializeField] private float patrolRadius = 6f;
        [SerializeField] private float attackRange = 0.9f;
        [SerializeField] private float fireAvoidRadius = 3.5f;
        [SerializeField] private float fleeDistance = 5f;
        [SerializeField] private float frameRate = 8f;

        private NavMeshAgent agent;
        private JaguarState state = JaguarState.Hidden;
        private Vector3 home;
        private Transform player;
        private IDamageable playerDamageable;
        private PlayerStealth stealth;
        private Vector2 fleeFrom;
        private float health;
        private float nextThink;
        private float nextAttack;
        private float arrivedAt = -1f;
        private bool facingLeft;

        public JaguarState State => state;
        public bool IsDead => state == JaguarState.Defeated;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.updateRotation = false;   // en 2D solo se mueve el sprite
            agent.updateUpAxis = false;
            home = transform.position;
            health = stats.maxHealth;
            SetVisible(false);
        }

        private void OnEnable()
        {
            channels.nightChanged.Register(OnNightChanged);
            channels.noiseMade?.Register(OnNoise);
        }

        private void OnDisable()
        {
            channels.nightChanged.Unregister(OnNightChanged);
            channels.noiseMade?.Unregister(OnNoise);
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p == null) return;
            player = p.transform;
            playerDamageable = p.GetComponent<IDamageable>();
            stealth = p.GetComponent<PlayerStealth>();
        }

        // Una piedra que cae cerca lo distrae: va a revisar el lugar del ruido (GDD §4).
        private void OnNoise(Vector2 position)
        {
            if (state != JaguarState.Patrol || !AgentReady) return;
            if (Vector2.Distance(position, transform.position) > stats.detectionRadius * 2.5f) return;
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                arrivedAt = -1f;
            }
        }

        // La antorcha equipada lo ahuyenta igual que una fogata (GDD §8).
        private bool PlayerHoldsTorch()
        {
            ItemDefinition e = channels.inventory.Equipped;
            return e != null && e.id == "antorcha";
        }

        private void OnNightChanged(bool isNight)
        {
            if (isNight) Appear();
            else Hide();
        }

        // Al caer la noche aparece en su punto de patrulla; si fue derrotado, vuelve con la vida completa.
        private void Appear()
        {
            if (state == JaguarState.Defeated) health = stats.maxHealth;
            if (!agent.enabled) agent.enabled = true;
            if (NavMesh.SamplePosition(home, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
            SetVisible(true);
            EnterPatrol();
        }

        // De día se retira a la selva: no es visible ni ataca.
        private void Hide()
        {
            state = JaguarState.Hidden;
            SetVisible(false);
            if (AgentReady) agent.ResetPath();
        }

        private void SetVisible(bool visible)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = visible;
        }

        private bool AgentReady => agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;

        private static readonly ProfilerMarker UpdateMarker = new("Ecos.Jaguar.Update");

        private void Update()
        {
            using (UpdateMarker.Auto()) Tick();
        }

        private void Tick()
        {
            if (state == JaguarState.Hidden || state == JaguarState.Defeated || player == null || !AgentReady) return;

            Animate();

            // Revisión periódica en lugar de cada frame (igual que la serpiente y la FSM de TerrainExplorer).
            if (Time.time >= nextThink)
            {
                nextThink = Time.time + 0.1f;
                Think();
            }

            switch (state)
            {
                case JaguarState.Patrol: UpdatePatrol(); break;
                case JaguarState.Chase: UpdateChase(); break;
                case JaguarState.Attack: UpdateAttack(); break;
                case JaguarState.Return: UpdateReturn(); break;
                case JaguarState.Flee: UpdateFlee(); break;
            }
        }

        // Transiciones que dependen de lo que ocurre alrededor (fogatas y jugador).
        private void Think()
        {
            Vector2 me = transform.position;
            float distance = Vector2.Distance(player.position, me);
            bool torchNear = PlayerHoldsTorch() && distance <= fireAvoidRadius;

            if (Campfire.AnyWithin(me, fireAvoidRadius) || torchNear)
            {
                fleeFrom = torchNear ? (Vector2)player.position : Campfire.NearestPosition(me);
                if (state != JaguarState.Flee) EnterFlee();
                return;
            }

            // Agachado lo detecta a la mitad de distancia; escondido (agachado en arbusto o milpa) no lo ve.
            float radius = stats.detectionRadius * (stealth != null && stealth.IsQuiet ? 0.5f : 1f);
            bool hidden = stealth != null && stealth.IsHidden;
            bool canSeePlayer = distance <= radius && !hidden && !GameplayLock.IsLocked
                                && !Campfire.AnyWithin(player.position, fireAvoidRadius);

            if (state == JaguarState.Patrol && canSeePlayer) EnterChase();
            else if ((state == JaguarState.Chase || state == JaguarState.Attack) && !canSeePlayer && distance > stats.detectionRadius * 1.5f) EnterReturn();
        }

        private void EnterPatrol()
        {
            state = JaguarState.Patrol;
            arrivedAt = -1f;
            agent.speed = stats.patrolSpeed;
            agent.isStopped = false;
        }

        private void EnterChase()
        {
            state = JaguarState.Chase;
            agent.speed = stats.chaseSpeed;
            agent.isStopped = false;
        }

        private void EnterAttack()
        {
            state = JaguarState.Attack;
            agent.ResetPath();
        }

        private void EnterReturn()
        {
            state = JaguarState.Return;
            agent.speed = stats.patrolSpeed;
            agent.isStopped = false;
        }

        private void EnterFlee()
        {
            state = JaguarState.Flee;
            agent.speed = stats.chaseSpeed;
            agent.isStopped = false;
        }

        // Patrulla: elige un punto de la NavMesh cerca de su origen, espera y vuelve a elegir.
        private void UpdatePatrol()
        {
            if (!HasArrived())
            {
                return;
            }
            if (arrivedAt < 0f) arrivedAt = Time.time;
            if (Time.time - arrivedAt < stats.waypointWait) return;

            Vector2 offset = Random.insideUnitCircle * patrolRadius;
            if (NavMesh.SamplePosition(home + (Vector3)offset, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
            arrivedAt = -1f;
        }

        private void UpdateChase()
        {
            agent.SetDestination(player.position);
            if (Vector2.Distance(transform.position, player.position) <= attackRange) EnterAttack();
        }

        private void UpdateAttack()
        {
            float distance = Vector2.Distance(transform.position, player.position);
            if (distance > attackRange + 0.3f)
            {
                EnterChase();
                return;
            }
            if (Time.time >= nextAttack)
            {
                nextAttack = Time.time + stats.attackCooldown;
                playerDamageable?.TakeDamage(stats.damage, transform.position);
            }
        }

        private void UpdateReturn()
        {
            agent.SetDestination(home);
            if (HasArrived()) EnterPatrol();
        }

        // Se aleja del fuego (fogata o antorcha) hasta quedar fuera de su radio.
        private void UpdateFlee()
        {
            Vector2 me = transform.position;
            Vector2 away = (me - fleeFrom).normalized;
            if (away.sqrMagnitude < 0.01f) away = Vector2.left;

            if (NavMesh.SamplePosition(me + away * fleeDistance, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
            bool torchNear = PlayerHoldsTorch() && Vector2.Distance(player.position, me) <= fireAvoidRadius + 1f;
            if (!Campfire.AnyWithin(me, fireAvoidRadius + 1f) && !torchNear) EnterReturn();
        }

        private bool HasArrived() =>
            !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f;

        // Cambia de sprite según la dirección real del agente (blend por dirección, sin Animator).
        private void Animate()
        {
            if (spriteRenderer == null) return;
            if (agent.velocity.x < -0.05f) facingLeft = true;
            else if (agent.velocity.x > 0.05f) facingLeft = false;

            Sprite[] frames = facingLeft ? leftFrames : rightFrames;
            if (frames == null || frames.Length == 0) return;
            spriteRenderer.sprite = frames[(int)(Time.time * frameRate) % frames.Length];
        }

        public void TakeDamage(float amount, Vector2 sourcePosition)
        {
            if (state == JaguarState.Hidden || state == JaguarState.Defeated) return;

            health -= amount;
            if (health > 0f)
            {
                if (state == JaguarState.Patrol || state == JaguarState.Return) EnterChase();
                return;
            }

            // Derrotado: huye de la zona y vuelve en la siguiente noche.
            state = JaguarState.Defeated;
            channels.AddScore(stats.scoreOnDefeat, $"{stats.displayName} ahuyentado");
            if (AgentReady) agent.ResetPath();
            SetVisible(false);
        }
    }
}
