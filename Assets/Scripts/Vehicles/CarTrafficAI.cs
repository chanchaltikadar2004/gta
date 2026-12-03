using System.Collections.Generic;
using UnityEngine;

namespace GtaCity
{
    /// <summary>
    /// Simple lane-following traffic AI for civilian cars cruising around city blocks.
    /// Automatically disables when carjacked by the player.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class CarTrafficAI : MonoBehaviour
    {
        private CarController _car;
        private List<Vector3> _route = new List<Vector3>();
        private int _waypointIndex;
        private float _stuckTimer;
        private Vector3 _lastCheckPos;

        private void Awake()
        {
            _car = GetComponent<CarController>();
        }

        public void SetRoute(List<Vector3> waypoints, int startIndex = 0)
        {
            _route = waypoints ?? new List<Vector3>();
            _waypointIndex = Mathf.Clamp(startIndex, 0, Mathf.Max(0, _route.Count - 1));
            _lastCheckPos = transform.position;
        }

        private void Update()
        {
            if (_car.HasPlayerDriver || !_car.HasNpcDriver || _route == null || _route.Count == 0)
            {
                _car.SetAIInputs(0f, 0f, true, false);
                return;
            }

            Vector3 target = _route[_waypointIndex];
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude < 5.5f)
            {
                _waypointIndex = (_waypointIndex + 1) % _route.Count;
                target = _route[_waypointIndex];
                toTarget = target - transform.position;
                toTarget.y = 0f;
            }

            // Obstacle check ahead (cars, player, pedestrians)
            bool obstacleAhead = false;
            Vector3 rayOrigin = transform.position + Vector3.up * 0.85f + transform.forward * 2.3f;
            if (Physics.SphereCast(rayOrigin, 0.9f, transform.forward, out RaycastHit hit, 7.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<CarController>() != _car)
                {
                    obstacleAhead = true;
                }
            }

            float angle = Vector3.SignedAngle(transform.forward, toTarget.normalized, Vector3.up);
            float steer = Mathf.Clamp(angle / 35f, -1f, 1f);

            float throttle = obstacleAhead ? 0f : (_car.SpeedKmh > 38f ? 0.15f : 0.55f);
            bool brake = obstacleAhead;

            // Unstuck check
            _stuckTimer += Time.deltaTime;
            if (_stuckTimer > 3f)
            {
                if (!obstacleAhead && Vector3.Distance(transform.position, _lastCheckPos) < 0.7f)
                {
                    _waypointIndex = (_waypointIndex + 1) % _route.Count;
                }
                _lastCheckPos = transform.position;
                _stuckTimer = 0f;
            }

            _car.SetAIInputs(throttle, steer, brake, false);
        }
    }
}
