using UnityEngine;

namespace GtaCity
{
    /// <summary>
    /// GTA-style Third-Person Orbit Camera supporting both on-foot exploration/aiming and vehicle driving.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Follow Settings")]
        [SerializeField] private float footDistance = 4.6f;
        [SerializeField] private float aimDistance = 2.6f;
        [SerializeField] private float carDistance = 7.4f;
        [SerializeField] private float footHeight = 1.75f;
        [SerializeField] private float carHeight = 2.6f;
        [SerializeField] private float mouseSensitivity = 2.4f;
        [SerializeField] private float followSmooth = 12f;

        private float _yaw;
        private float _pitch = 16f;
        private float _currentDist = 4.6f;
        private float _shakeTimer;
        private float _shakeIntensity;
        private Transform _target;

        private void Start()
        {
            _target = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
            if (_target != null)
                _yaw = _target.eulerAngles.y;
        }

        public void SetTarget(Transform target)
        {
            _target = target;
            if (_target != null)
                _yaw = _target.eulerAngles.y;
        }

        public void AddShake(float intensity, float duration = 0.14f)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (_target == null && PlayerController.Instance != null)
                _target = PlayerController.Instance.transform;
            if (_target == null) return;

            var input = GameInput.Instance;
            if (input != null)
            {
                _yaw += input.LookInput.x * mouseSensitivity;
                _pitch -= input.LookInput.y * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch, -22f, 68f);
            }

            var player = PlayerController.Instance;
            bool inCar = player != null && player.IsInVehicle;
            bool aiming = !inCar && player != null && player.GetComponent<CombatSystem>() != null && player.GetComponent<CombatSystem>().IsAiming;

            Transform focusTransform = inCar ? player.CurrentVehicle.transform : _target;

            // Gentle auto-align behind car when driving forward and not moving mouse
            if (inCar && (input == null || input.LookInput.sqrMagnitude < 0.01f))
            {
                float speed = player.CurrentVehicle.SpeedKmh;
                if (speed > 12f)
                {
                    float carYaw = focusTransform.eulerAngles.y;
                    _yaw = Mathf.LerpAngle(_yaw, carYaw, Time.deltaTime * 1.6f);
                }
            }

            float targetDist = inCar ? carDistance : (aiming ? aimDistance : footDistance);
            float height = inCar ? carHeight : footHeight;
            Vector3 sideOffset = aiming ? (transform.right * 0.65f) : Vector3.zero;

            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = focusTransform.position + Vector3.up * height + sideOffset;
            Vector3 desiredPos = pivot - (rot * Vector3.forward) * targetDist;

            // Raycast to prevent camera clipping inside buildings
            Vector3 dir = desiredPos - pivot;
            float dist = dir.magnitude;
            if (dist > 0.1f && Physics.Raycast(pivot, dir.normalized, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<PlayerController>() == null &&
                    (!inCar || hit.collider.GetComponentInParent<CarController>() != player.CurrentVehicle))
                {
                    targetDist = Mathf.Max(0.8f, hit.distance - 0.3f);
                }
            }

            _currentDist = Mathf.Lerp(_currentDist, targetDist, Time.deltaTime * followSmooth);
            Vector3 finalPos = pivot - (rot * Vector3.forward) * _currentDist;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                finalPos += Random.insideUnitSphere * _shakeIntensity;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.position = finalPos;
            transform.LookAt(pivot + (aiming ? (rot * Vector3.forward) * 4f : Vector3.zero));
        }
    }
}
