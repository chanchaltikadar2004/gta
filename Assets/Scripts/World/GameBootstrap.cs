using System.Collections.Generic;
using UnityEngine;

namespace GtaCity
{
    /// <summary>
    /// Bootstraps the playable GTA world on scene load: ensures city geometry,
    /// player, camera, managers, HUD, parked cars, AI traffic cars (carjackable), and pedestrians exist.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsureBootstrap()
        {
            if (FindAnyObjectByType<GameBootstrap>() == null)
            {
                var go = new GameObject("GameManager");
                go.AddComponent<GameBootstrap>();
            }
        }

        private void Awake()
        {
            InitializeWorld();
        }

        public void InitializeWorld()
        {
            if (_initialized) return;
            _initialized = true;

            if (GameObject.Find("CityWorld") == null)
                CityWorldGenerator.BuildStaticCity();

            EnsureComponent<GameInput>(gameObject);
            EnsureComponent<WantedSystem>(gameObject);
            EnsureComponent<PoliceManager>(gameObject);
            EnsureComponent<MissionManager>(gameObject);
            EnsureComponent<GameHUD>(gameObject);

            // Spawn Player
            if (PlayerController.Instance == null)
            {
                var playerGo = new GameObject("Player");
                playerGo.transform.position = new Vector3(-4f, 0.2f, -6f);
                var player = playerGo.AddComponent<PlayerController>();
                player.SetHospitalSpawn(new Vector3(-4f, 0.2f, -6f));
            }

            // Configure Main Camera
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            var tpc = EnsureComponent<ThirdPersonCamera>(mainCam.gameObject);
            tpc.SetTarget(PlayerController.Instance.transform);

            SpawnParkedCars();
            SpawnTrafficCarsWithDrivers();
            SpawnPedestrians();
            SpawnPickups();
        }

        private static void SpawnParkedCars()
        {
            (Vector3 pos, float yaw, CarType type, Color col, string name)[] parked =
            {
                (new Vector3( 5.5f, 0.2f, -10f),   0f, CarType.Sports, new Color(0.92f, 0.20f, 0.16f), "Banshee GT"),
                (new Vector3(-8.5f, 0.2f,  12f), 180f, CarType.Sedan,  new Color(0.22f, 0.48f, 0.85f), "Kuruma Sedan"),
                (new Vector3( 52f,  0.2f,  -4f),  90f, CarType.Taxi,   new Color(0.95f, 0.76f, 0.12f), "City Taxi"),
                (new Vector3(-52f,  0.2f, -12f), -90f, CarType.Sports, new Color(0.15f, 0.78f, 0.45f), "Viper Coupe")
            };

            for (int i = 0; i < parked.Length; i++)
            {
                var p = parked[i];
                var go = new GameObject($"ParkedCar_{i}_{p.name}");
                go.transform.position = p.pos;
                go.transform.rotation = Quaternion.Euler(0f, p.yaw, 0f);
                var car = go.AddComponent<CarController>();
                car.Initialize(p.type, p.col, p.name);
            }
        }

        private static void SpawnTrafficCarsWithDrivers()
        {
            List<Vector3> outer = CityWorldGenerator.GetOuterLoopRoute();
            List<Vector3> inner = CityWorldGenerator.GetInnerLoopRoute();

            Color[] colors =
            {
                new Color(0.85f, 0.85f, 0.88f),
                new Color(0.18f, 0.62f, 0.85f),
                new Color(0.85f, 0.42f, 0.15f),
                new Color(0.55f, 0.25f, 0.72f),
                new Color(0.95f, 0.76f, 0.12f)
            };

            // 4 cars on outer loop, 2 on inner loop — all with visible NPC drivers you can carjack!
            for (int i = 0; i < outer.Count; i++)
            {
                Vector3 pos = outer[i] + new Vector3(0f, 0.2f, 0f);
                int nextIdx = (i + 1) % outer.Count;
                Vector3 dir = (outer[nextIdx] - outer[i]).normalized;
                SpawnTrafficCar(pos, dir, outer, nextIdx, i == 2 ? CarType.Taxi : CarType.Sedan, colors[i % colors.Length], $"TrafficCar_O_{i}");
            }

            for (int i = 0; i < 2; i++)
            {
                int idx = i * 2;
                Vector3 pos = inner[idx] + new Vector3(0f, 0.2f, 0f);
                int nextIdx = (idx + 1) % inner.Count;
                Vector3 dir = (inner[nextIdx] - inner[idx]).normalized;
                SpawnTrafficCar(pos, dir, inner, nextIdx, CarType.Sedan, colors[(i + 3) % colors.Length], $"TrafficCar_I_{i}");
            }
        }

        private static void SpawnTrafficCar(
            Vector3 pos, Vector3 forward, List<Vector3> route, int nextWaypoint,
            CarType type, Color color, string name)
        {
            var carGo = new GameObject(name);
            carGo.transform.position = pos;
            carGo.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            var car = carGo.AddComponent<CarController>();
            car.Initialize(type, color, type == CarType.Taxi ? "Cab" : "Street Sedan");

            var ai = carGo.AddComponent<CarTrafficAI>();
            ai.SetRoute(route, nextWaypoint);

            var driverGo = new GameObject($"{name}_Driver");
            driverGo.transform.position = pos;
            var npc = driverGo.AddComponent<NpcAI>();
            npc.Initialize(CharacterRole.Civilian,
                new Color(Random.Range(0.25f, 0.85f), Random.Range(0.25f, 0.85f), Random.Range(0.25f, 0.85f)),
                new Color(0.16f, 0.18f, 0.22f), 70f);
            car.SetNpcDriver(npc);
        }

        private static void SpawnPedestrians()
        {
            Vector3[] spots =
            {
                new Vector3( 12f, 0.2f, -12f),
                new Vector3(-14f, 0.2f,  14f),
                new Vector3( 14f, 0.2f,  14f),
                new Vector3(-16f, 0.2f, -24f),
                new Vector3( 22f, 0.2f, -22f),
                new Vector3( 46f, 0.2f,  14f),
                new Vector3(-46f, 0.2f, -14f),
                new Vector3( 14f, 0.2f,  46f),
                new Vector3(-14f, 0.2f, -46f),
                new Vector3( 46f, 0.2f, -46f)
            };

            for (int i = 0; i < spots.Length; i++)
            {
                var pedGo = new GameObject($"Pedestrian_{i}");
                pedGo.transform.position = spots[i];
                var npc = pedGo.AddComponent<NpcAI>();
                Color shirt = new Color(Random.Range(0.25f, 0.9f), Random.Range(0.25f, 0.9f), Random.Range(0.25f, 0.9f));
                Color pants = new Color(Random.Range(0.12f, 0.3f), Random.Range(0.12f, 0.3f), Random.Range(0.2f, 0.4f));
                npc.Initialize(CharacterRole.Civilian, shirt, pants, 75f);
            }
        }

        private static void SpawnPickups()
        {
            PickupItem.Spawn(new Vector3(-12f, 0.1f, -20f), PickupType.Health, 50);
            PickupItem.Spawn(new Vector3( 14f, 0.1f,  18f), PickupType.Ammo, 24);
            PickupItem.Spawn(new Vector3(-45f, 0.1f,  25f), PickupType.Health, 50);
            PickupItem.Spawn(new Vector3( 48f, 0.1f, -20f), PickupType.Ammo, 24);
            PickupItem.Spawn(new Vector3( 18f, 0.1f, -52f), PickupType.Cash, 100);
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }
    }
}
