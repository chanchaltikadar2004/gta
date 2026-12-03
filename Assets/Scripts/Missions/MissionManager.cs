using System.Collections.Generic;
using UnityEngine;

namespace GtaCity
{
    /// <summary>
    /// GTA-style Mission Manager with glowing world beacons, minimap waypoints,
    /// carjacking mission, street brawl mission, and police chase getaway mission.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        public bool IsMissionActive { get; private set; }
        public int CurrentMissionIndex { get; private set; } // 0, 1, 2 cycling
        public string MissionTitle { get; private set; } = string.Empty;
        public string MissionObjective { get; private set; } = string.Empty;
        public bool HasObjective { get; private set; }
        public Vector3 ObjectivePosition { get; private set; }

        private int _stage;
        private GameObject _beaconObject;
        private Material _beaconMat;
        private CarController _missionCar;
        private readonly List<NpcAI> _missionEnemies = new List<NpcAI>();
        private int _enemiesRemaining;

        private readonly Vector3 _missionStartPos = new Vector3(-12f, 0f, -12f);
        private readonly Vector3 _garageDropPos = new Vector3(60f, 0f, 45f);
        private readonly Vector3 _alleyFightPos = new Vector3(-42f, 0f, 42f);
        private readonly Vector3 _sportsCarSpawnPos = new Vector3(60f, 0.2f, -35f);
        private readonly Vector3 _safehousePos = new Vector3(-60f, 0f, -55f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            CreateBeacon();
            ShowMissionStartMarker();
        }

        private void CreateBeacon()
        {
            _beaconObject = new GameObject("MissionBeacon");
            _beaconMat = GameUtils.CreateEmissiveMaterial(new Color(1f, 0.85f, 0.1f), new Color(1f, 0.78f, 0.05f), 2.5f);
            var ring = GameUtils.CreatePart("Ring", PrimitiveType.Cylinder, _beaconObject.transform, new Vector3(0f, 0.06f, 0f), new Vector3(3.2f, 0.05f, 3.2f), _beaconMat);
            var beam = GameUtils.CreatePart("Beam", PrimitiveType.Cylinder, _beaconObject.transform, new Vector3(0f, 6f, 0f), new Vector3(0.45f, 6f, 0.45f), _beaconMat);
            _ = ring;
            _ = beam;
        }

        private void SetBeacon(Vector3 pos, Color color)
        {
            if (_beaconObject == null) CreateBeacon();
            _beaconObject.SetActive(true);
            _beaconObject.transform.position = new Vector3(pos.x, 0f, pos.z);
            if (_beaconMat != null)
            {
                _beaconMat.color = color;
                _beaconMat.SetColor("_EmissionColor", color * 2.4f);
            }
            HasObjective = true;
            ObjectivePosition = pos;
        }

        private void HideBeacon()
        {
            if (_beaconObject != null)
                _beaconObject.SetActive(false);
            HasObjective = false;
        }

        private void ShowMissionStartMarker()
        {
            IsMissionActive = false;
            MissionTitle = "FREE ROAM";
            string nextName = CurrentMissionIndex == 0 ? "First Ride" : (CurrentMissionIndex == 1 ? "Street Brawl" : "Heat Check");
            MissionObjective = $"Yellow marker par jaayein ({nextName} shuru karne ke liye)";
            SetBeacon(_missionStartPos, new Color(1f, 0.82f, 0.1f));
        }

        public bool IsNearMissionStart(Vector3 playerPos, out string prompt)
        {
            prompt = string.Empty;
            if (IsMissionActive) return false;
            if (Vector3.Distance(new Vector3(playerPos.x, 0f, playerPos.z), _missionStartPos) < 4.0f)
            {
                string nextName = CurrentMissionIndex == 0 ? "First Ride" : (CurrentMissionIndex == 1 ? "Street Brawl" : "Heat Check");
                prompt = $"[F] Start Mission: {nextName}";
                return true;
            }
            return false;
        }

        private void Update()
        {
            var player = PlayerController.Instance;
            if (player == null || player.IsWasted)
            {
                if (IsMissionActive && player != null && player.IsWasted)
                    FailMission("WASTED — Mission Failed");
                return;
            }

            if (_beaconObject != null && _beaconObject.activeSelf)
            {
                _beaconObject.transform.Rotate(Vector3.up, 60f * Time.deltaTime);
            }

            if (!IsMissionActive)
            {
                float d = Vector3.Distance(new Vector3(player.transform.position.x, 0f, player.transform.position.z), _missionStartPos);
                if (d < 3.6f && ((GameInput.Instance != null && GameInput.Instance.InteractPressed && player.NearestInteractableVehicle == null) || d < 1.8f))
                {
                    StartMission(CurrentMissionIndex);
                }
                return;
            }

            UpdateActiveMission(player);
        }

        public void StartMission(int index)
        {
            CleanupMissionObjects();
            IsMissionActive = true;
            _stage = 0;

            if (index == 0)
            {
                MissionTitle = "MISSION 1: FIRST RIDE";
                MissionObjective = "Kisi bhi car par jaakar [F] se car lo ya driver se car chhino!";
                HideBeacon();
                GameHUD.Instance?.ShowBanner("MISSION: FIRST RIDE", "Steal any car on the street!", new Color(1f, 0.85f, 0.2f));
            }
            else if (index == 1)
            {
                MissionTitle = "MISSION 2: STREET BRAWL";
                MissionObjective = "Cyan marker par jaakar 4 gundo se ladai karo!";
                SetBeacon(_alleyFightPos, new Color(0.2f, 0.85f, 1f));
                SpawnMissionThugs();
                GameHUD.Instance?.ShowBanner("MISSION: STREET BRAWL", "Defeat the 4 thugs in the alley!", new Color(0.3f, 0.9f, 1f));
            }
            else
            {
                MissionTitle = "MISSION 3: HEAT CHECK";
                MissionObjective = "Marked Sports Car churao aur Police se bachkar Safehouse pahuncho!";
                SpawnMissionSportsCar();
                SetBeacon(_sportsCarSpawnPos, new Color(1f, 0.35f, 0.2f));
                GameHUD.Instance?.ShowBanner("MISSION: HEAT CHECK", "Steal the marked Sports Car!", new Color(1f, 0.45f, 0.2f));
            }
        }

        private void UpdateActiveMission(PlayerController player)
        {
            if (CurrentMissionIndex == 0)
            {
                if (_stage == 0)
                {
                    if (player.IsInVehicle)
                    {
                        _missionCar = player.CurrentVehicle;
                        _stage = 1;
                        MissionObjective = "Car ko Yellow Garage drop-off point tak le jaao!";
                        SetBeacon(_garageDropPos, new Color(1f, 0.85f, 0.1f));
                        GameHUD.Instance?.ShowToast("Great! Drive to the Garage beacon!", new Color(0.4f, 1f, 0.5f));
                    }
                }
                else if (_stage == 1)
                {
                    float d = Vector3.Distance(new Vector3(player.transform.position.x, 0f, player.transform.position.z), _garageDropPos);
                    if (d < 4.5f && player.IsInVehicle)
                    {
                        CompleteMission(300, 0);
                    }
                }
            }
            else if (CurrentMissionIndex == 1)
            {
                MissionObjective = $"Alley ke gundo ko harao (Baaki: {_enemiesRemaining})";
                if (_enemiesRemaining <= 0)
                {
                    CompleteMission(450, 24);
                }
            }
            else if (CurrentMissionIndex == 2)
            {
                if (_stage == 0)
                {
                    if (_missionCar != null)
                        SetBeacon(_missionCar.transform.position, new Color(1f, 0.35f, 0.2f));

                    if (player.IsInVehicle && player.CurrentVehicle == _missionCar)
                    {
                        _stage = 1;
                        WantedSystem.Instance?.ForceStars(2);
                        MissionObjective = "2-Star Police Chase! Car ko Safehouse beacon par le jaao!";
                        SetBeacon(_safehousePos, new Color(0.3f, 1f, 0.4f));
                        GameHUD.Instance?.ShowToast("POLICE ALERT! Reach the Safehouse!", new Color(1f, 0.35f, 0.3f));
                    }
                }
                else if (_stage == 1)
                {
                    float d = Vector3.Distance(new Vector3(player.transform.position.x, 0f, player.transform.position.z), _safehousePos);
                    if (d < 4.5f && player.IsInVehicle)
                    {
                        WantedSystem.Instance?.ClearWanted();
                        CompleteMission(750, 24);
                    }
                }
            }
        }

        private void SpawnMissionThugs()
        {
            Vector3[] offsets =
            {
                new Vector3(-3f, 0f, -2f),
                new Vector3( 3f, 0f, -2f),
                new Vector3(-3f, 0f,  3f),
                new Vector3( 3f, 0f,  3f)
            };

            _enemiesRemaining = offsets.Length;
            for (int i = 0; i < offsets.Length; i++)
            {
                var go = new GameObject($"MissionThug_{i}");
                go.transform.position = _alleyFightPos + offsets[i];
                var npc = go.AddComponent<NpcAI>();
                npc.IsMissionEnemy = true;
                npc.Initialize(CharacterRole.Thug, new Color(0.62f, 0.14f, 0.16f), new Color(0.15f, 0.15f, 0.16f), 85f);
                npc.OnNpcDied += _ =>
                {
                    _enemiesRemaining = Mathf.Max(0, _enemiesRemaining - 1);
                };
                _missionEnemies.Add(npc);
            }
        }

        private void SpawnMissionSportsCar()
        {
            var carGo = new GameObject("MissionSportsCar");
            carGo.transform.position = _sportsCarSpawnPos;
            carGo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            _missionCar = carGo.AddComponent<CarController>();
            _missionCar.IsMissionTarget = true;
            _missionCar.Initialize(CarType.Sports, new Color(0.95f, 0.18f, 0.14f), "Inferno GT");

            // Put a driver inside so player can also snatch it from him!
            var driverGo = new GameObject("TargetCarDriver");
            driverGo.transform.position = _sportsCarSpawnPos;
            var driver = driverGo.AddComponent<NpcAI>();
            driver.Initialize(CharacterRole.Thug, new Color(0.22f, 0.22f, 0.25f), new Color(0.1f, 0.1f, 0.12f), 75f);
            _missionCar.SetNpcDriver(driver);
        }

        private void CompleteMission(int cashReward, int ammoReward)
        {
            IsMissionActive = false;
            PlayerController.Instance?.AddCash(cashReward);
            if (ammoReward > 0)
                PlayerController.Instance?.GetComponent<CombatSystem>()?.AddAmmo(ammoReward);

            string rewardText = ammoReward > 0 ? $"+${cashReward}   +{ammoReward} Ammo" : $"+${cashReward}";
            GameHUD.Instance?.ShowBanner("MISSION PASSED!", rewardText, new Color(0.35f, 0.95f, 0.45f));

            CleanupMissionObjects();
            CurrentMissionIndex = (CurrentMissionIndex + 1) % 3;
            ShowMissionStartMarker();
        }

        private void FailMission(string reason)
        {
            IsMissionActive = false;
            CleanupMissionObjects();
            GameHUD.Instance?.ShowToast(reason, new Color(1f, 0.3f, 0.3f));
            ShowMissionStartMarker();
        }

        private void CleanupMissionObjects()
        {
            for (int i = 0; i < _missionEnemies.Count; i++)
            {
                if (_missionEnemies[i] != null && !_missionEnemies[i].IsDead)
                    Destroy(_missionEnemies[i].gameObject);
            }
            _missionEnemies.Clear();
            _enemiesRemaining = 0;
            _missionCar = null;
        }
    }
}
