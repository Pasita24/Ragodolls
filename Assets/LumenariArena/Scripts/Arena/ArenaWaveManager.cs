using System;
using System.Collections.Generic;
using UnityEngine;

namespace LumenariArena
{
    [DisallowMultipleComponent]
    public sealed class ArenaWaveManager : MonoBehaviour
    {
        public enum EncounterState { Preparing, Spawning, Combat, Intermission, Victory, Defeat }

        [SerializeField] private LumenariCombat combat;
        [SerializeField] private HealthComponent player;
        [SerializeField] private Transform playerBody;
        [SerializeField] private Collider floor;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private WaveDefinition[] waves;
        [Header("Encounter")]
        [SerializeField, Min(0)] private float preparation = 2f;
        [SerializeField, Min(0)] private float healPerWave = 15f;
        [SerializeField, Min(1)] private float detectionRange = 75f;
        [SerializeField, Min(1)] private float attackRange = 32f;
        [SerializeField, Min(1)] private int debugStartingWave = 1;
        [Header("Spawn validation")]
        [SerializeField] private LayerMask solidLayers = Physics.DefaultRaycastLayers;
        [SerializeField, Min(1)] private float safeDistance = 7f;
        [SerializeField, Min(.05f)] private float telegraphTime = .45f;
        [SerializeField, Min(.05f)] private float retryDelay = .35f;
        [SerializeField] private ParticleSystem spawnEffect;
        [SerializeField] private ParticleSystem waveEffect;
        [Header("Corpse cleanup")]
        [SerializeField, Min(1)] private float corpseLifetime = 15f;
        [SerializeField, Min(1)] private int corpseBudget = 12;
        [SerializeField, Min(.1f)] private float minimumCorpseAge = 2.5f;

        [field: SerializeField] public EncounterState State { get; private set; }
        [field: SerializeField] public int CurrentWave { get; private set; }
        [field: SerializeField] public int WaveTotal { get; private set; }
        [field: SerializeField] public int Pending { get; private set; }
        [field: SerializeField] public int Alive { get; private set; }
        [field: SerializeField] public int Eliminated { get; private set; }
        [field: SerializeField] public int TotalSpawned { get; private set; }
        public int Corpses => corpses.Count;
        public bool IsFinished => State == EncounterState.Victory || State == EncounterState.Defeat;
        public IEnumerable<EnemyAI> LiveEnemies => living.Keys;

        private sealed class Tracked
        {
            public EnemyAI Enemy;
            public Action<DamageInfo> Death;
            public Rigidbody[] Bodies;
            public float DiedAt;
        }

        private readonly Dictionary<EnemyAI, Tracked> living = new();
        private readonly List<Tracked> corpses = new();
        private readonly List<int> validSpawns = new();
        private Transform castSpawn;
        private ParticleSystem castEffect;
        private float deadline, nextSpawn, castUntil, cleanupAt;
        private bool started;
        private int lastSpawn = -1;
        private UmbraMaterialStudy materialStudy;
        private WaveDefinition Current => waves[CurrentWave - 1];

        public void ConfigureLineup(int waveIndex,EnemyAI[] lineup) => waves[waveIndex].lineup = lineup;

        public void Configure(LumenariCombat encounter, HealthComponent health, Transform body, Collider ground,
            Transform[] points, WaveDefinition[] definitions, ParticleSystem warning, ParticleSystem signal)
        {
            combat = encounter; player = health; playerBody = body; floor = ground;
            spawnPoints = points; waves = definitions; spawnEffect = warning; waveEffect = signal;
        }

        private void OnEnable()
        {
            materialStudy = GetComponent<UmbraMaterialStudy>();
            player.Died += OnPlayerDeath;
            combat.CombatReset += OnCombatReset;
        }

        private void OnDisable()
        {
            player.Died -= OnPlayerDeath;
            combat.CombatReset -= OnCombatReset;
            ClearEncounter();
        }

        private void Start()
        {
            if (!started)
                OnCombatReset();
        }

        private void OnCombatReset()
        {
            int first = started ? 1 : Mathf.Clamp(debugStartingWave, 1, waves.Length);
            started = true;
            ClearEncounter();
            TotalSpawned = 0;
            lastSpawn = -1;
            Prepare(first, preparation);
        }

        private void Prepare(int wave, float delay)
        {
            CurrentWave = wave;
            WaveTotal = Current.total;
            Pending = WaveTotal;
            Alive = Eliminated = 0;
            State = EncounterState.Preparing;
            deadline = Time.time + delay;
            Signal(1f);
        }

        private void Update()
        {
            if (!started)
                return;

            if (Time.time >= cleanupAt)
            {
                cleanupAt = Time.time + .4f;
                CleanupCorpses();
            }

            switch (State)
            {
                case EncounterState.Preparing:
                    if (Time.time >= deadline)
                    {
                        State = EncounterState.Spawning;
                        nextSpawn = Time.time;
                    }
                    break;
                case EncounterState.Spawning:
                case EncounterState.Combat:
                    TickWave();
                    break;
                case EncounterState.Intermission:
                    if (Time.time >= deadline)
                        Prepare(CurrentWave + 1, 0);
                    break;
            }
        }

        private void TickWave()
        {
            if (Pending == 0 && Alive == 0)
            {
                combat.ClearHostileProjectiles();
                player.Heal(healPerWave);
                if (CurrentWave == waves.Length)
                {
                    State = EncounterState.Victory;
                    Signal(1.5f);
                }
                else
                {
                    State = EncounterState.Intermission;
                    deadline = Time.time + Current.intermission;
                    Signal(.75f);
                }
                return;
            }

            if (castSpawn)
            {
                if (Time.time < castUntil)
                    return;

                if (TryPosition(castSpawn, out var position) && Alive < Current.concurrent)
                {
                    SpawnEnemy(position);
                    nextSpawn = Time.time + Current.spawnInterval;
                }
                else
                    nextSpawn = Time.time + retryDelay;
                CancelSpawn();
                return;
            }

            if (Pending == 0 || Alive >= Current.concurrent || Time.time < nextSpawn)
                return;

            validSpawns.Clear();
            for (int i = 0; i < spawnPoints.Length; i++)
                if (TryPosition(spawnPoints[i], out _))
                    validSpawns.Add(i);
            if (validSpawns.Count == 0)
            {
                nextSpawn = Time.time + retryDelay;
                return;
            }

            if (validSpawns.Count > 1)
                validSpawns.Remove(lastSpawn);
            lastSpawn = validSpawns[UnityEngine.Random.Range(0, validSpawns.Count)];
            castSpawn = spawnPoints[lastSpawn];
            castUntil = Time.time + telegraphTime;
            castEffect = combat.ShowEffect(spawnEffect, castSpawn.position + Vector3.up * .35f,
                Quaternion.identity, telegraphTime + .1f, Vector3.one * .85f);
        }

        private bool TryPosition(Transform point, out Vector3 ground)
        {
            ground = default;
            if (!point)
                return false;
            Vector3 horizontal = Vector3.ProjectOnPlane(point.position - player.transform.position, Vector3.up);
            if (horizontal.sqrMagnitude < safeDistance * safeDistance ||
                !Physics.Raycast(point.position + Vector3.up * 1.3f, Vector3.down, out var hit, 2.6f,
                    solidLayers, QueryTriggerInteraction.Ignore) || hit.collider != floor)
                return false;

            var bounds = floor.bounds;
            ground = hit.point + Vector3.up * .045f;
            const float edge = 1f;
            if (ground.x < bounds.min.x + edge || ground.x > bounds.max.x - edge ||
                ground.z < bounds.min.z + edge || ground.z > bounds.max.z - edge)
                return false;

            var motor = Current.prefab.GetComponent<CharacterController>();
            float radius = motor.radius + .08f;
            Vector3 center = ground + motor.center;
            float extent = Mathf.Max(0, motor.height * .5f - motor.radius);
            // Mantiene la base por encima del suelo mientras comprueba el volumen libre.
            return !Physics.CheckCapsule(center - Vector3.up * (extent - .07f),
                center + Vector3.up * extent, radius, solidLayers, QueryTriggerInteraction.Ignore);
        }

        private void SpawnEnemy(Vector3 position)
        {
            Vector3 facing = Vector3.ProjectOnPlane(player.transform.position - position, Vector3.up);
            var enemy = Instantiate(Current.PrefabFor(Current.total - Pending), position, Quaternion.LookRotation(facing), transform);
            if (materialStudy && materialStudy.isActiveAndEnabled) materialStudy.Paint(enemy.transform);
            enemy.Initialize(player, playerBody, combat, resetWithCombat: false);
            enemy.ConfigureWave(Current.health, Current.damage, Current.projectileSpeed, Current.attackInterval,
                detectionRange, attackRange);
            var entry = new Tracked { Enemy = enemy, Bodies = enemy.GetComponentsInChildren<Rigidbody>() };
            entry.Death = _ => CountDeath(entry);
            living.Add(enemy, entry);
            enemy.Health.Died += entry.Death;
            TotalSpawned++;
            Pending--;
            Alive++;
            State = EncounterState.Combat;
        }

        private void CountDeath(Tracked entry)
        {
            if (!living.Remove(entry.Enemy))
                return;
            entry.Enemy.Health.Died -= entry.Death;
            Alive--;
            Eliminated++;
            entry.DiedAt = Time.time;
            corpses.Add(entry);
        }

        private void CleanupCorpses()
        {
            for (int i = 0; i < corpses.Count;)
            {
                var corpse = corpses[i];
                float age = Time.time - corpse.DiedAt;
                if (materialStudy && materialStudy.isActiveAndEnabled && corpse.Enemy && age >= minimumCorpseAge)
                    materialStudy.PreviewCleanup(corpse.Enemy.transform,corpseLifetime-age);
                if (!corpse.Enemy || ((age >= corpseLifetime || corpses.Count > corpseBudget) &&
                    age >= minimumCorpseAge && IsSettled(corpse)))
                {
                    RemoveEnemy(corpse);
                    corpses.RemoveAt(i);
                }
                else
                    i++;
            }
        }

        private static bool IsSettled(Tracked corpse)
        {
            foreach (var body in corpse.Bodies)
                if (body && !body.isKinematic && !body.IsSleeping() &&
                    (body.linearVelocity.sqrMagnitude > .0256f || body.angularVelocity.sqrMagnitude > .16f))
                    return false;
            return true;
        }

        private void OnPlayerDeath(DamageInfo hit)
        {
            if (State == EncounterState.Defeat || State == EncounterState.Victory)
                return;
            State = EncounterState.Defeat;
            CancelSpawn();
            combat.ClearHostileProjectiles();
            Signal(.55f);
        }

        private void Signal(float scale)
        {
            var point = player.transform.position;
            combat.ShowEffect(waveEffect, point + Vector3.up * .12f, Quaternion.identity,
                1.15f, Vector3.one * scale);
        }

        private void CancelSpawn()
        {
            castSpawn = null;
            if (castEffect)
            {
                castEffect.gameObject.SetActive(false);
                Destroy(castEffect.gameObject);
                castEffect = null;
            }
        }

        private void ClearEncounter()
        {
            CancelSpawn();
            foreach (var enemy in living.Values)
                RemoveEnemy(enemy);
            foreach (var corpse in corpses)
                RemoveEnemy(corpse);
            living.Clear();
            corpses.Clear();
        }

        private static void RemoveEnemy(Tracked entry)
        {
            if (!entry.Enemy)
                return;
            entry.Enemy.Health.Died -= entry.Death;
            entry.Enemy.gameObject.SetActive(false);
            Destroy(entry.Enemy.gameObject);
        }
    }
}
