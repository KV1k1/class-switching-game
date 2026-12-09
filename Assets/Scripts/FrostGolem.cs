using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health))]
public sealed class FrostGolem : MonoBehaviour
{
    static readonly Color Ice = new Color(0.35f, 0.85f, 1f);
    Transform target;
    Animator animator;
    Health health;
    Action defeated;
    float nextAttack;
    bool attacking;
    bool engaged;
    bool trackingWindup;

    public void Begin(Transform player, Animator visualAnimator, Action onDefeated)
    {
        health = GetComponent<Health>();
        target = player;
        animator = visualAnimator;
        defeated = onDefeated;
        Health.AnyDied += OnDeath;
    }

    void OnDestroy() => Health.AnyDied -= OnDeath;

    void Update()
    {
        if (target == null || health == null || health.IsDead) return;
        Vector3 toPlayer = target.position - transform.position;
        toPlayer.y = 0f;
        if (attacking)
        {
            if (trackingWindup) Face(toPlayer);
            return;
        }
        if (!engaged)
        {
            if (toPlayer.sqrMagnitude > 21f * 21f) return;
            engaged = true;
            CombatAudio.Play(CombatCue.GolemWake, transform.position, 0.86f, priority: 36);
            nextAttack = Time.time + 1.4f;
            GameUI.Instance?.ShowBossBar("Frostbound Guardian", health);
            Play("Walk");
        }
        Face(toPlayer);
        if (toPlayer.sqrMagnitude > 4f * 4f)
            transform.position += toPlayer.normalized * (2.1f * Time.deltaTime);

        if (Time.time >= nextAttack)
            StartCoroutine(Attack(toPlayer.sqrMagnitude <= 6.5f * 6.5f));
    }

    void Face(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(direction), 420f * Time.deltaTime);
    }

    IEnumerator Attack(bool slam)
    {
        attacking = true;
        trackingWindup = slam;
        CombatAudio.Play(CombatCue.GolemWarning, transform.position, 0.74f, priority: 56);
        if (slam)
        {
            Play("Earthquake");
            Vector3 center = transform.position;
            SkillUtil.FlashDisc(center, 6f, Ice, 1.15f);
            yield return new WaitForSeconds(1.15f);
            trackingWindup = false;
            Impact(center, 6f, 24f);
        }
        else
        {
            Play("RockDrops");
            Vector3 center = target.position;
            center.y = 0f;
            Vector3[] strikes = { center, center + transform.right * 4.2f, center - transform.right * 4.2f };
            foreach (Vector3 strike in strikes) SkillUtil.FlashDisc(strike, 2f, Ice, 1.1f);
            yield return new WaitForSeconds(1.1f);
            foreach (Vector3 strike in strikes)
            {
                GameObject ice = ExpeditionAssets.PlaceWinterProp(ExpeditionAssets.Load().rocks[0], transform.parent,
                    strike, 0f, 1.4f);
                Destroy(ice, 1.2f);
                Impact(strike, 2f, 15f);
            }
        }
        yield return new WaitForSeconds(0.7f);
        Play("Walk");
        nextAttack = Time.time + 1.55f;
        attacking = false;
    }

    void Impact(Vector3 center, float radius, float damage)
    {
        CombatAudio.Play(CombatCue.GolemImpact, center, 0.84f, 0.12f, priority: 42);
        SkillUtil.DamageSphere(center, radius, damage, gameObject, true);
        SkillUtil.FlashDisc(center, radius, Color.white, 0.22f);
    }

    void OnDeath(Health dead)
    {
        if (dead != health) return;
        StopAllCoroutines();
        GetComponent<Collider>().enabled = false;
        if (engaged) GameUI.Instance?.HideBossBar();
        Play("Death");
        CombatAudio.Play(CombatCue.GolemDeath, transform.position, 0.85f, priority: 42);
        StartCoroutine(Finish());
    }

    IEnumerator Finish()
    {
        yield return new WaitForSeconds(1.8f);
        defeated?.Invoke();
    }

    void Play(string state)
    {
        if (animator != null) animator.CrossFadeInFixedTime(state, 0.12f);
    }
}
