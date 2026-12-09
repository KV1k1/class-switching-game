using System.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "Skills/Sword Swirl")]
public class SwordSwirlSkill : Skill
{
    public float damage = 15f;
    public float radius = 4f;
    public int ticks = 3;
    public float tickDelay = 0.15f;

    public override IEnumerator Use(PlayerLoadout user)
    {
        ClassData weaponClass = user.CurrentClass;
        for (int i = 0; i < ticks; i++)
        {
            Vector3 pos = user.transform.position;
            CombatAudio.Play(CombatCue.Whirl, user.transform.position, 0.49f, 0.06f, centered: true);
            SkillUtil.DamageSphere(pos, radius, damage, user.gameObject, weaponClass: weaponClass);
            SkillUtil.FlashDisc(pos, radius, new Color(1f, 0.5f, 0f), tickDelay);
            yield return new WaitForSeconds(tickDelay);
        }
    }
}
