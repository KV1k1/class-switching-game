using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public class ArchivistNpcController : MonoBehaviour
{
    static ArchivistNpcController activeArchivist;
    public const string DisplayName = "The Archivist";
    const float WalkSpeed = 1.1f;
    const float PatrolRadius = 1.8f;

    Animator animator;
    AnimationClip idleClip;
    AnimationClip walkingClip;
    AnimationClip greetClip;
    AnimationPlayableOutput animationOutput;
    PlayableGraph animationGraph;
    AnimationClipPlayable currentClipPlayable;
    AnimationClip currentClip;
    bool currentClipLoops;
    Transform player;
    Vector3 patrolCenter;
    Vector3 patrolTarget;
    float nextPatrolTime;
    bool patrolEnabled;
    bool greeting;
    bool hubResident;

    public static ArchivistNpcController SpawnForFirstExpedition(Health playerHealth)
    {
        if (GameProgression.ArchivistRecruited || playerHealth == null) return null;
        ArchivistNpcController existing = FindExistingArchivist();
        if (existing != null) return existing;

        ArenaBuilder assets = Object.FindAnyObjectByType<ArenaBuilder>();
        if (!HasRequiredAssets(assets)) return null;

        Transform playerTransform = playerHealth.transform;
        Vector3 position = new Vector3(0f, 0f, 4f);
        Vector3 towardPlayer = playerTransform.position - position;
        towardPlayer.y = 0f;
        Quaternion facing = towardPlayer.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(towardPlayer.normalized)
            : Quaternion.identity;
        ArchivistNpcController npc = Spawn(assets, position, facing);
        npc.Configure(assets, playerTransform, false, false, true);
        return npc;
    }

    public static ArchivistNpcController SpawnForHub(Vector3 position)
    {
        ArchivistNpcController existing = FindExistingArchivist();
        if (existing != null)
        {
            existing.transform.position = position;
            AlignFeetToGround(existing.transform, position.y);
            existing.Configure(Object.FindAnyObjectByType<ArenaBuilder>(), FindPlayer(), true, false, true);
            return existing;
        }

        ArenaBuilder assets = Object.FindAnyObjectByType<ArenaBuilder>();
        if (!HasRequiredAssets(assets)) return null;

        ArchivistNpcController npc = Spawn(assets, position, Quaternion.identity);
        npc.Configure(assets, FindPlayer(), true, false, true);
        return npc;
    }

    public static ArchivistNpcController SpawnAtReturnPortal(Vector3 portalPosition, Transform playerTransform)
    {
        ArenaBuilder assets = Object.FindAnyObjectByType<ArenaBuilder>();
        if (!HasRequiredAssets(assets)) return null;

        Vector3 right = playerTransform != null ? playerTransform.right : Vector3.right;
        Vector3 position = portalPosition + right * 4f;
        position.y = 0f;
        Quaternion facing = playerTransform != null
            ? Quaternion.LookRotation(playerTransform.position - position)
            : Quaternion.identity;

        ArchivistNpcController npc = FindExistingArchivist();
        if (npc == null)
            npc = Spawn(assets, position, facing);
        else
        {
            npc.transform.position = position;
            npc.transform.rotation = facing;
            AlignFeetToGround(npc.transform, position.y);
        }
        npc.Configure(assets, playerTransform, false, true, false);
        return npc;
    }

    static ArchivistNpcController FindExistingArchivist()
    {
        if (activeArchivist != null) return activeArchivist;
        activeArchivist = Object.FindAnyObjectByType<ArchivistNpcController>();
        return activeArchivist;
    }

    static bool HasRequiredAssets(ArenaBuilder assets)
    {
        if (assets != null && assets.archivistPrefab != null && assets.archivistIdleClip != null &&
            assets.archivistWalkingClip != null && assets.archivistGreetClip != null)
            return true;

        Debug.LogError("Archivist prefab or animation clips are not assigned on ArenaBuilder.");
        return false;
    }

    static ArchivistNpcController Spawn(ArenaBuilder assets, Vector3 position, Quaternion rotation)
    {
        GameObject character = Object.Instantiate(assets.archivistPrefab, position, rotation);
        character.name = DisplayName;
        if (TryGetBodyBounds(character.transform, out Bounds body) && body.size.y > 0.001f)
            character.transform.localScale *= NpcInteraction.ModelHeight / body.size.y;
        AlignFeetToGround(character.transform, position.y);
        activeArchivist = character.AddComponent<ArchivistNpcController>();
        return activeArchivist;
    }

    static void AlignFeetToGround(Transform character, float groundHeight)
    {
        if (TryGetBodyBounds(character, out Bounds body))
            character.position += Vector3.up * (groundHeight - body.min.y);
    }

    static bool TryGetBodyBounds(Transform character, out Bounds body)
    {
        body = default;
        bool hasBounds = false;
        foreach (SkinnedMeshRenderer renderer in character.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!renderer.enabled) continue;
            if (hasBounds) body.Encapsulate(renderer.bounds);
            else body = renderer.bounds;
            hasBounds = true;
        }
        return hasBounds;
    }

    static Transform FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        return playerObject != null ? playerObject.transform : null;
    }

    void Configure(ArenaBuilder assets, Transform playerTransform, bool isHubResident,
        bool greetAtSpawn, bool canInteract)
    {
        if (animationGraph.IsValid()) animationGraph.Destroy();
        currentClipPlayable = default;
        currentClip = null;

        animator = GetComponentInChildren<Animator>();
        idleClip = assets.archivistIdleClip;
        walkingClip = assets.archivistWalkingClip;
        greetClip = assets.archivistGreetClip;
        player = playerTransform != null ? playerTransform : FindPlayer();
        patrolCenter = transform.position;
        patrolEnabled = !greetAtSpawn;
        hubResident = isHubResident;
        greeting = greetAtSpawn;

        if (animator != null)
        {
            animator.applyRootMotion = false;
            animationGraph = PlayableGraph.Create("Archivist Animation");
            animationGraph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            animationOutput = AnimationPlayableOutput.Create(animationGraph, "Archivist", animator);
        }

        NpcInteraction.Configure(transform, player, DisplayName, 0f, canInteract ? GetPrompt : null, Interact);
        if (greetAtSpawn)
        {
            greeting = true;
            PlayClip(greetClip, false);
        }
        else
        {
            PlayIdle();
            ChoosePatrolTarget();
        }
    }

    void Update()
    {
        if (currentClipLoops && currentClipPlayable.IsValid() && currentClip != null && currentClip.length > 0f &&
            currentClipPlayable.GetTime() >= currentClip.length)
        {
            currentClipPlayable.SetTime(currentClipPlayable.GetTime() % currentClip.length);
        }

        if (greeting && currentClipPlayable.IsValid() && currentClipPlayable.GetTime() >= greetClip.length)
        {
            greeting = false;
            PlayIdle();
        }

        if (patrolEnabled && !greeting)
            UpdatePatrol();

    }

    void UpdatePatrol()
    {
        Vector3 toTarget = patrolTarget - transform.position;
        toTarget.y = 0f;
        if (toTarget.magnitude > 0.15f)
        {
            transform.position = Vector3.MoveTowards(transform.position, patrolTarget, WalkSpeed * Time.deltaTime);
            if (toTarget.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(toTarget.normalized);
            if (currentClip != walkingClip) PlayClip(walkingClip, true);
        }
        else
        {
            if (currentClip != idleClip) PlayIdle();
            if (Time.time >= nextPatrolTime) ChoosePatrolTarget();
        }
    }

    void ChoosePatrolTarget()
    {
        Vector2 offset = Random.insideUnitCircle * (hubResident ? 0.9f : PatrolRadius);
        patrolTarget = patrolCenter + new Vector3(offset.x, 0f, offset.y);
        nextPatrolTime = Time.time + Random.Range(1.2f, 2.4f);
    }

    string GetPrompt() => hubResident ? "Press E to open the memory archive" : NpcInteraction.SpeakPrompt(DisplayName);

    void Interact()
    {
        if (GameUI.Instance == null) return;

        if (hubResident)
        {
            GameProgression.RegisterNpcMet(DisplayName);
            GameUI.Instance.OpenArchivistMenu();
            return;
        }

        if (!GameProgression.ArchivistQuestAccepted)
        {
            string objective = GameProgression.FirstBossDefeated
                ? "Clear the final wave and meet me at the return portal."
                : "Defeat the Guardian, clear the final wave, and meet me at the return portal.";
            GameUI.Instance.ShowQuestOffer(DisplayName, "Rescue the Archivist", objective, () =>
            {
                GameProgression.AcceptArchivistQuest();
                if (Object.FindAnyObjectByType<EnemySpawner>()?.WaitingForGuardian == true)
                    GameUI.Instance.SetExpeditionObjective(EnemySpawner.AwaitGuardianObjective);
                patrolEnabled = false;
                PlayIdle();
                GameUI.Instance.ShowThoughtBubble(transform, "I'll wait for you at the return portal.");
            });
            return;
        }

        string response = GameProgression.FirstBossDefeated
            ? "You defeated the Guardian. Finish the expedition and meet me at the return portal."
            : "Defeat the first boss. I will be waiting at the return portal.";
        GameUI.Instance.ShowThoughtBubble(transform, response);
    }

    void PlayIdle()
    {
        PlayClip(idleClip, true);
    }

    void PlayClip(AnimationClip clip, bool loop)
    {
        if (animator == null || clip == null || !animationGraph.IsValid()) return;

        AnimationClipPlayable next = AnimationClipPlayable.Create(animationGraph, clip);
        next.SetApplyFootIK(true);
        animationOutput.SetSourcePlayable(next);
        if (currentClipPlayable.IsValid()) currentClipPlayable.Destroy();
        currentClipPlayable = next;
        currentClip = clip;
        currentClipLoops = loop;
        if (!animationGraph.IsPlaying()) animationGraph.Play();
    }

    void OnDestroy()
    {
        if (activeArchivist == this) activeArchivist = null;
        if (animationGraph.IsValid()) animationGraph.Destroy();
    }
}
