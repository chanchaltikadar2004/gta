using System.Collections.Generic;
using UnityEngine;

namespace GtaCity
{
    public enum CarType
    {
        Sedan,
        Sports,
        Taxi,
        Police
    }

    /// <summary>
    /// Arcade-realistic Rigidbody Car Controller supporting Player driving, NPC AI driving,
    /// visible drivers, carjacking (snatching car from NPC), and flashing Police sirens.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(BoxCollider))]
    public class CarController : MonoBehaviour
    {
        public static readonly List<CarController> AllCars = new List<CarController>();

        [Header("Car Config")]
        [SerializeField] private CarType carType = CarType.Sedan;
        [SerializeField] private string vehicleName = "Street Sedan";
        [SerializeField] private float maxForwardSpeed = 30f;
        [SerializeField] private float maxReverseSpeed = 12f;
        [SerializeField] private float acceleration = 22f;
        [SerializeField] private float brakeDeceleration = 34f;
        [SerializeField] private float turnSpeed = 95f;

        private Rigidbody _rb;
        private BoxCollider _box;
        private Transform[] _wheels = new Transform[4]; // FL, FR, RL, RR
        private Renderer _brakeLightsRenderer;
        private Material _brakeOffMat;
        private Material _brakeOnMat;
        private Material _sirenRedMat;
        private Material _sirenBlueMat;

        private float _steerAngle;
        private float _wheelSpin;
        private bool _sirenActive;
        private float _sirenTimer;

        public CarType Type => carType;
        public string VehicleName => vehicleName;
        public bool IsDestroyed { get; private set; }
        public Transform DriverSeat { get; private set; }
        public PlayerController PlayerDriver { get; private set; }
        public NpcAI NpcDriver { get; private set; }
        public bool HasPlayerDriver => PlayerDriver != null;
        public bool HasNpcDriver => NpcDriver != null;
        public bool IsMissionTarget { get; set; }

        public float SpeedMps => _rb != null ? Vector3.Dot(_rb.linearVelocity, transform.forward) : 0f;
        public float SpeedKmh => Mathf.Abs(SpeedMps) * 3.6f;

        // Inputs set either by Player or by Traffic/Police AI
        private float _throttleInput;
        private float _steerInput;
        private bool _brakeInput;

        private void OnEnable()
        {
            if (!AllCars.Contains(this))
                AllCars.Add(this);
        }

        private void OnDisable()
        {
            AllCars.Remove(this);
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _box = GetComponent<BoxCollider>();

            _rb.mass = 1350f;
            _rb.linearDamping = 0.65f;
            _rb.angularDamping = 3.5f;
            _rb.centerOfMass = new Vector3(0f, -0.35f, 0f);
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            _box.size = new Vector3(2.0f, 1.25f, 4.35f);
            _box.center = new Vector3(0f, 0.72f, 0f);
        }

        public void Initialize(CarType type, Color bodyColor, string displayName)
        {
            carType = type;
            vehicleName = displayName;
            if (type == CarType.Sports)
            {
                maxForwardSpeed = 38f;
                acceleration = 28f;
                turnSpeed = 108f;
            }
            else if (type == CarType.Police)
            {
                maxForwardSpeed = 35f;
                acceleration = 26f;
                turnSpeed = 102f;
            }
            else if (type == CarType.Taxi)
            {
                bodyColor = new Color(0.95f, 0.76f, 0.12f);
            }

            BuildVisualModel(bodyColor);
        }

        private void BuildVisualModel(Color bodyColor)
        {
            Transform existing = transform.Find("CarModel");
            if (existing != null) Destroy(existing.gameObject);

            Transform model = new GameObject("CarModel").transform;
            model.SetParent(transform, false);

            var bodyMat = GameUtils.CreateLitMaterial(bodyColor, 0.75f, 0.2f);
            var cabinMat = GameUtils.CreateLitMaterial(
                carType == CarType.Police ? Color.white : bodyColor * 0.92f,
                0.7f, 0.15f);
            var glassMat = GameUtils.CreateLitMaterial(new Color(0.12f, 0.18f, 0.25f), 0.92f, 0.1f);
            var tireMat = GameUtils.CreateLitMaterial(new Color(0.08f, 0.08f, 0.09f), 0.2f);
            var rimMat = GameUtils.CreateLitMaterial(new Color(0.75f, 0.78f, 0.82f), 0.8f, 0.85f);
            var bumperMat = GameUtils.CreateLitMaterial(new Color(0.14f, 0.14f, 0.16f), 0.4f);
            var headlightMat = GameUtils.CreateEmissiveMaterial(new Color(1f, 0.96f, 0.8f), new Color(1f, 0.95f, 0.75f), 1.6f);

            _brakeOffMat = GameUtils.CreateLitMaterial(new Color(0.45f, 0.05f, 0.05f), 0.4f);
            _brakeOnMat = GameUtils.CreateEmissiveMaterial(new Color(1f, 0.15f, 0.1f), new Color(1f, 0.1f, 0.05f), 2.8f);

            float chassisHeight = carType == CarType.Sports ? 0.56f : 0.65f;
            GameUtils.CreatePart("Chassis", PrimitiveType.Cube, model, new Vector3(0f, 0.55f, 0f), new Vector3(1.96f, chassisHeight, 4.30f), bodyMat);

            float cabinHeight = carType == CarType.Sports ? 0.48f : 0.60f;
            float cabinY = carType == CarType.Sports ? 0.98f : 1.10f;
            GameUtils.CreatePart("Cabin", PrimitiveType.Cube, model, new Vector3(0f, cabinY, -0.15f), new Vector3(1.72f, cabinHeight, 2.15f), cabinMat);
            GameUtils.CreatePart("Windshield", PrimitiveType.Cube, model, new Vector3(0f, cabinY, -0.15f), new Vector3(1.75f, cabinHeight * 0.72f, 1.95f), glassMat);

            // Bumpers
            GameUtils.CreatePart("FrontBumper", PrimitiveType.Cube, model, new Vector3(0f, 0.34f, 2.16f), new Vector3(1.98f, 0.22f, 0.16f), bumperMat);
            GameUtils.CreatePart("RearBumper", PrimitiveType.Cube, model, new Vector3(0f, 0.34f, -2.16f), new Vector3(1.98f, 0.22f, 0.16f), bumperMat);

            // Lights
            GameUtils.CreatePart("HeadlightL", PrimitiveType.Cube, model, new Vector3(-0.68f, 0.58f, 2.16f), new Vector3(0.32f, 0.14f, 0.06f), headlightMat);
            GameUtils.CreatePart("HeadlightR", PrimitiveType.Cube, model, new Vector3(0.68f, 0.58f, 2.16f), new Vector3(0.32f, 0.14f, 0.06f), headlightMat);

            var brakeBar = GameUtils.CreatePart("BrakeLights", PrimitiveType.Cube, model, new Vector3(0f, 0.60f, -2.16f), new Vector3(1.55f, 0.13f, 0.06f), _brakeOffMat);
            _brakeLightsRenderer = brakeBar.GetComponent<Renderer>();

            // Role-specific roof props
            if (carType == CarType.Taxi)
            {
                var taxiSignMat = GameUtils.CreateEmissiveMaterial(new Color(1f, 0.85f, 0.2f), new Color(1f, 0.8f, 0.1f), 1.4f);
                GameUtils.CreatePart("TaxiSign", PrimitiveType.Cube, model, new Vector3(0f, 1.48f, -0.1f), new Vector3(0.55f, 0.16f, 0.25f), taxiSignMat);
            }
            else if (carType == CarType.Police)
            {
                GameUtils.CreatePart("PoliceDoorStripe", PrimitiveType.Cube, model, new Vector3(0f, 0.56f, 0f), new Vector3(1.98f, 0.32f, 1.65f), cabinMat);
                _sirenRedMat = GameUtils.CreateLitMaterial(new Color(0.8f, 0.05f, 0.05f), 0.6f);
                _sirenBlueMat = GameUtils.CreateLitMaterial(new Color(0.05f, 0.2f, 0.9f), 0.6f);
                GameUtils.CreatePart("SirenRed", PrimitiveType.Cube, model, new Vector3(-0.32f, 1.47f, -0.1f), new Vector3(0.50f, 0.14f, 0.24f), _sirenRedMat);
                GameUtils.CreatePart("SirenBlue", PrimitiveType.Cube, model, new Vector3(0.32f, 1.47f, -0.1f), new Vector3(0.50f, 0.14f, 0.24f), _sirenBlueMat);
            }
            else if (carType == CarType.Sports)
            {
                GameUtils.CreatePart("Spoiler", PrimitiveType.Cube, model, new Vector3(0f, 1.02f, -1.92f), new Vector3(1.86f, 0.08f, 0.34f), bumperMat);
            }

            // Seat Anchor
            var seatGo = new GameObject("DriverSeat");
            seatGo.transform.SetParent(transform, false);
            seatGo.transform.localPosition = new Vector3(-0.42f, 0.48f, 0.12f);
            DriverSeat = seatGo.transform;

            // 4 Wheels
            Vector3[] wheelOffsets =
            {
                new Vector3(-0.96f, 0.36f,  1.35f),
                new Vector3( 0.96f, 0.36f,  1.35f),
                new Vector3(-0.96f, 0.36f, -1.35f),
                new Vector3( 0.96f, 0.36f, -1.35f)
            };

            for (int i = 0; i < 4; i++)
            {
                Transform pivot = new GameObject($"WheelPivot_{i}").transform;
                pivot.SetParent(model, false);
                pivot.localPosition = wheelOffsets[i];

                var tire = GameUtils.CreatePart($"Tire_{i}", PrimitiveType.Cylinder, pivot, Vector3.zero, new Vector3(0.70f, 0.16f, 0.70f), tireMat);
                tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                var rim = GameUtils.CreatePart($"Rim_{i}", PrimitiveType.Cylinder, pivot, Vector3.zero, new Vector3(0.42f, 0.175f, 0.42f), rimMat);
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                _wheels[i] = pivot;
            }
        }

        public void SetAIInputs(float throttle, float steer, bool brake, bool siren)
        {
            _throttleInput = Mathf.Clamp(throttle, -1f, 1f);
            _steerInput = Mathf.Clamp(steer, -1f, 1f);
            _brakeInput = brake;
            _sirenActive = siren;
        }

        public void SetPlayerDriver(PlayerController player)
        {
            PlayerDriver = player;
            var ai = GetComponent<CarTrafficAI>();
            if (ai != null) ai.enabled = false;
            _sirenActive = (carType == CarType.Police);
        }

        public void ClearPlayerDriver()
        {
            PlayerDriver = null;
            _throttleInput = 0f;
            _steerInput = 0f;
            _brakeInput = true;
            _sirenActive = false;
        }

        public void SetNpcDriver(NpcAI npc)
        {
            NpcDriver = npc;
            if (npc != null)
            {
                npc.SetAsCarDriver(this);
            }
        }

        public void EjectNpcDriverByPlayer(Vector3 playerPos)
        {
            if (NpcDriver == null) return;

            var npc = NpcDriver;
            NpcDriver = null;
            var ai = GetComponent<CarTrafficAI>();
            if (ai != null) ai.enabled = false;

            _rb.linearVelocity *= 0.2f;
            Vector3 ejectPos = GetSafeExitPosition();
            npc.EjectFromCar(ejectPos, playerPos);
        }

        public Vector3 GetSafeExitPosition()
        {
            Vector3 left = transform.position - transform.right * 2.15f + Vector3.up * 0.2f;
            if (!Physics.CheckSphere(left + Vector3.up * 0.8f, 0.45f, ~0, QueryTriggerInteraction.Ignore))
                return left;

            Vector3 right = transform.position + transform.right * 2.15f + Vector3.up * 0.2f;
            return right;
        }

        private void Update()
        {
            if (HasPlayerDriver && GameInput.Instance != null)
            {
                var input = GameInput.Instance;
                _throttleInput = input.MoveInput.y;
                _steerInput = input.MoveInput.x;
                _brakeInput = input.BrakeHeld;
            }
            else if (!HasNpcDriver)
            {
                _throttleInput = 0f;
                _steerInput = 0f;
                _brakeInput = false;
            }

            UpdateWheelVisuals();
            UpdateLightsAndSiren();
        }

        private void FixedUpdate()
        {
            bool grounded = Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, 1.25f);
            if (!grounded) return;

            float forwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);

            if (_brakeInput)
            {
                float decel = brakeDeceleration * Time.fixedDeltaTime;
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, decel);
            }
            else if (Mathf.Abs(_throttleInput) > 0.05f)
            {
                float targetMax = _throttleInput > 0f ? maxForwardSpeed : -maxReverseSpeed;
                float accelRate = acceleration;
                // Braking hard when pressing reverse while moving forward
                if ((_throttleInput > 0f && forwardSpeed < -1f) || (_throttleInput < 0f && forwardSpeed > 1f))
                    accelRate = brakeDeceleration * 1.2f;

                forwardSpeed = Mathf.MoveTowards(forwardSpeed, targetMax * Mathf.Abs(_throttleInput), accelRate * Time.fixedDeltaTime);
            }
            else
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, 6.5f * Time.fixedDeltaTime);
            }

            Vector3 lateralVel = Vector3.Dot(_rb.linearVelocity, transform.right) * transform.right;
            float lateralGrip = _brakeInput ? 0.92f : 0.72f;
            Vector3 nextVel = transform.forward * forwardSpeed + lateralVel * lateralGrip;
            nextVel.y = _rb.linearVelocity.y;
            _rb.linearVelocity = nextVel;

            // Speed-sensitive steering
            float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 4.5f);
            float reverseSign = forwardSpeed >= -0.2f ? 1f : -1f;
            float yawStep = _steerInput * turnSpeed * speedFactor * reverseSign * Time.fixedDeltaTime;
            if (Mathf.Abs(yawStep) > 0.001f)
            {
                _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, yawStep, 0f));
            }
        }

        private void UpdateWheelVisuals()
        {
            _steerAngle = Mathf.Lerp(_steerAngle, _steerInput * 28f, Time.deltaTime * 10f);
            _wheelSpin += SpeedMps * 120f * Time.deltaTime;

            for (int i = 0; i < _wheels.Length; i++)
            {
                if (_wheels[i] == null) continue;
                float steer = (i < 2) ? _steerAngle : 0f;
                _wheels[i].localRotation = Quaternion.Euler(_wheelSpin, steer, 0f);
            }
        }

        private void UpdateLightsAndSiren()
        {
            if (_brakeLightsRenderer != null)
            {
                bool braking = _brakeInput || (_throttleInput < -0.1f && SpeedMps > 0.5f);
                _brakeLightsRenderer.sharedMaterial = braking ? _brakeOnMat : _brakeOffMat;
            }

            if (carType == CarType.Police && _sirenRedMat != null && _sirenBlueMat != null)
            {
                if (_sirenActive)
                {
                    _sirenTimer += Time.deltaTime * 10f;
                    bool redPhase = Mathf.Sin(_sirenTimer) > 0f;
                    SetSirenEmission(_sirenRedMat, new Color(1f, 0.08f, 0.05f), redPhase ? 3.5f : 0.1f);
                    SetSirenEmission(_sirenBlueMat, new Color(0.1f, 0.35f, 1f), redPhase ? 0.1f : 3.5f);
                }
                else
                {
                    SetSirenEmission(_sirenRedMat, Color.black, 0f);
                    SetSirenEmission(_sirenBlueMat, Color.black, 0f);
                }
            }
        }

        private static void SetSirenEmission(Material mat, Color color, float intensity)
        {
            if (intensity > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * intensity);
            }
            else
            {
                mat.SetColor("_EmissionColor", Color.black);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impactSpeed = SpeedKmh;
            if (impactSpeed < 16f) return;

            var npc = collision.collider.GetComponentInParent<NpcAI>();
            if (npc != null)
            {
                var hp = npc.GetComponent<HealthSystem>();
                if (hp != null && !hp.IsDead)
                {
                    float dmg = Mathf.Clamp(impactSpeed * 2.2f, 25f, 120f);
                    GameObject attacker = HasPlayerDriver ? PlayerDriver.gameObject : gameObject;
                    hp.TakeDamage(dmg, attacker, transform.forward);

                    if (HasPlayerDriver)
                    {
                        WantedSystem.Instance?.ReportCrime(22f, 1);
                        PlayerDriver.GetComponent<ThirdPersonCamera>();
                        if (Camera.main != null)
                            Camera.main.GetComponent<ThirdPersonCamera>()?.AddShake(0.22f);
                    }
                }
            }
        }
    }
}
