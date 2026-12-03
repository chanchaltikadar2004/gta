using UnityEngine;

namespace GtaCity
{
    /// <summary>
    /// Raycast-stepped bullet projectile with visible glowing tracer and impact sparks.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private Vector3 _velocity;
        private float _damage;
        private GameObject _owner;
        private float _lifeTimer;

        public static void Spawn(Vector3 origin, Vector3 direction, float speed, float damage, GameObject owner, Color tracerColor)
        {
            var go = new GameObject("Bullet");
            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(direction);

            var mat = GameUtils.CreateEmissiveMaterial(tracerColor, tracerColor, 3.2f);
            GameUtils.CreatePart("Tracer", PrimitiveType.Cube, go.transform, Vector3.zero, new Vector3(0.05f, 0.05f, 0.45f), mat);

            var proj = go.AddComponent<Projectile>();
            proj._velocity = direction.normalized * speed;
            proj._damage = damage;
            proj._owner = owner;
            proj._lifeTimer = 1.6f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _lifeTimer -= dt;
            if (_lifeTimer <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 step = _velocity * dt;
            if (Physics.Raycast(transform.position, _velocity.normalized, out RaycastHit hit, step.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (_owner != null && hit.collider.transform.IsChildOf(_owner.transform))
                {
                    transform.position += step;
                    return;
                }

                var hp = hit.collider.GetComponentInParent<HealthSystem>();
                if (hp != null && hp.gameObject != _owner)
                {
                    hp.TakeDamage(_damage, _owner, _velocity.normalized);
                }

                SpawnHitSpark(hit.point, hit.normal);
                Destroy(gameObject);
                return;
            }

            transform.position += step;
        }

        private static void SpawnHitSpark(Vector3 pos, Vector3 normal)
        {
            var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "HitSpark";
            spark.transform.position = pos + normal * 0.04f;
            spark.transform.localScale = Vector3.one * 0.16f;
            Destroy(spark.GetComponent<Collider>());
            var r = spark.GetComponent<Renderer>();
            if (r != null)
                r.sharedMaterial = GameUtils.CreateEmissiveMaterial(Color.yellow, new Color(1f, 0.6f, 0.1f), 3f);
            Destroy(spark, 0.12f);
        }
    }
}
