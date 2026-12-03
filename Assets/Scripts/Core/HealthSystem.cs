using System;
using UnityEngine;

namespace GtaCity
{
    /// <summary>
    /// Shared health & damage component for Player, Pedestrians, Police, and Vehicles.
    /// </summary>
    public class HealthSystem : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth = 100f;
        [SerializeField] private bool destroyOnDeath = false;
        [SerializeField] private float destroyDelay = 8f;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float NormalizedHealth => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
        public bool IsDead { get; private set; }

        public event Action<float, GameObject, Vector3> OnDamaged;
        public event Action<GameObject> OnDied;

        public void Configure(float maxHp, bool destroyWhenDead = false)
        {
            maxHealth = Mathf.Max(1f, maxHp);
            currentHealth = maxHealth;
            destroyOnDeath = destroyWhenDead;
            IsDead = false;
        }

        public void ResetHealth()
        {
            currentHealth = maxHealth;
            IsDead = false;
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        }

        public void TakeDamage(float amount, GameObject attacker = null, Vector3 hitDirection = default)
        {
            if (IsDead || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            OnDamaged?.Invoke(amount, attacker, hitDirection);

            if (currentHealth <= 0f)
            {
                IsDead = true;
                OnDied?.Invoke(attacker);
                if (destroyOnDeath)
                    Destroy(gameObject, destroyDelay);
            }
        }
    }
}
