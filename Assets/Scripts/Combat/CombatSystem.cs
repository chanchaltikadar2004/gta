using UnityEngine;

namespace GtaCity
{
    public enum WeaponType
    {
        Fist = 0,
        Pistol = 1
    }

    /// <summary>
    /// Handles Fist melee combos (punch/kick) and Pistol shooting/reloading for the Player.
    /// </summary>
    [RequireComponent(typeof(HumanoidVisuals))]
    public class CombatSystem : MonoBehaviour
    {
        [Header("Melee Settings")]
        [SerializeField] private float meleeDamage = 26f;
        [SerializeField] private float meleeRange = 2.0f;
        [SerializeField] private float meleeCooldown = 0.36f;

        [Header("Pistol Settings")]
        [SerializeField] private float pistolDamage = 34f;
        [SerializeField] private float fireCooldown = 0.24f;
        [SerializeField] private int clipCapacity = 12;
        [SerializeField] private float reloadDuration = 1.15f;

        public WeaponType ActiveWeapon { get; private set; } = WeaponType.Fist;
        public int ClipAmmo { get; private set; } = 12;
        public int ReserveAmmo { get; private set; } = 48;
        public int ClipCapacity => clipCapacity;
        public bool IsReloading => _reloadTimer > 0f;
        public bool IsAiming { get; private set; }

        private HumanoidVisuals _visuals;
        private float _attackTimer;
        private float _reloadTimer;
        private int _comboIndex;

        private void Awake()
        {
            _visuals = GetComponent<HumanoidVisuals>();
        }

        public void RefreshWeaponVisual()
        {
            if (_visuals != null)
                _visuals.SetPistolVisible(ActiveWeapon == WeaponType.Pistol);
        }

        public void EquipWeapon(WeaponType type)
        {
            if (ActiveWeapon == type) return;
            ActiveWeapon = type;
            _reloadTimer = 0f;
            RefreshWeaponVisual();
            GameHUD.Instance?.ShowToast(ActiveWeapon == WeaponType.Pistol ? "Equipped: Pistol" : "Equipped: Fist (Melee)", Color.white);
        }

        public void AddAmmo(int amount)
        {
            ReserveAmmo = Mathf.Clamp(ReserveAmmo + amount, 0, 240);
        }

        public void TickPlayerCombat(Transform camTransform)
        {
            var input = GameInput.Instance;
            if (input == null) return;

            if (_attackTimer > 0f)
                _attackTimer -= Time.deltaTime;

            if (_reloadTimer > 0f)
            {
                _reloadTimer -= Time.deltaTime;
                if (_reloadTimer <= 0f)
                    FinishReload();
            }

            // Weapon switching
            if (input.WeaponSwitchSlot == 1)
                EquipWeapon(WeaponType.Fist);
            else if (input.WeaponSwitchSlot == 2)
                EquipWeapon(WeaponType.Pistol);
            else if (input.CycleWeaponPressed)
                EquipWeapon(ActiveWeapon == WeaponType.Fist ? WeaponType.Pistol : WeaponType.Fist);

            if (ActiveWeapon == WeaponType.Pistol && input.ReloadPressed && !IsReloading && ClipAmmo < clipCapacity && ReserveAmmo > 0)
            {
                StartReload();
            }

            IsAiming = (ActiveWeapon == WeaponType.Pistol) && input.AimHeld;

            if (input.AttackPressed && _attackTimer <= 0f)
            {
                if (ActiveWeapon == WeaponType.Fist)
                    PerformMeleePunch();
                else
                    FirePistol(camTransform);
            }
        }

        private void PerformMeleePunch()
        {
            _attackTimer = meleeCooldown;
            _visuals.TriggerAttackAnim(_comboIndex);
            float dmg = (_comboIndex % 3 == 2) ? meleeDamage * 1.45f : meleeDamage;
            _comboIndex = (_comboIndex + 1) % 3;

            Vector3 hitCenter = transform.position + Vector3.up * 1.1f + transform.forward * 1.05f;
            Collider[] hits = Physics.OverlapSphere(hitCenter, meleeRange * 0.68f, ~0, QueryTriggerInteraction.Ignore);

            bool hitTarget = false;
            for (int i = 0; i < hits.Length; i++)
            {
                var hp = hits[i].GetComponentInParent<HealthSystem>();
                if (hp == null || hp.gameObject == gameObject || hp.IsDead) continue;

                hp.TakeDamage(dmg, gameObject, transform.forward);
                hitTarget = true;

                var npc = hp.GetComponent<NpcAI>();
                if (npc != null && (npc.Role == CharacterRole.Civilian || npc.Role == CharacterRole.Police))
                {
                    WantedSystem.Instance?.ReportCrime(npc.Role == CharacterRole.Police ? 28f : 14f, 1);
                }
            }

            if (hitTarget && Camera.main != null)
            {
                Camera.main.GetComponent<ThirdPersonCamera>()?.AddShake(0.10f, 0.1f);
            }
        }

        private void FirePistol(Transform camTransform)
        {
            if (IsReloading) return;

            if (ClipAmmo <= 0)
            {
                if (ReserveAmmo > 0)
                    StartReload();
                else
                    GameHUD.Instance?.ShowToast("No Ammo! Defeat cops or pick up ammo.", new Color(1f, 0.45f, 0.45f));
                return;
            }

            _attackTimer = fireCooldown;
            ClipAmmo--;

            Vector3 muzzle = _visuals.MuzzlePoint != null
                ? _visuals.MuzzlePoint.position
                : (transform.position + Vector3.up * 1.38f + transform.forward * 0.7f);

            Vector3 aimDir = transform.forward;
            if (camTransform != null)
            {
                Ray ray = new Ray(camTransform.position, camTransform.forward);
                Vector3 aimPoint = camTransform.position + camTransform.forward * 75f;
                if (Physics.Raycast(ray, out RaycastHit hit, 75f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.collider.transform.IsChildOf(transform))
                        aimPoint = hit.point;
                }
                aimDir = (aimPoint - muzzle).normalized;
                Vector3 flatDir = Vector3.ProjectOnPlane(aimDir, Vector3.up);
                if (flatDir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
            }

            Projectile.Spawn(muzzle, aimDir, 85f, pistolDamage, gameObject, new Color(1f, 0.85f, 0.25f));
            _visuals.TriggerAttackAnim(0);

            if (Camera.main != null)
                Camera.main.GetComponent<ThirdPersonCamera>()?.AddShake(0.07f, 0.08f);

            // Firing a gun in the street attracts police attention
            WantedSystem.Instance?.ReportCrime(10f, 1);

            if (ClipAmmo == 0 && ReserveAmmo > 0)
                StartReload();
        }

        private void StartReload()
        {
            _reloadTimer = reloadDuration;
            GameHUD.Instance?.ShowToast("Reloading...", new Color(0.9f, 0.9f, 0.9f));
        }

        private void FinishReload()
        {
            int needed = clipCapacity - ClipAmmo;
            int load = Mathf.Min(needed, ReserveAmmo);
            ClipAmmo += load;
            ReserveAmmo -= load;
        }
    }
}
