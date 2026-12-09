using System.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "Skills/Mage/Fireblast")]
public class Fireblast : Skill
{
    public float speed = 16f;
    public float damage = 20f;
    public float aoeRadius = 3.5f;

    [Header("Visual Tuning")]
    public float fireballScale = 0.8f;     // EDIT THIS IN INSPECTOR (e.g., 0.8 = 80% size, 0.5 = half size)
    public GameObject explosionVfxPrefab; // Drag the explosion VFX specific to Fireblast here!

    public override IEnumerator Use(PlayerLoadout user)
    {
        if (vfxPrefab != null)
        {
            CombatAudio.Play(CombatCue.FireCast, user.transform.position, 0.60f, centered: true);
            Transform caster = user.transform;
            Vector3 direction = Vector3.ProjectOnPlane(caster.forward, Vector3.up).normalized;
            CharacterController body = user.GetComponent<CharacterController>();
            Vector3 spawnPos = caster.position + direction * 0.8f;
            // Launch just above the player's feet so the sweep reaches low enemies.
            spawnPos.y = body.bounds.min.y + 0.9f;
            GameObject fireball = Instantiate(vfxPrefab, spawnPos, Quaternion.LookRotation(direction));

            // 1. Scale ONLY this Fireblast clone
            fireball.transform.localScale = Vector3.one * fireballScale;

            // 2. Configure VfxProjectile properties for Fireblast
            VfxProjectile proj = fireball.GetComponent<VfxProjectile>();
            if (proj != null)
            {
                proj.Init(user.gameObject, damage, speed);
                proj.aoeRadius = aoeRadius;
                
                // Override explosion VFX to use Fireblast's dedicated explosion
                proj.explosionVfxPrefab = explosionVfxPrefab;
            }
        }

        yield break;
    }
}
