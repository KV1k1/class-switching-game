using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))] // REQUIRED: Unity requires a Rigidbody for OnTriggerEnter to detect collisions
public class VfxProjectile : MonoBehaviour
{
    public float speed = 14f;
    public float damage = 12f;
    public float aoeRadius = 1.5f;
    public float lifetime = 3f;
    public GameObject explosionVfxPrefab;

    GameObject caster;
    ClassData weaponClass;
    bool hasExploded;
    SphereCollider hitSphere;
    readonly Collider[] overlappingHits = new Collider[16];
    readonly RaycastHit[] travelHits = new RaycastHit[16];

    public void Init(GameObject owner, float customDamage = -1f, float customSpeed = -1f, ClassData sourceClass = null)
    {
        caster = owner;
        weaponClass = sourceClass != null ? sourceClass : owner?.GetComponent<PlayerLoadout>()?.CurrentClass;
        if (customDamage > 0) damage = customDamage;
        if (customSpeed > 0) speed = customSpeed;

        // Configure Rigidbody so physics triggers fire without gravity physics interfering
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // Ensure collider is set to trigger
        hitSphere = GetComponent<SphereCollider>();
        hitSphere.isTrigger = true;

        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        if (hasExploded || hitSphere == null) return;
        float distance = speed * Time.deltaTime;
        Vector3 origin = transform.TransformPoint(hitSphere.center);
        Vector3 scale = transform.lossyScale;
        float radius = hitSphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        int overlapping = Physics.OverlapSphereNonAlloc(origin, radius, overlappingHits,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < overlapping; i++)
        {
            if (!TryGetImpact(overlappingHits[i], out Health target)) continue;
            TriggerExplosion(transform.position, target);
            return;
        }

        int count = Physics.SphereCastNonAlloc(origin, radius, transform.forward, travelHits, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        float nearest = float.PositiveInfinity;
        Collider obstacle = null;
        Health enemy = null;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = travelHits[i];
            if (hit.distance >= nearest || !TryGetImpact(hit.collider, out Health target)) continue;
            nearest = hit.distance;
            obstacle = hit.collider;
            enemy = target;
        }

        if (obstacle != null) TriggerExplosion(transform.position + transform.forward * nearest, enemy);
        else transform.position += transform.forward * distance;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!hasExploded && TryGetImpact(other, out Health enemy))
            TriggerExplosion(transform.position, enemy);
    }

    bool TryGetImpact(Collider other, out Health enemy)
    {
        enemy = null;
        if (other == null || other.transform.IsChildOf(transform)) return false;
        if (caster != null && other.transform.IsChildOf(caster.transform)) return false;
        if (other.CompareTag("Environment")) return true;
        enemy = other.GetComponentInParent<Health>();
        return enemy != null && !enemy.IsDead && !enemy.CompareTag("Player");
    }

    void TriggerExplosion(Vector3 impactPos, Health directHit)
    {
        hasExploded = true;
        CombatAudio.Play(CombatCue.FireImpact, impactPos, 0.49f, 0.12f, priority: 145);

        // Spawn Explosion VFX
        if (explosionVfxPrefab != null)
        {
            GameObject explosion = Instantiate(explosionVfxPrefab, impactPos, Quaternion.identity);
            Destroy(explosion, 3f);
        }

        // Apply Damage if hitting an enemy
        if (directHit != null)
        {
            SkillUtil.DamageSphere(impactPos, aoeRadius, damage, caster, directHit: directHit, weaponClass: weaponClass);

            if (VfxJuice.Instance != null)
            {
                VfxJuice.Instance.ShakeCamera(0.15f, 0.25f);
            }
        }

        Destroy(gameObject);
    }
}
