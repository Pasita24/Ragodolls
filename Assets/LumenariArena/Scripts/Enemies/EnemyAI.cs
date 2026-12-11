using UnityEngine;

namespace LumenariArena
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(HealthComponent), typeof(RagdollTarget))]
    public sealed class EnemyAI : MonoBehaviour
    {
        public enum EnemyState { Idle, Chase, Windup, Attack, Recovery, Stagger, Dead }

        [Header("Ground movement")]
        [SerializeField, Min(.1f)] private float movementSpeed = 2.5f;
        [SerializeField, Min(1f)] private float detectionRange = 25f;
        [SerializeField, Min(.1f)] private float preferredAttackDistance = 10f;
        [SerializeField, Min(.1f)] private float minimumAttackDistance = 4f;
        [SerializeField, Min(.1f)] private float maximumAttackRange = 25f;
        [SerializeField, Min(1f)] private float rotationSpeed = 280f;
        [SerializeField, Min(.1f)] private float separationRadius = 1.5f;
        [SerializeField] private LayerMask worldMask = Physics.DefaultRaycastLayers;

        [Header("Umbra Bolt")]
        [SerializeField] private SpellDefinition bolt;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Transform aimTarget;
        [SerializeField] private Transform chargeOrb;
        [SerializeField] private ParticleSystem chargeParticles;
        [SerializeField, Min(.1f)] private float recovery = 1.4f;
        [SerializeField, Min(.1f)] private float attackInterval = 3f;
        [SerializeField, Min(0f)] private float attackVariation = .55f;

        [Header("Encounter")]
        [SerializeField] private HealthComponent target;
        [SerializeField] private Transform targetBody;
        [SerializeField] private LumenariCombat combat;

        private CharacterController motor;
        private HealthComponent health;
        private RagdollTarget ragdoll;
        private Vector3 spawnPosition, staggerVelocity;
        private Quaternion spawnRotation;
        private float stateUntil, nextAttack, fallSpeed, phase;
        private System.Random cadence;
        private bool resetOnCombatReset = true;
        private float? waveDamage, waveProjectileSpeed;
        private Transform torso, leftLeg, rightLeg;
        private Quaternion torsoRest, leftRest, rightRest;
        private readonly Collider[] nearby = new Collider[16];

        public EnemyState State { get; private set; }
        public HealthComponent Health => health;
        public Transform AimTarget => aimTarget;
        public bool IsAlive => health && !health.IsDead;
        public bool IsSelectable => isActiveAndEnabled && IsAlive;
        public Vector3 Position => transform.position;
        public Vector3 LastShotDirection { get; private set; }
        public int ShotsFired { get; private set; }
        public bool IsTelegraphing => chargeOrb && chargeOrb.gameObject.activeSelf;

        public void Configure(SpellDefinition spell, Transform origin, Transform selectionPoint, Transform orb,
            ParticleSystem particles)
        {
            bolt = spell;
            muzzle = origin;
            aimTarget = selectionPoint;
            chargeOrb = orb;
            chargeParticles = particles;
        }

        public void Initialize(HealthComponent player, Transform body, LumenariCombat encounter, bool resetWithCombat = true)
        {
            if (isActiveAndEnabled && Application.isPlaying)
                UnbindEncounter();
            target = player;
            targetBody = body;
            combat = encounter;
            resetOnCombatReset = resetWithCombat;
            if (isActiveAndEnabled && Application.isPlaying)
                BindEncounter();
        }

        public void ConfigureWave(float maxHealth, float damage, float projectileSpeed, float releaseInterval,
            float detection, float range)
        {
            health.Configure(maxHealth);
            waveDamage = damage;
            waveProjectileSpeed = projectileSpeed;
            attackInterval = releaseInterval;
            detectionRange = detection;
            maximumAttackRange = range;
            nextAttack = Time.time + (float)cadence.NextDouble() * attackVariation;
        }

        private void Awake()
        {
            motor = GetComponent<CharacterController>();
            health = GetComponent<HealthComponent>();
            ragdoll = GetComponent<RagdollTarget>();
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            cadence = new System.Random(Mathf.RoundToInt(spawnPosition.x * 481f + spawnPosition.z * 173f));
            torso = FindShell("Torso");
            leftLeg = FindShell("Muslo izq.");
            rightLeg = FindShell("Muslo der.");
            torsoRest = torso.localRotation;
            leftRest = leftLeg.localRotation;
            rightRest = rightLeg.localRotation;
        }

        private Transform FindShell(string segment) => transform.Find(segment).GetChild(0);

        private void OnEnable()
        {
            health.Died += OnDeath;
            health.Damaged += OnDamage;
            BindEncounter();
        }

        private void OnDisable()
        {
            health.Died -= OnDeath;
            health.Damaged -= OnDamage;
            UnbindEncounter();
            ShowCharge(false);
        }

        private void BindEncounter()
        {
            if (target)
                target.Died += OnTargetDeath;
            if (combat && resetOnCombatReset)
                combat.CombatReset += ResetEnemy;
        }

        private void UnbindEncounter()
        {
            if (target)
                target.Died -= OnTargetDeath;
            if (combat)
                combat.CombatReset -= ResetEnemy;
        }

        private void Update()
        {
            if (!IsAlive)
                return;
            if (transform.position.y < -7f)
            {
                health.Defeat();
                return;
            }

            float dt = Time.deltaTime;
            Vector3 goal = targetBody ? targetBody.position : transform.position;
            Vector3 delta = goal - transform.position;
            Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
            Vector3 movement = Vector3.zero;

            if (State == EnemyState.Stagger)
            {
                movement = staggerVelocity;
                staggerVelocity = Vector3.MoveTowards(staggerVelocity, Vector3.zero, 16f * dt);
                if (Time.time >= stateUntil)
                    State = EnemyState.Idle;
            }
            else if (!target || !targetBody || target.IsDead || !combat ||
                     (State == EnemyState.Idle && delta.sqrMagnitude > detectionRange * detectionRange))
            {
                EnterIdle();
            }
            else
            {
                if (flat.sqrMagnitude > .04f)
                {
                    var desired = Quaternion.LookRotation(flat, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, rotationSpeed * dt);
                }
                movement = Think(goal, flat);
            }

            fallSpeed = motor.isGrounded && fallSpeed < 0 ? -2f : Mathf.Max(-22f, fallSpeed - 24f * dt);
            Vector3 before = transform.position;
            motor.Move((movement + Vector3.up * fallSpeed) * dt);
            float travelled = Vector3.ProjectOnPlane(transform.position - before, Vector3.up).magnitude;
            Pose(travelled, dt);
        }

        private Vector3 Think(Vector3 goal, Vector3 flat)
        {
            float distance = flat.magnitude;
            switch (State)
            {
                case EnemyState.Idle:
                    State = EnemyState.Chase;
                    break;
                case EnemyState.Windup:
                    if (!CanShoot(goal))
                    {
                        ShowCharge(false);
                        State = EnemyState.Chase;
                        nextAttack = Time.time + .25f;
                    }
                    else if (Time.time >= stateUntil)
                    {
                        ShowCharge(false);
                        State = EnemyState.Attack;
                        Vector3 direction = (goal - muzzle.position).normalized;
                        if (direction.sqrMagnitude > .001f)
                        {
                            LastShotDirection = direction;
                            ShotsFired++;
                            combat.SpawnProjectile(bolt, muzzle.position, direction, transform, waveDamage, waveProjectileSpeed);
                            combat.PlayEnemyRelease(muzzle.position);
                        }
                        stateUntil = Time.time + recovery;
                        float interval = waveDamage.HasValue ? attackInterval - bolt.castTime : attackInterval;
                        nextAttack = Time.time + Mathf.Max(recovery, interval +
                            ((float)cadence.NextDouble() * 2 - 1) * attackVariation);
                    }
                    else
                    {
                        float strength = 1f - (stateUntil - Time.time) / bolt.castTime;
                        chargeOrb.localScale = Vector3.one * Mathf.Lerp(.13f, .46f, Mathf.SmoothStep(0, 1, strength));
                    }
                    return Vector3.zero;
                case EnemyState.Attack:
                    State = EnemyState.Recovery;
                    return Vector3.zero;
                case EnemyState.Recovery:
                    if (Time.time < stateUntil)
                        return Vector3.zero;
                    State = EnemyState.Chase;
                    break;
            }

            bool overhead = Mathf.Abs(goal.y - muzzle.position.y) >= minimumAttackDistance;
            bool tooClose = distance < minimumAttackDistance && !overhead;
            bool canShoot = CanShoot(goal);
            if (Time.time >= nextAttack && !tooClose && distance <= preferredAttackDistance + .8f && canShoot)
            {
                State = EnemyState.Windup;
                stateUntil = Time.time + bolt.castTime;
                ShowCharge(true);
                combat.PlayEnemyCharge(muzzle.position);
                return Vector3.zero;
            }

            Vector3 chosen = tooClose
                ? (distance > .12f ? -flat.normalized : -transform.forward)
                : distance > preferredAttackDistance + .6f || !canShoot ? flat.normalized : Vector3.zero;
            return AvoidObstacles(chosen + Separation() * .9f) * movementSpeed;
        }

        private bool CanShoot(Vector3 goal)
        {
            Vector3 ray = goal - muzzle.position;
            if (ray.sqrMagnitude > maximumAttackRange * maximumAttackRange || ray.sqrMagnitude < .005f)
                return false;
            return !MagicProjectile.Sweep(muzzle.position, bolt.radius, ray.normalized, ray.magnitude, worldMask,
                       transform, out var hit, CombatTeam.Enemy) || hit.collider.GetComponentInParent<HealthComponent>() == target;
        }

        private Vector3 Separation()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * .6f, separationRadius,
                nearby, worldMask, QueryTriggerInteraction.Ignore);
            Vector3 push = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                if (!nearby[i].TryGetComponent<EnemyAI>(out var other) || other == this || !other.IsAlive)
                    continue;
                Vector3 away = Vector3.ProjectOnPlane(transform.position - other.Position, Vector3.up);
                if (away.sqrMagnitude > .0025f)
                    push += away.normalized * (1f - Mathf.Clamp01(away.magnitude / separationRadius));
            }
            return Vector3.ClampMagnitude(push, 1f);
        }

        private Vector3 AvoidObstacles(Vector3 chosen)
        {
            float speed = Mathf.Min(1f, chosen.magnitude);
            if (speed < .02f)
                return Vector3.zero;
            Vector3 start = transform.position + Vector3.up * .65f;
            Vector3 normal = chosen.normalized;
            if (!MagicProjectile.Sweep(start, .26f, normal, .85f, worldMask, transform, out var wall))
                return normal * speed;

            Vector3 slide = Vector3.ProjectOnPlane(normal, wall.normal);
            slide.y = 0;
            if (slide.sqrMagnitude > .1f)
                return slide.normalized * speed;
            var right = Vector3.Cross(Vector3.up, normal);
            if (!MagicProjectile.Sweep(start, .26f, right, .85f, worldMask, transform, out _))
                return right * speed;
            return MagicProjectile.Sweep(start, .26f, -right, .85f, worldMask, transform, out _) ? Vector3.zero : -right * speed;
        }

        private void Pose(float travel, float dt)
        {
            phase += travel * 10f;
            bool stepping = travel > .002f;
            float swing = stepping ? Mathf.Sin(phase) * 10f : 0f;
            float pitch = State == EnemyState.Windup ? -8f :
                State == EnemyState.Attack ? 9f : State == EnemyState.Stagger ? -13f : 0f;
            float weight = 1f - Mathf.Exp(-16f * dt);
            torso.localRotation = Quaternion.Slerp(torso.localRotation, torsoRest * Quaternion.Euler(pitch, 0, 0), weight);
            leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, leftRest * Quaternion.Euler(swing, 0, 0), weight);
            rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, rightRest * Quaternion.Euler(-swing, 0, 0), weight);
        }

        private void ShowCharge(bool visible)
        {
            chargeOrb.gameObject.SetActive(visible);
            chargeOrb.localScale = Vector3.one * .13f;
            if (visible)
                chargeParticles.Play(true);
            else
                chargeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void EnterIdle()
        {
            if (State == EnemyState.Windup)
                ShowCharge(false);
            State = EnemyState.Idle;
        }

        private void OnTargetDeath(DamageInfo hit)
        {
            if (IsAlive)
                EnterIdle();
        }

        private void OnDamage(DamageInfo hit)
        {
            if (!IsAlive || (hit.Reaction != ImpactReaction.Strong && !hit.Radial))
                return;
            ShowCharge(false);
            State = EnemyState.Stagger;
            stateUntil = Time.time + (hit.Radial ? .34f : .54f);
            nextAttack = stateUntil + .25f;
            staggerVelocity = Vector3.ProjectOnPlane(hit.Direction, Vector3.up).normalized * Mathf.Clamp(hit.Impulse / 7f, 0, 5);
        }

        private void OnDeath(DamageInfo hit)
        {
            ShowCharge(false);
            ResetPose();
            motor.enabled = false;
            State = EnemyState.Dead;
        }

        private void ResetPose()
        {
            torso.localRotation = torsoRest;
            leftLeg.localRotation = leftRest;
            rightLeg.localRotation = rightRest;
        }

        private void ResetEnemy()
        {
            motor.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            ragdoll.ResetTarget();
            ResetPose();
            ShowCharge(false);
            fallSpeed = phase = 0;
            staggerVelocity = Vector3.zero;
            ShotsFired = 0;
            LastShotDirection = Vector3.zero;
            State = EnemyState.Idle;
            nextAttack = Time.time + .25f + (float)cadence.NextDouble() * attackVariation;
        }
    }
}
