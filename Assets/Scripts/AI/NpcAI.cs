using System;
using System.Collections.Generic;
using UnityEngine;

namespace GtaCity
{
    public enum NpcState
    {
        Patrol,
        SeatedInCar,
        DrivingChase,
        FightMelee,
        FightGun,
        Flee,
        Dead
    }

    /// <summary>
    /// AI for Civilians, Car Drivers (who can be carjacked), Hostile Thugs, and Police Officers.
    /// </summary>
    [RequireComponent(typeof(HealthSystem))]
    [RequireComponent(typeof(HumanoidVisuals))]
    public class NpcAI : MonoBehaviour
    {
        public static readonly List<NpcAI> AllNpcs = new List<NpcAI>();

        [SerializeField] private CharacterRole role = CharacterRole.Civilian;
        [SerializeField] private float walkSpeed = 2.6f;
        [SerializeField] private float runSpeed = 5.6f;
        [SerializeField] private float meleeDamage = 10f;
        [SerializeField] private float gunDamage = 9f;

        public CharacterRole Role => role;
        public NpcState State { get; private set; } = NpcState.Patrol;
        public bool IsDead => _health != null && _health.IsDead;
        public bool IsMissionEnemy { get; set; }

        private HealthSystem _health;
        private HumanoidVisuals _visuals;
        private CapsuleCollider _col;
        private Rigidbody _rb;

        private CarController _ownedCar;
        private Vector3 _patrolOrigin;
        private Vector3 _patrolTarget;
        private float _actionTimer;
        private float _patrolWaitTimer;
        private int _combo;

        public event Action<NpcAI> OnNpcDied;

        private void OnEnable()
        {
            if (!AllNpcs.Contains(this))
                AllNpcs.Add(this);
        }

        private void OnDisable()
        {
            AllNpcs.Remove(this);
        }

        private void Awake()
        {
            _health = GetComponent<HealthSystem>();
            _visuals = GetComponent<HumanoidVisuals>();
            _col = gameObject.AddComponent<CapsuleCollider>();
            _col.height = 1.8f;
            _col.radius = 0.36f;
            _col.center = new Vector3(0f, 0.9f, 0f);

            _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = 70f;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void Initialize(CharacterRole npcRole, Color shirtColor, Color pantsColor, float maxHp = 80f)
        {
            role = npcRole;
            _visuals.BuildRig(npcRole, shirtColor, pantsColor);
            _health.Configure(maxHp, true);
            _health.OnDamaged += HandleDamaged;
            _health.OnDied += HandleDied;

            _patrolOrigin = transform.position;
            PickNextPatrolPoint();

            if (role == CharacterRole.Thug)
            {
                meleeDamage = 13f;
                State = NpcState.FightMelee;
            }
            else if (role == CharacterRole.Police)
            {
                _visuals.SetPistolVisible(true);
                State = NpcState.FightGun;
            }
        }

        public void SetAsCarDriver(CarController car)
        {
            _ownedCar = car;
            State = (role == CharacterRole.Police) ? NpcState.DrivingChase : NpcState.SeatedInCar;
            _col.enabled = false;
            _rb.isKinematic = true;
            _visuals.SetSeated(true);
            _visuals.SetPistolVisible(false);

            Transform seat = car.DriverSeat != null ? car.DriverSeat : car.transform;
            transform.SetParent(seat);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void EjectFromCar(Vector3 ejectPos, Vector3 attackerPos)
        {
            _ownedCar = null;
            transform.SetParent(null);
            transform.position = ejectPos;
            Vector3 lookDir = attackerPos - ejectPos;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(lookDir.normalized);

            _col.enabled = true;
            _rb.isKinematic = false;
            _visuals.SetSeated(false);

            if (role == CharacterRole.Police)
            {
                _visuals.SetPistolVisible(true);
                State = NpcState.FightGun;
            }
            else
            {
                // Half of drivers angrily fight back when carjacked, others flee!
                State = (UnityEngine.Random.value > 0.45f) ? NpcState.FightMelee : NpcState.Flee;
                GameHUD.Instance?.ShowToast(
                    State == NpcState.FightMelee ? "Driver gusse mein hai — ladai karne aa raha hai!" : "Driver dar ke bhaag gaya!",
                    new Color(1f, 0.85f, 0.4f));
            }
        }

        private void HandleDamaged(float dmg, GameObject attacker, Vector3 hitDir)
        {
            _visuals.TriggerHitFlash();
            if (!_rb.isKinematic && hitDir.sqrMagnitude > 0.01f)
            {
                _rb.AddForce(hitDir.normalized * 4.5f + Vector3.up * 1.5f, ForceMode.VelocityChange);
            }

            if (State == NpcState.Patrol || State == NpcState.Flee)
            {
                if (role == CharacterRole.Civilian)
                    State = (UnityEngine.Random.value > 0.5f) ? NpcState.FightMelee : NpcState.Flee;
                else if (role == CharacterRole.Police)
                    State = NpcState.FightGun;
                else if (role == CharacterRole.Thug)
                    State = NpcState.FightMelee;
            }
        }

        private void HandleDied(GameObject attacker)
        {
            State = NpcState.Dead;
            _col.enabled = false;
            _rb.isKinematic = true;
            _visuals.SetDead(true);
            _visuals.SetPistolVisible(false);

            if (attacker != null && attacker.GetComponent<PlayerController>() != null)
            {
                var player = PlayerController.Instance;
                if (player != null)
                {
                    int cashDrop = role == CharacterRole.Thug ? 65 : (role == CharacterRole.Police ? 40 : 25);
                    player.AddCash(cashDrop);
                    if (role == CharacterRole.Police)
                    {
                        player.GetComponent<CombatSystem>()?.AddAmmo(12);
                        WantedSystem.Instance?.ReportCrime(35f, 2);
                    }
                    else if (role == CharacterRole.Civilian)
                    {
                        WantedSystem.Instance?.ReportCrime(25f, 1);
                    }
                }
            }

            OnNpcDied?.Invoke(this);
        }

        public bool CanSeePlayer(float range = 42f)
        {
            var player = PlayerController.Instance;
            if (player == null || player.IsWasted) return false;
            float dist = Vector3.Distance(transform.position, player.transform.position);
            return dist <= range;
        }

        private void Update()
        {
            if (IsDead) return;

            switch (State)
            {
                case NpcState.SeatedInCar:
                    _visuals.UpdateAnimation(0f, false, false, Time.deltaTime);
                    break;
                case NpcState.DrivingChase:
                    TickPoliceDriving();
                    break;
                case NpcState.Patrol:
                    TickPatrol();
                    break;
                case NpcState.Flee:
                    TickFlee();
                    break;
                case NpcState.FightMelee:
                    TickFightMelee();
                    break;
                case NpcState.FightGun:
                    TickFightGun();
                    break;
            }
        }

        private void TickPoliceDriving()
        {
            var player = PlayerController.Instance;
            if (_ownedCar == null || _ownedCar.HasPlayerDriver || player == null || player.IsWasted)
            {
                if (_ownedCar != null) _ownedCar.SetAIInputs(0f, 0f, true, false);
                return;
            }

            if (WantedSystem.Instance == null || WantedSystem.Instance.WantedStars == 0)
            {
                _ownedCar.SetAIInputs(0f, 0f, true, false);
                return;
            }

            Vector3 targetPos = player.transform.position;
            Vector3 toTarget = targetPos - _ownedCar.transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            // Exit cruiser if close to player on foot (or player stopped)
            if (dist < 13f && (!player.IsInVehicle || player.CurrentVehicle.SpeedKmh < 18f))
            {
                _ownedCar.SetAIInputs(0f, 0f, true, true);
                Vector3 exitPos = _ownedCar.GetSafeExitPosition();
                _ownedCar.EjectNpcDriverByPlayer(targetPos);
                transform.position = exitPos;
                return;
            }

            float angle = Vector3.SignedAngle(_ownedCar.transform.forward, toTarget.normalized, Vector3.up);
            float steer = Mathf.Clamp(angle / 30f, -1f, 1f);
            float throttle = dist > 10f ? 0.88f : 0.3f;
            _ownedCar.SetAIInputs(throttle, steer, false, true);
            _visuals.UpdateAnimation(0f, false, false, Time.deltaTime);
        }

        private void TickPatrol()
        {
            Vector3 toTarget = _patrolTarget - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < 1.2f)
            {
                _patrolWaitTimer += Time.deltaTime;
                _visuals.UpdateAnimation(0f, false, false, Time.deltaTime);
                if (_patrolWaitTimer > 1.8f)
                {
                    _patrolWaitTimer = 0f;
                    PickNextPatrolPoint();
                }
                return;
            }

            MoveTowards(_patrolTarget, walkSpeed, false);
        }

        private void TickFlee()
        {
            var player = PlayerController.Instance;
            if (player == null) return;

            Vector3 away = (transform.position - player.transform.position);
            away.y = 0f;
            if (away.magnitude > 36f)
            {
                State = NpcState.Patrol;
                PickNextPatrolPoint();
                return;
            }

            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            MoveTowards(transform.position + away.normalized * 6f, runSpeed, true);
        }

        private void TickFightMelee()
        {
            var player = PlayerController.Instance;
            if (player == null || player.IsWasted)
            {
                State = NpcState.Patrol;
                return;
            }

            // If player jumped into a car, chase for a bit or flee
            if (player.IsInVehicle && role == CharacterRole.Civilian)
            {
                State = NpcState.Flee;
                return;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (role == CharacterRole.Civilian && dist > 32f)
            {
                State = NpcState.Patrol;
                return;
            }

            if (_actionTimer > 0f) _actionTimer -= Time.deltaTime;

            if (dist > 1.75f)
            {
                MoveTowards(player.transform.position, runSpeed, true);
            }
            else
            {
                FacePoint(player.transform.position);
                _visuals.UpdateAnimation(0f, false, false, Time.deltaTime);
                if (_actionTimer <= 0f)
                {
                    _actionTimer = 0.85f;
                    _visuals.TriggerAttackAnim(_combo++);
                    player.GetComponent<HealthSystem>()?.TakeDamage(meleeDamage, gameObject, toPlayer.normalized);
                }
            }
        }

        private void TickFightGun()
        {
            var player = PlayerController.Instance;
            if (player == null || player.IsWasted || (WantedSystem.Instance != null && WantedSystem.Instance.WantedStars == 0 && role == CharacterRole.Police))
            {
                _visuals.UpdateAnimation(0f, false, false, Time.deltaTime);
                return;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (_actionTimer > 0f) _actionTimer -= Time.deltaTime;

            if (dist > 16f)
            {
                MoveTowards(player.transform.position, runSpeed, true);
            }
            else
            {
                FacePoint(player.transform.position);
                _visuals.UpdateAnimation(0f, false, true, Time.deltaTime);
                if (_actionTimer <= 0f)
                {
                    _actionTimer = 0.95f;
                    Vector3 muzzle = _visuals.MuzzlePoint != null
                        ? _visuals.MuzzlePoint.position
                        : (transform.position + Vector3.up * 1.4f + transform.forward * 0.6f);
                    Vector3 target = player.transform.position + Vector3.up * 1.1f;
                    Vector3 spread = UnityEngine.Random.insideUnitSphere * 0.65f;
                    Vector3 dir = (target + spread - muzzle).normalized;
                    Projectile.Spawn(muzzle, dir, 68f, gunDamage, gameObject, new Color(1f, 0.35f, 0.25f));
                }
            }
        }

        private void MoveTowards(Vector3 target, float speed, bool sprinting)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f)
            {
                _visuals.UpdateAnimation(0f, false, false, Time.deltaTime);
                return;
            }

            dir.Normalize();
            FacePoint(target);

            Vector3 vel = dir * speed;
            vel.y = _rb.linearVelocity.y;
            _rb.linearVelocity = vel;

            _visuals.UpdateAnimation(speed, sprinting, false, Time.deltaTime);
        }

        private void FacePoint(Vector3 point)
        {
            Vector3 dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 10f);
            }
        }

        private void PickNextPatrolPoint()
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * 18f;
            _patrolTarget = _patrolOrigin + new Vector3(offset.x, 0f, offset.y);
        }
    }
}
