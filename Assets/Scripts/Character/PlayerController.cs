using System;
using UnityEngine;

namespace GtaCity
{
    /// <summary>
    /// GTA-style Third-Person Player Controller:
    /// - Smooth camera-relative movement, sprint, jump
    /// - Entering/exiting parked cars & carjacking NPC drivers
    /// - Cash tracking, Wasted/Hospital respawn
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(HealthSystem))]
    [RequireComponent(typeof(HumanoidVisuals))]
    [RequireComponent(typeof(CombatSystem))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5.5f;
        [SerializeField] private float sprintSpeed = 9.5f;
        [SerializeField] private float rotationSpeed = 14f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -22f;

        [Header("Vehicle Interaction")]
        [SerializeField] private float vehicleInteractRange = 4.2f;

        private CharacterController _cc;
        private HealthSystem _health;
        private HumanoidVisuals _visuals;
        private CombatSystem _combat;
        private ThirdPersonCamera _cam;

        private Vector3 _velocity;
        private float _respawnTimer;
        private Vector3 _hospitalSpawn = new Vector3(0f, 0.5f, -15f);

        public CarController CurrentVehicle { get; private set; }
        public CarController NearestInteractableVehicle { get; private set; }
        public bool IsInVehicle => CurrentVehicle != null;
        public bool IsWasted => _health != null && _health.IsDead;
        public int Cash { get; private set; } = 500;
        public string ContextPrompt { get; private set; }

        public event Action<int> OnCashChanged;
        public event Action<bool> OnWastedStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _cc = GetComponent<CharacterController>();
            _health = GetComponent<HealthSystem>();
            _visuals = GetComponent<HumanoidVisuals>();
            _combat = GetComponent<CombatSystem>();

            _cc.height = 1.8f;
            _cc.radius = 0.35f;
            _cc.center = new Vector3(0f, 0.9f, 0f);
        }

        private void Start()
        {
            _visuals.BuildRig(CharacterRole.Player, new Color(0.16f, 0.45f, 0.78f), new Color(0.15f, 0.18f, 0.24f));
            _health.Configure(100f, false);
            _health.OnDamaged += HandleDamaged;
            _health.OnDied += HandleDied;

            _cam = Camera.main != null ? Camera.main.GetComponent<ThirdPersonCamera>() : null;
            _hospitalSpawn = transform.position;
        }

        public void SetHospitalSpawn(Vector3 pos)
        {
            _hospitalSpawn = pos;
        }

        public void AddCash(int amount)
        {
            Cash = Mathf.Max(0, Cash + amount);
            OnCashChanged?.Invoke(Cash);
        }

        private void HandleDamaged(float amount, GameObject attacker, Vector3 dir)
        {
            _visuals.TriggerHitFlash();
            _cam?.AddShake(0.16f);
        }

        private void HandleDied(GameObject attacker)
        {
            if (IsInVehicle)
                ExitCurrentVehicle(true);

            _visuals.SetDead(true);
            _respawnTimer = 3.5f;
            OnWastedStateChanged?.Invoke(true);
        }

        private void Update()
        {
            if (_cam == null && Camera.main != null)
                _cam = Camera.main.GetComponent<ThirdPersonCamera>();

            if (IsWasted)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                    RespawnAtHospital();
                return;
            }

            if (IsInVehicle)
            {
                UpdateInVehicle();
                return;
            }

            UpdateNearbyVehiclePrompt();

            var input = GameInput.Instance;
            if (input != null && input.InteractPressed)
            {
                if (NearestInteractableVehicle != null)
                {
                    EnterOrCarjackVehicle(NearestInteractableVehicle);
                    return;
                }
            }

            UpdateOnFootMovement();
            Transform camTr = _cam != null ? _cam.transform : (Camera.main != null ? Camera.main.transform : null);
            _combat.TickPlayerCombat(camTr);
        }

        private void UpdateOnFootMovement()
        {
            var input = GameInput.Instance;
            Vector2 move = input != null ? input.MoveInput : Vector2.zero;
            bool sprint = input != null && input.SprintHeld && !_combat.IsAiming;

            Transform camTr = _cam != null ? _cam.transform : (Camera.main != null ? Camera.main.transform : transform);
            Vector3 camFwd = Vector3.ProjectOnPlane(camTr.forward, Vector3.up).normalized;
            Vector3 camRight = Vector3.ProjectOnPlane(camTr.right, Vector3.up).normalized;
            if (camFwd.sqrMagnitude < 0.001f) camFwd = Vector3.forward;
            if (camRight.sqrMagnitude < 0.001f) camRight = Vector3.right;

            Vector3 desiredDir = camFwd * move.y + camRight * move.x;
            float speed = sprint ? sprintSpeed : walkSpeed;
            if (_combat.IsAiming) speed *= 0.72f;

            Vector3 horizontal = desiredDir * speed;

            if (_cc.isGrounded && _velocity.y < 0f)
                _velocity.y = -2f;

            if (_cc.isGrounded && input != null && input.JumpPressed)
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

            _velocity.y += gravity * Time.deltaTime;

            _cc.Move((horizontal + _velocity) * Time.deltaTime);

            if (_combat.IsAiming)
            {
                Quaternion targetRot = Quaternion.LookRotation(camFwd, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed * 1.4f);
            }
            else if (desiredDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed);
            }

            _visuals.UpdateAnimation(horizontal.magnitude, sprint && horizontal.magnitude > 0.5f, _combat.IsAiming, Time.deltaTime);
        }

        private void UpdateNearbyVehiclePrompt()
        {
            NearestInteractableVehicle = null;
            ContextPrompt = string.Empty;

            float bestDist = vehicleInteractRange;
            var cars = CarController.AllCars;
            for (int i = 0; i < cars.Count; i++)
            {
                var car = cars[i];
                if (car == null || car.IsDestroyed) continue;
                float d = Vector3.Distance(transform.position, car.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    NearestInteractableVehicle = car;
                }
            }

            if (NearestInteractableVehicle != null)
            {
                if (NearestInteractableVehicle.HasNpcDriver)
                    ContextPrompt = "[F] Car Chhino (Snatch Car from Driver)";
                else
                    ContextPrompt = $"[F] Enter {NearestInteractableVehicle.VehicleName}";
            }
            else if (MissionManager.Instance != null && MissionManager.Instance.IsNearMissionStart(transform.position, out string missionPrompt))
            {
                ContextPrompt = missionPrompt;
            }
        }

        private void EnterOrCarjackVehicle(CarController car)
        {
            if (car == null) return;

            bool wasOccupiedByNpc = car.HasNpcDriver;
            if (wasOccupiedByNpc)
            {
                car.EjectNpcDriverByPlayer(transform.position);
                WantedSystem.Instance?.ReportCrime(18f, 1);
                GameHUD.Instance?.ShowToast("CAR CHHINI! (+1 Wanted Star)", new Color(1f, 0.72f, 0.2f));
            }

            CurrentVehicle = car;
            car.SetPlayerDriver(this);

            _cc.enabled = false;
            _visuals.SetPistolVisible(false);
            _visuals.SetVisible(false);
            transform.SetParent(car.DriverSeat != null ? car.DriverSeat : car.transform);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            ContextPrompt = "[F] Exit Car";
        }

        private void UpdateInVehicle()
        {
            ContextPrompt = "[F] Exit Car";
            var input = GameInput.Instance;
            if (input != null && input.InteractPressed)
            {
                ExitCurrentVehicle(false);
            }
        }

        public void ExitCurrentVehicle(bool forced)
        {
            if (CurrentVehicle == null) return;

            var car = CurrentVehicle;
            Vector3 exitPos = car.GetSafeExitPosition();
            car.ClearPlayerDriver();
            CurrentVehicle = null;

            transform.SetParent(null);
            transform.position = exitPos;
            transform.rotation = Quaternion.Euler(0f, car.transform.eulerAngles.y, 0f);
            _velocity = Vector3.zero;

            _visuals.SetVisible(true);
            _visuals.SetSeated(false);
            _combat.RefreshWeaponVisual();
            _cc.enabled = true;
        }

        public void RespawnAtHospital()
        {
            _health.ResetHealth();
            _visuals.SetDead(false);

            _cc.enabled = false;
            transform.position = _hospitalSpawn;
            transform.rotation = Quaternion.identity;
            _velocity = Vector3.zero;
            _cc.enabled = true;

            Cash = Mathf.Max(0, Cash - 100);
            OnCashChanged?.Invoke(Cash);
            WantedSystem.Instance?.ClearWanted();
            OnWastedStateChanged?.Invoke(false);
            GameHUD.Instance?.ShowToast("Hospital Respawn (-$100)", Color.white);
        }
    }
}
