using System;
using UnityEngine;

namespace GtaCity
{
    /// <summary>
    /// Tracks GTA-style Wanted Stars (0..5), heat accumulation, evasion cooldown, and police escalation.
    /// </summary>
    public class WantedSystem : MonoBehaviour
    {
        public static WantedSystem Instance { get; private set; }

        [Header("Settings")]
        [SerializeField] private float cooldownDuration = 18f;
        [SerializeField] private float heatPerStar = 25f;

        public int WantedStars { get; private set; }
        public float Heat { get; private set; }
        public bool IsEvadingPolice { get; private set; }
        public float EvasionProgress => WantedStars > 0 ? Mathf.Clamp01(1f - (_evadeTimer / cooldownDuration)) : 0f;

        private float _evadeTimer;
        private float _lastCrimeTime;

        public event Action<int> OnWantedChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            if (WantedStars <= 0)
            {
                IsEvadingPolice = false;
                return;
            }

            bool spottedByPolice = PoliceManager.Instance != null && PoliceManager.Instance.IsAnyPoliceSeeingPlayer();
            if (spottedByPolice || Time.time - _lastCrimeTime < 3f)
            {
                _evadeTimer = 0f;
                IsEvadingPolice = false;
            }
            else
            {
                IsEvadingPolice = true;
                _evadeTimer += Time.deltaTime;
                if (_evadeTimer >= cooldownDuration)
                {
                    ClearWanted();
                }
            }
        }

        public void ReportCrime(float heatAmount, int minStars = 1)
        {
            _lastCrimeTime = Time.time;
            _evadeTimer = 0f;
            IsEvadingPolice = false;

            Heat = Mathf.Clamp(Heat + heatAmount, 0f, heatPerStar * 5f);
            int calculated = Mathf.Clamp(Mathf.CeilToInt(Heat / heatPerStar), minStars, 5);
            SetWantedStars(Mathf.Max(WantedStars, calculated));
        }

        public void ForceStars(int stars)
        {
            stars = Mathf.Clamp(stars, 0, 5);
            _lastCrimeTime = Time.time;
            _evadeTimer = 0f;
            Heat = stars * heatPerStar;
            SetWantedStars(stars);
        }

        public void ClearWanted()
        {
            Heat = 0f;
            _evadeTimer = 0f;
            IsEvadingPolice = false;
            SetWantedStars(0);
        }

        private void SetWantedStars(int stars)
        {
            if (WantedStars == stars) return;
            WantedStars = stars;
            OnWantedChanged?.Invoke(WantedStars);
        }
    }
}
