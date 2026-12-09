using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class EnemyChase : MonoBehaviour
{
    public float speed = 3f;
    public float attackRange = 1.8f;
    public float attackHeight = 1.15f;
    public float attackDamage = 8f;
    public float windup = 0.4f;          // warning time before the hit lands
    public float recover = 0.5f;         // pause after the hit so the animation can finish
    public float attackCooldown = 1.2f;
    public float deathLinger = 2f;       // how long the body stays after dying
    public string runState = "Run";
    public string attackState = "Attack";
    public string deathState = "Death";
    public string idleState = "Idle";
    public float animationBlend = 0.1f;
    internal bool UsesWolfAudio { get; set; }

    Transform player;
    CharacterController playerController;
    Health playerHealth;
    Health health;
    Collider[] hitboxes;
    Renderer[] rends;
    Color[] originals;
    Animator anim;
    float nextAttack;
    bool attacking;
    bool frozen;
    Coroutine attackRoutine;
    Coroutine freezeRoutine;
    string visualState;

    void Awake()
    {
        health = GetComponent<Health>();
        health.destroyOnDeath = false;   // we play the death animation first
        hitboxes = GetComponentsInChildren<Collider>();
    }

    void OnEnable()  { Health.AnyDied += OnAnyDied; }
    void OnDisable() { Health.AnyDied -= OnAnyDied; }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<Health>();
            playerController = p.GetComponent<CharacterController>();
            if (playerController != null)
            {
                foreach (Collider hitbox in hitboxes)
                    Physics.IgnoreCollision(hitbox, playerController);
            }
        }

        anim = GetComponentInChildren<Animator>();
        rends = GetComponentsInChildren<Renderer>();
        originals = new Color[rends.Length];
        for (int i = 0; i < rends.Length; i++) originals[i] = rends[i].material.color;

        Play(runState);
    }

    void Update()
    {
        if (health.IsDead || playerHealth == null || playerHealth.IsDead || attacking || frozen) return;

        Vector3 offset = FacePlayer();
        float distance = offset.magnitude;
        if (distance <= attackRange && IsPlayerAtAttackHeight() && Time.time >= nextAttack)
        {
            attackRoutine = StartCoroutine(Attack());
            return;
        }

        float step = Mathf.Min(speed * Time.deltaTime, distance - attackRange * 0.95f);
        if (step > 0f)
        {
            transform.position += offset * (step / distance);
            Play(runState);
        }
        else
            Play(idleState);
    }

    Vector3 FacePlayer()
    {
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude > 0.000001f) transform.rotation = Quaternion.LookRotation(offset);
        return offset;
    }

    bool IsPlayerAtAttackHeight()
    {
        if (playerController == null)
            return Mathf.Abs(player.position.y - transform.position.y) <= attackHeight;

        Bounds body = playerController.bounds;
        return body.min.y <= transform.position.y + attackHeight && body.max.y >= transform.position.y;
    }

    IEnumerator Attack()
    {
        attacking = true;
        Play(attackState, true);
        CombatAudio.Play(UsesWolfAudio ? CombatCue.WolfAttack : CombatCue.ZombieAttack,
            transform.position, 0.63f, 0.16f, priority: 95);

        Tint(Color.yellow);                       // warning so the player can dodge
        yield return new WaitForSeconds(windup);
        Restore();

        if (playerHealth != null && !playerHealth.IsDead && IsPlayerAtAttackHeight())
        {
            Vector3 offset = player.position - transform.position;
            offset.y = 0f;
            float reach = attackRange + 0.35f;
            if (offset.sqrMagnitude <= reach * reach)
            {
                FacePlayer();
                playerHealth.TakeDamage(attackDamage);
            }
        }

        yield return new WaitForSeconds(recover);
        nextAttack = Time.time + attackCooldown;
        attacking = false;
        attackRoutine = null;
    }

    public void FreezeFor(float duration)
    {
        if (health == null || health.IsDead || duration <= 0f) return;

        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }
        attacking = false;

        if (freezeRoutine != null) StopCoroutine(freezeRoutine);
        freezeRoutine = StartCoroutine(FreezeRoutine(duration));
    }

    IEnumerator FreezeRoutine(float duration)
    {
        frozen = true;
        Tint(new Color(0.35f, 0.85f, 1f));
        if (anim != null) anim.speed = 0f;
        yield return new WaitForSeconds(duration);
        frozen = false;
        if (anim != null) anim.speed = 1f;
        Restore();
        visualState = null;
        freezeRoutine = null;
    }

    void OnAnyDied(Health who)
    {
        if (who != health) return;
        StopAllCoroutines();
        StartCoroutine(Die());
    }

    IEnumerator Die()
    {
        foreach (Collider hitbox in hitboxes) hitbox.enabled = false;
        if (anim != null) anim.speed = 1f;
        Restore();
        Play(deathState);
        CombatAudio.Play(UsesWolfAudio ? CombatCue.WolfDeath : CombatCue.ZombieDeath,
            transform.position, 0.56f, 0.16f, priority: 148);
        yield return new WaitForSeconds(deathLinger);
        Destroy(gameObject);
    }

    void Play(string state, bool restart = false)
    {
        if (anim == null || string.IsNullOrEmpty(state) || (!restart && visualState == state)) return;
        int stateHash = Animator.StringToHash(state);
        if (!anim.HasState(0, stateHash)) return;
        anim.CrossFadeInFixedTime(stateHash, animationBlend, 0, 0f);
        visualState = state;
    }

    void Tint(Color c)
    {
        foreach (Renderer r in rends) r.material.color = c;
    }

    void Restore()
    {
        for (int i = 0; i < rends.Length; i++) rends[i].material.color = originals[i];
    }
}
