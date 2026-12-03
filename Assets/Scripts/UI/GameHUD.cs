using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GtaCity
{
    /// <summary>
    /// Full GTA-style HUD: Cash, 5 Wanted Stars, Weapon/Ammo, Health Bar, Speedometer,
    /// Minimap, Mission Tracker, Crosshair, Context Prompts, and Mission Passed/Wasted Banners.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public static GameHUD Instance { get; private set; }

        private Text _cashText;
        private Text _weaponText;
        private Text _missionTitleText;
        private Text _missionObjText;
        private Text _promptText;
        private Text _speedText;
        private Text _toastText;
        private Text _bannerTitle;
        private Text _bannerSub;
        private GameObject _bannerGroup;
        private GameObject _wastedOverlay;
        private GameObject _crosshair;
        private Image _healthFill;
        private readonly Image[] _starImages = new Image[5];
        private GameObject _speedPanel;

        private float _toastTimer;
        private float _bannerTimer;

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
            EnsureEventSystem();
            BuildCanvas();
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                _ = es;
            }
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("GameHUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            Transform root = canvasGo.transform;

            // TOP-RIGHT: Cash, Wanted Stars, Weapon, Health Bar
            _cashText = GameUtils.CreateUIText(root, "CashText", "$500", 28, TextAnchor.MiddleRight,
                new Color(0.45f, 0.92f, 0.45f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -26f), new Vector2(240f, 38f));

            for (int i = 0; i < 5; i++)
            {
                float x = -152f + i * 32f;
                var starBg = GameUtils.CreateUIImage(root, $"Star_{i}", new Color(0.15f, 0.15f, 0.18f, 0.65f),
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(x, -62f), new Vector2(24f, 24f));
                GameUtils.CreateUIText(starBg.transform, "Glyph", "★", 18, TextAnchor.MiddleCenter,
                    new Color(1f, 0.85f, 0.15f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                _starImages[i] = starBg;
            }

            _weaponText = GameUtils.CreateUIText(root, "WeaponText", "FIST (Melee) [1/2]", 17, TextAnchor.MiddleRight,
                new Color(0.95f, 0.95f, 0.95f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -96f), new Vector2(280f, 26f));

            var hpBg = GameUtils.CreateUIImage(root, "HealthBarBg", new Color(0.1f, 0.1f, 0.12f, 0.85f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-114f, -124f), new Vector2(180f, 16f));
            _healthFill = GameUtils.CreateUIImage(hpBg.transform, "HealthFill", new Color(0.25f, 0.88f, 0.38f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            _healthFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            _healthFill.rectTransform.offsetMax = new Vector2(-2f, -2f);

            // TOP-LEFT: Mission Box + Controls Legend
            var missionPanel = GameUtils.CreateUIImage(root, "MissionPanel", new Color(0.05f, 0.06f, 0.09f, 0.72f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(195f, -52f), new Vector2(360f, 76f));
            _missionTitleText = GameUtils.CreateUIText(missionPanel.transform, "MissionTitle", "FREE ROAM", 15, TextAnchor.UpperLeft,
                new Color(1f, 0.85f, 0.2f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(-18f, 24f));
            _missionTitleText.rectTransform.anchoredPosition = new Vector2(10f, -14f);

            _missionObjText = GameUtils.CreateUIText(missionPanel.transform, "MissionObj", "Yellow marker par jaayein!", 13, TextAnchor.UpperLeft,
                Color.white, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(10f, -22f), new Vector2(-18f, -28f), FontStyle.Normal);
            _missionObjText.horizontalOverflow = HorizontalWrapMode.Wrap;

            GameUtils.CreateUIText(root, "ControlsHint",
                "WASD: Move/Drive | LMB/J: Fight/Shoot | F: Car Lo/Chhino | 1/2: Fist/Gun | Space: Jump/Brake | Tab: Cursor",
                12, TextAnchor.UpperLeft, new Color(0.85f, 0.88f, 0.92f, 0.85f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -104f), new Vector2(720f, 22f), FontStyle.Normal);

            // BOTTOM-LEFT: Minimap
            var mapBorder = GameUtils.CreateUIImage(root, "MinimapBorder", new Color(0.08f, 0.09f, 0.11f, 0.92f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(104f, 104f), new Vector2(174f, 174f));
            var mapRawGo = new GameObject("MinimapView", typeof(RectTransform), typeof(RawImage));
            mapRawGo.transform.SetParent(mapBorder.transform, false);
            var mapRt = mapRawGo.GetComponent<RectTransform>();
            mapRt.anchorMin = Vector2.zero;
            mapRt.anchorMax = Vector2.one;
            mapRt.offsetMin = new Vector2(5f, 5f);
            mapRt.offsetMax = new Vector2(-5f, -5f);

            var minimap = mapRawGo.AddComponent<MinimapController>();
            minimap.Initialize(mapRt);

            // BOTTOM-RIGHT: Speedometer
            var speedBg = GameUtils.CreateUIImage(root, "Speedometer", new Color(0.06f, 0.07f, 0.1f, 0.78f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-110f, 54f), new Vector2(180f, 62f));
            _speedPanel = speedBg.gameObject;
            _speedText = GameUtils.CreateUIText(speedBg.transform, "SpeedText", "0 KM/H", 22, TextAnchor.MiddleCenter,
                Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _speedPanel.SetActive(false);

            // CENTER: Crosshair, Prompt, Toast, Banner, Wasted
            var ch = GameUtils.CreateUIImage(root, "Crosshair", new Color(1f, 1f, 1f, 0.85f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
            _crosshair = ch.gameObject;
            _crosshair.SetActive(false);

            _promptText = GameUtils.CreateUIText(root, "ContextPrompt", "", 19, TextAnchor.MiddleCenter,
                new Color(1f, 0.92f, 0.35f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(560f, 34f));

            _toastText = GameUtils.CreateUIText(root, "ToastText", "", 18, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -145f), new Vector2(640f, 34f));

            var bannerBg = GameUtils.CreateUIImage(root, "Banner", new Color(0f, 0f, 0f, 0.78f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(560f, 108f));
            _bannerGroup = bannerBg.gameObject;
            _bannerTitle = GameUtils.CreateUIText(bannerBg.transform, "Title", "", 34, TextAnchor.MiddleCenter,
                new Color(1f, 0.85f, 0.2f), new Vector2(0f, 0.45f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            _bannerSub = GameUtils.CreateUIText(bannerBg.transform, "Sub", "", 20, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0f, 0f), new Vector2(1f, 0.48f), Vector2.zero, Vector2.zero);
            _bannerGroup.SetActive(false);

            var wastedBg = GameUtils.CreateUIImage(root, "WastedOverlay", new Color(0.15f, 0.02f, 0.02f, 0.65f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            wastedBg.rectTransform.offsetMin = Vector2.zero;
            wastedBg.rectTransform.offsetMax = Vector2.zero;
            GameUtils.CreateUIText(wastedBg.transform, "WastedLabel", "WASTED", 68, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.18f, 0.18f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _wastedOverlay = wastedBg.gameObject;
            _wastedOverlay.SetActive(false);

            // Mobile Touch UI layer
            var touch = canvasGo.AddComponent<MobileTouchControls>();
            touch.BuildUI(root);
        }

        public void ShowToast(string msg, Color color)
        {
            if (_toastText == null) return;
            _toastText.text = msg;
            _toastText.color = color;
            _toastTimer = 2.6f;
        }

        public void ShowBanner(string title, string subtitle, Color titleColor)
        {
            if (_bannerGroup == null) return;
            _bannerTitle.text = title;
            _bannerTitle.color = titleColor;
            _bannerSub.text = subtitle;
            _bannerGroup.SetActive(true);
            _bannerTimer = 3.5f;
        }

        private void Update()
        {
            var player = PlayerController.Instance;
            if (player == null) return;

            if (_cashText != null)
                _cashText.text = $"${player.Cash}";

            var hp = player.GetComponent<HealthSystem>();
            if (hp != null && _healthFill != null)
            {
                float norm = hp.NormalizedHealth;
                _healthFill.rectTransform.anchorMax = new Vector2(norm, 1f);
                _healthFill.color = norm > 0.35f ? new Color(0.25f, 0.88f, 0.38f) : new Color(0.95f, 0.25f, 0.22f);
            }

            if (_wastedOverlay != null)
                _wastedOverlay.SetActive(player.IsWasted);

            // Wanted stars
            var wanted = WantedSystem.Instance;
            int stars = wanted != null ? wanted.WantedStars : 0;
            bool blinkOff = wanted != null && wanted.IsEvadingPolice && Mathf.Sin(Time.time * 8f) < 0f;
            for (int i = 0; i < 5; i++)
            {
                if (_starImages[i] == null) continue;
                bool active = i < stars && !blinkOff;
                _starImages[i].color = active ? new Color(0.95f, 0.65f, 0.1f, 0.95f) : new Color(0.15f, 0.15f, 0.18f, 0.55f);
                _starImages[i].transform.GetChild(0).GetComponent<Text>().color = active ? Color.white : new Color(0.4f, 0.4f, 0.45f, 0.6f);
            }

            // Weapon & crosshair
            var combat = player.GetComponent<CombatSystem>();
            if (combat != null && _weaponText != null)
            {
                if (player.IsInVehicle)
                {
                    _weaponText.text = $"DRIVING: {player.CurrentVehicle.VehicleName}";
                }
                else if (combat.ActiveWeapon == WeaponType.Pistol)
                {
                    _weaponText.text = combat.IsReloading
                        ? "PISTOL: RELOADING..."
                        : $"PISTOL  {combat.ClipAmmo} / {combat.ReserveAmmo}  [R]";
                }
                else
                {
                    _weaponText.text = "FIST (Melee)  [1/2 Switch]";
                }

                if (_crosshair != null)
                    _crosshair.SetActive(!player.IsInVehicle && combat.ActiveWeapon == WeaponType.Pistol && !player.IsWasted);
            }

            // Speedometer
            if (_speedPanel != null)
            {
                _speedPanel.SetActive(player.IsInVehicle);
                if (player.IsInVehicle && _speedText != null)
                    _speedText.text = $"{Mathf.RoundToInt(player.CurrentVehicle.SpeedKmh)} KM/H\n<size=12>{player.CurrentVehicle.VehicleName}</size>";
            }

            // Context prompt
            if (_promptText != null)
                _promptText.text = player.ContextPrompt;

            // Mission tracker
            var mm = MissionManager.Instance;
            if (mm != null && _missionTitleText != null && _missionObjText != null)
            {
                _missionTitleText.text = mm.MissionTitle;
                _missionObjText.text = mm.MissionObjective;
            }

            // Timers
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastText != null)
                    _toastText.text = string.Empty;
            }
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= Time.deltaTime;
                if (_bannerTimer <= 0f && _bannerGroup != null)
                    _bannerGroup.SetActive(false);
            }
        }
    }
}
