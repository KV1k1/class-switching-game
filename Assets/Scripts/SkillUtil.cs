using System.Collections.Generic;
using UnityEngine;

public static class SkillUtil
{
    public static void DamageSphere(Vector3 center, float radius, float damage, GameObject ignore,
        bool targetPlayer = false, Health directHit = null, ClassData weaponClass = null)
    {
        PlayerLoadout attacker = !targetPlayer && ignore != null ? ignore.GetComponent<PlayerLoadout>() : null;
        if (attacker != null) damage = attacker.ScaleSkillDamage(damage, weaponClass);

        var damaged = new HashSet<Health>();
        if (directHit != null && directHit.gameObject != ignore && directHit.CompareTag("Player") == targetPlayer)
        {
            damaged.Add(directHit);
            directHit.TakeDamage(damage);
        }

        foreach (Collider hit in Physics.OverlapSphere(center, radius))
        {
            Health h = hit.GetComponentInParent<Health>();
            if (h == null || h.gameObject == ignore || h.CompareTag("Player") != targetPlayer) continue;
            if (damaged.Add(h)) h.TakeDamage(damage);
        }
    }

    public static void FlashDisc(Vector3 center, float radius, Color color, float duration)
    {
        bool warning = duration >= 0.5f;   // long = telegraph (stays full size), short = impact pop
        color.a = warning ? 0.6f : 0.85f;

        GameObject fx = Fx.MakeQuad(Fx.DiscTex, color,
            new Vector3(center.x, 0.12f, center.z),
            Quaternion.Euler(90f, 0f, 0f),
            radius * 2f);

        FxFade.Attach(fx, duration, warning ? 1f : 0.6f, 1f, warning ? 0.85f : 0f);
    }
}
