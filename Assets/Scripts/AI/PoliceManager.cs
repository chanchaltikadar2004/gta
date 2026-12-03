using System.Collections.Generic;
using UnityEngine;

namespace GtaCity
{
    /// <summary>
    /// Dynamically spawns and manages Police Cruisers & Officers based on Wanted Stars (1..5).
    /// </summary>
    public class PoliceManager : MonoBehaviour
    {
        public static PoliceManager Instance { get; private set; }

        private readonly List<CarController> _policeCars = new List<CarController>();
        private readonly List<NpcAI> _policeOfficers = new List<NpcAI>();
        private float _spawnTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public bool IsAnyPoliceSeeingPlayer()
        {
            for (int i = 0; i < _policeOfficers.Count; i++)
            {
                var cop = _policeOfficers[i];
                if (cop != null && !cop.IsDead && cop.CanSeePlayer(44f))
                    return true;
            }
            return false;
        }

        private void Update()
        {
            CleanupLists();

            var wanted = WantedSystem.Instance;
            var player = PlayerController.Instance;
            if (wanted == null || player == null || player.IsWasted) return;

            int stars = wanted.WantedStars;
            if (stars == 0)
            {
                DespawnDistantPolice();
                return;
            }

            int desiredCruisers = Mathf.Clamp(stars, 1, 4);
            _spawnTimer -= Time.deltaTime;
            if (_policeCars.Count < desiredCruisers && _spawnTimer <= 0f)
            {
                _spawnTimer = 4.5f;
                SpawnPoliceUnit(player.transform.position);
            }
        }

        private void SpawnPoliceUnit(Vector3 playerPos)
        {
            // Pick a road offset 45-65m away from player
            Vector2 dir2 = Random.insideUnitCircle.normalized;
            if (dir2.sqrMagnitude < 0.01f) dir2 = Vector2.right;
            Vector3 spawnPos = new Vector3(
                Mathf.Clamp(playerPos.x + dir2.x * 52f, -105f, 105f),
                0.2f,
                Mathf.Clamp(playerPos.z + dir2.y * 52f, -105f, 105f));

            // Snap to nearest road axis (every 60m: -60, 0, 60)
            spawnPos.x = SnapToNearestRoadOrKeep(spawnPos.x, spawnPos.z, out float snappedZ);
            spawnPos.z = snappedZ;

            // Avoid spawning right inside something
            if (Physics.CheckSphere(spawnPos + Vector3.up * 1.2f, 2.2f, ~0, QueryTriggerInteraction.Ignore))
                return;

            var carGo = new GameObject("PoliceCruiser");
            carGo.transform.position = spawnPos;
            Vector3 look = (playerPos - spawnPos);
            look.y = 0f;
            if (look.sqrMagnitude > 0.1f)
                carGo.transform.rotation = Quaternion.LookRotation(look.normalized);

            var car = carGo.AddComponent<CarController>();
            car.Initialize(CarType.Police, new Color(0.08f, 0.10f, 0.14f), "Police Cruiser");

            var copGo = new GameObject("PoliceOfficer");
            copGo.transform.position = spawnPos;
            var cop = copGo.AddComponent<NpcAI>();
            cop.Initialize(CharacterRole.Police, new Color(0.12f, 0.22f, 0.45f), new Color(0.09f, 0.12f, 0.20f), 90f);
            car.SetNpcDriver(cop);

            _policeCars.Add(car);
            _policeOfficers.Add(cop);
        }

        private static float SnapToNearestRoadOrKeep(float x, float z, out float outZ)
        {
            float[] roads = { -60f, 0f, 60f };
            float bestX = roads[0];
            float minDx = Mathf.Abs(x - roads[0]);
            for (int i = 1; i < roads.Length; i++)
            {
                float d = Mathf.Abs(x - roads[i]);
                if (d < minDx) { minDx = d; bestX = roads[i]; }
            }

            float bestZ = roads[0];
            float minDz = Mathf.Abs(z - roads[0]);
            for (int i = 1; i < roads.Length; i++)
            {
                float d = Mathf.Abs(z - roads[i]);
                if (d < minDz) { minDz = d; bestZ = roads[i]; }
            }

            if (minDx < minDz)
            {
                outZ = z;
                return bestX;
            }
            outZ = bestZ;
            return x;
        }

        private void DespawnDistantPolice()
        {
            var player = PlayerController.Instance;
            if (player == null) return;

            for (int i = _policeCars.Count - 1; i >= 0; i--)
            {
                var car = _policeCars[i];
                if (car != null && !car.HasPlayerDriver && Vector3.Distance(car.transform.position, player.transform.position) > 55f)
                {
                    if (car.NpcDriver != null) Destroy(car.NpcDriver.gameObject);
                    Destroy(car.gameObject);
                    _policeCars.RemoveAt(i);
                }
            }

            for (int i = _policeOfficers.Count - 1; i >= 0; i--)
            {
                var cop = _policeOfficers[i];
                if (cop != null && Vector3.Distance(cop.transform.position, player.transform.position) > 55f)
                {
                    Destroy(cop.gameObject);
                    _policeOfficers.RemoveAt(i);
                }
            }
        }

        private void CleanupLists()
        {
            _policeCars.RemoveAll(c => c == null);
            _policeOfficers.RemoveAll(n => n == null || n.IsDead);
        }
    }
}
