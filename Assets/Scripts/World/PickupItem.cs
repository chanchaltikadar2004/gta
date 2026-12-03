using UnityEngine;

namespace GtaCity
{
    public enum PickupType
    {
        Health,
        Ammo,
        Cash
    }

    /// <summary>
    /// Rotating glowing street pickups for Health, Pistol Ammo, and Cash.
    /// </summary>
    public class PickupItem : MonoBehaviour
    {
        [SerializeField] private PickupType type = PickupType.Health;
        [SerializeField] private int amount = 50;

        private float _respawnTimer;
        private Transform _visual;

        public static PickupItem Spawn(Vector3 pos, PickupType pickupType, int value)
        {
            var go = new GameObject($"Pickup_{pickupType}");
            go.transform.position = pos;

            var item = go.AddComponent<PickupItem>();
            item.type = pickupType;
            item.amount = value;
            item.BuildVisual();
            return item;
        }

        private void BuildVisual()
        {
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            _visual.localPosition = new Vector3(0f, 0.7f, 0f);

            Color c = type == PickupType.Health
                ? new Color(0.2f, 0.95f, 0.35f)
                : (type == PickupType.Ammo ? new Color(1f, 0.78f, 0.15f) : new Color(0.3f, 0.9f, 0.55f));
            var mat = GameUtils.CreateEmissiveMaterial(c, c, 2.0f);

            if (type == PickupType.Health)
            {
                GameUtils.CreatePart("CrossA", PrimitiveType.Cube, _visual, Vector3.zero, new Vector3(0.65f, 0.22f, 0.22f), mat);
                GameUtils.CreatePart("CrossB", PrimitiveType.Cube, _visual, Vector3.zero, new Vector3(0.22f, 0.65f, 0.22f), mat);
            }
            else
            {
                GameUtils.CreatePart("Box", PrimitiveType.Cube, _visual, Vector3.zero, new Vector3(0.45f, 0.45f, 0.45f), mat);
            }
        }

        private void Update()
        {
            if (_respawnTimer > 0f)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f && _visual != null)
                    _visual.gameObject.SetActive(true);
                return;
            }

            if (_visual != null)
            {
                _visual.Rotate(Vector3.up, 90f * Time.deltaTime);
                _visual.localPosition = new Vector3(0f, 0.72f + Mathf.Sin(Time.time * 3f) * 0.12f, 0f);
            }

            var player = PlayerController.Instance;
            if (player == null || player.IsWasted) return;

            if (Vector3.Distance(player.transform.position, transform.position) < 2.2f)
            {
                if (type == PickupType.Health)
                {
                    player.GetComponent<HealthSystem>()?.Heal(amount);
                    GameHUD.Instance?.ShowToast($"+{amount} Health", new Color(0.35f, 1f, 0.45f));
                }
                else if (type == PickupType.Ammo)
                {
                    player.GetComponent<CombatSystem>()?.AddAmmo(amount);
                    GameHUD.Instance?.ShowToast($"+{amount} Pistol Ammo", new Color(1f, 0.85f, 0.2f));
                }
                else
                {
                    player.AddCash(amount);
                    GameHUD.Instance?.ShowToast($"+${amount}", new Color(0.4f, 0.95f, 0.45f));
                }

                _respawnTimer = 20f;
                if (_visual != null) _visual.gameObject.SetActive(false);
            }
        }
    }
}
