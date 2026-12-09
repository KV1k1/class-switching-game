using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10)]
public sealed class WinterExpedition : MonoBehaviour
{
    static readonly Vector3 Camp = new Vector3(0f, 0f, -23f);
    static readonly Vector3 Arena = new Vector3(0f, 0f, 27f);
    static readonly Vector3[] SupplySites =
    {
        new Vector3(-23f, 0f, -12f), new Vector3(24f, 0f, 0f), new Vector3(-20f, 0f, 18f)
    };
    static readonly string[] SupplyNames = { "Smithing Hammer", "Iron Tongs", "Forge Coal" };
    enum Stage { Meet, Collect, Deliver, Fight, Return }
    Stage stage;
    ExpeditionAssets assets;
    Transform player, smith;
    Animator smithAnimator;
    Health playerHealth;
    readonly GameObject[] supplies = new GameObject[SupplySites.Length];
    readonly List<Health> wolves = new List<Health>();
    int collected;
    float nextWolf;
    string supplyPrompt;

    void Start()
    {
        assets = ExpeditionAssets.Load();
        GameObject hero = GameObject.FindGameObjectWithTag("Player");
        if (assets == null || hero == null)
        {
            Debug.LogError("Frostpine Pass needs the ExpeditionAssets catalog and a player.");
            enabled = false;
            return;
        }

        player = hero.transform;
        playerHealth = hero.GetComponent<Health>();
        BuildMap();
        ShowObjective("Follow the lanterns to the Blacksmith's camp.");
        nextWolf = Time.time + 7f;
    }

    void BuildMap()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.58f, 0.72f, 0.79f);
        RenderSettings.fogStartDistance = 29f;
        RenderSettings.fogEndDistance = 98f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.66f, 0.74f, 0.83f);
        if (GameObject.Find("Directional Light")?.GetComponent<Light>() is Light sun)
        {
            sun.color = new Color(0.94f, 0.97f, 1f);
            sun.intensity = 1.08f;
            sun.transform.rotation = Quaternion.Euler(49f, -39f, 0f);
        }

        Vector3[] spine = { new Vector3(0f, 0f, -45f), new Vector3(-1.5f, 0f, -33f), Camp,
            new Vector3(3f, 0f, -14f), new Vector3(1f, 0f, -2f), new Vector3(-2f, 0f, 12f), Arena };
        Vector3[] west = { Camp, new Vector3(-11f, 0f, -19f), SupplySites[0],
            new Vector3(-27f, 0f, 1f), SupplySites[2], new Vector3(-10f, 0f, 25f), Arena };
        Vector3[] east = { Camp, new Vector3(12f, 0f, -17f), new Vector3(17f, 0f, -11f),
            new Vector3(18f, 0f, -5.3f), new Vector3(21.65f, 0f, -6.05f), new Vector3(24f, 0f, -6.6f),
            SupplySites[1], new Vector3(19f, 0f, 9f),
            new Vector3(12f, 0f, 19f), Arena };
        Color packed = new Color(0.74f, 0.78f, 0.79f);
        var surface = new LandscapeSurface(70f, new Color(0.78f, 0.85f, 0.9f), new Color(0.97f, 0.98f, 0.97f));
        surface.AddTrail(spine, 1.45f, packed);
        surface.AddTrail(west, 0.95f, packed);
        surface.AddTrail(east, 0.95f, packed);
        surface.AddClearing(Camp + new Vector3(3.2f, 0f, -0.75f), 4f, new Color(0.75f, 0.75f, 0.72f));
        foreach (Vector3 site in SupplySites) surface.AddClearing(site, 2.1f, packed);
        Color inlet = new Color(0.53f, 0.73f, 0.81f);
        surface.AddTrail(new[] { new Vector3(29f, 0f, -2f), new Vector3(24f, 0f, -4.4f),
            new Vector3(21.3f, 0f, -6.6f), new Vector3(22.8f, 0f, -9.5f),
            new Vector3(25.1f, 0f, -12.1f) }, 1f, inlet);
        surface.AddClearing(Arena, 10.5f, new Color(0.76f, 0.85f, 0.89f));
        surface.Apply(GameObject.Find("ground")?.GetComponent<Renderer>(), transform);

        BuildLandmarks();

        Vector3[] signs = { new Vector3(2.8f, 0f, -39f), new Vector3(-2.8f, 0f, -30f),
            new Vector3(3.1f, 0f, -20f), new Vector3(-3f, 0f, -8f), new Vector3(4f, 0f, 7f),
            new Vector3(-3f, 0f, 16f), SupplySites[0] + Vector3.right * 2f,
            SupplySites[1] - Vector3.right * 2f, SupplySites[2] + Vector3.right * 2f };
        foreach (Vector3 sign in signs)
        {
            float yaw = sign.x < 0f ? 180f : 0f;
            Place(assets.lantern, sign, yaw, 1.95f);
            AddWarmLight(transform, sign + Vector3.up * 1.9f);
        }

        var random = new System.Random(214);
        Vector3[] groves = {
            new Vector3(-9f, 0f, -39f), new Vector3(9f, 0f, -39f),
            new Vector3(-10f, 0f, -29f), new Vector3(13f, 0f, -31f),
            new Vector3(-32f, 0f, -24f), new Vector3(27f, 0f, -21f),
            new Vector3(-13f, 0f, -10f), new Vector3(11f, 0f, -7f),
            new Vector3(-37f, 0f, 6f), new Vector3(39f, 0f, -10f),
            new Vector3(-11f, 0f, 10f), new Vector3(10f, 0f, 4f),
            new Vector3(-32f, 0f, 33f), new Vector3(26f, 0f, 27f),
            new Vector3(-15f, 0f, 37f), new Vector3(14f, 0f, 37f)
        };
        foreach (Vector3 grove in groves)
        {
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 137.5f * Mathf.Deg2Rad;
                float radius = 1.7f * Mathf.Sqrt(i);
                Vector3 point = grove + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                if (NearTrail(point, spine, 3.8f) || NearTrail(point, west, 3.1f) ||
                    NearTrail(point, east, 3.1f) || Vector3.Distance(point, Arena) < 15f ||
                    Vector3.Distance(point, Camp) < 8f || NearSite(point)) continue;

                // Logs and frost clusters belong near the ground in the groves.
                GameObject[] palette = i < 5 ? assets.pines : i % 4 == 0 ? assets.rocks : assets.undergrowth;
                float height = palette == assets.pines ? 3.1f + (float)random.NextDouble() * 2.7f :
                    palette == assets.rocks ? 0.48f + (float)random.NextDouble() * 0.55f :
                    0.13f + (float)random.NextDouble() * 0.23f;
                Place(palette[random.Next(palette.Length)], point, random.Next(360), height);
            }
        }
        for (int i = 0; i < spine.Length - 1; i++)
        {
            Vector3 segment = spine[i + 1] - spine[i];
            Vector3 verge = Vector3.Cross(Vector3.up, segment.normalized);
            for (int j = 0; j < 5; j++)
            {
                float fraction = (j + 0.55f) / 5f;
                float offset = (j % 2 == 0 ? 1f : -1f) * (2.1f + (float)random.NextDouble() * 1.3f);
                Vector3 point = spine[i] + segment * fraction + verge * offset;
                if (Vector3.Distance(point, Camp) < 7f || Vector3.Distance(point, Arena) < 11f) continue;
                Place(assets.undergrowth[j % 2 == 0 ? 1 : 3], point, random.Next(360),
                    0.19f + (float)random.NextDouble() * 0.25f);
            }
        }
        BuildTreeline(random);
        AddSnow();
        GameObject actor = ExpeditionAssets.Place(assets.blacksmith, transform, Camp + new Vector3(3f, 0f, -1.5f),
            245f, NpcInteraction.ModelHeight, assets.blacksmithMaterial);
        smith = actor.transform;
        actor.name = BlacksmithWorkshop.DisplayName;
        smithAnimator = SetAnimator(actor, assets.blacksmithAnimator);
        NpcInteraction.Configure(smith, player, BlacksmithWorkshop.DisplayName, Camp.y, GetSmithPrompt, InteractWithSmith);
    }

    void BuildLandmarks()
    {
        Place(assets.signpost, new Vector3(2.7f, 0f, -43f), 20f, 1.8f);
        Place(assets.shelter, Camp + new Vector3(5.5f, 0f, 3.2f), 180f, 3.1f);
        BlacksmithWorkshop.BuildCampfire(assets, transform, Camp + new Vector3(5.2f, 0f, -3.4f), 0.33f);
        Place(assets.winterBench, Camp + new Vector3(7.5f, 0f, -3.5f), 90f, 0.8f);
        Place(assets.firewood, Camp + new Vector3(8.4f, 0f, 1.8f), 5f, 0.66f);
        Place(assets.lowFence, Camp + new Vector3(8f, 0f, 4.6f), 0f, 0.9f);
        VillageProp(assets.wagon, Camp + new Vector3(-5.3f, 0f, 3.15f), 35f, 1.65f);
        VillageProp(assets.supplyCrate, Camp + new Vector3(-3.1f, 0f, 3.7f), -20f, 0.57f);
        VillageProp(assets.workshopBarrel, Camp + new Vector3(-5.1f, 0f, 5.1f), 0f, 0.7f);
        VillageProp(assets.woodenFence, Camp + new Vector3(-6.3f, 0f, 5.9f), 0f, 0.9f);
        Place(assets.snowyHill, Camp + new Vector3(13.5f, -0.35f, 5f), 35f, 2f);
        Place(assets.snowbank, Camp + new Vector3(9.2f, -0.1f, -3.4f), 40f, 0.46f);

        Vector3 pine = SupplySites[0];
        Place(assets.ancientPine, pine + new Vector3(-6f, 0f, -1.5f), 0f, 7.8f);
        Place(assets.snowbank, pine + new Vector3(-3.1f, 0f, 3.5f), 140f, 0.55f);
        Place(assets.lowFence, pine + new Vector3(1f, 0f, -3.2f), 25f, 0.95f);
        VillageProp(assets.supplyCrate, pine + new Vector3(-2.2f, 0f, -1.9f), 30f, 0.55f);
        Place(assets.firewood, pine + new Vector3(-2.9f, 0f, -3.3f), 60f, 0.49f);
        Place(assets.snowyHill, pine + new Vector3(-13f, -0.35f, 0f), 30f, 1.7f);

        BuildFrozenPond();

        Vector3 outpost = SupplySites[2];
        Place(assets.icyCliff, outpost + new Vector3(-9.2f, -0.25f, 6.9f), 120f, 5.3f);
        Place(assets.icyCliff, outpost + new Vector3(-5.4f, -0.25f, 9.3f), 57f, 4.4f);
        Place(assets.rocks[0], outpost + new Vector3(-7.3f, -0.22f, 3.4f), 10f, 1.45f);
        Place(assets.shelter, outpost + new Vector3(-4f, 0f, 4.6f), 155f, 2.55f);
        Place(assets.undergrowth[4], outpost + new Vector3(-6.5f, 0f, 1.7f), 15f, 0.56f);
        BlacksmithWorkshop.BuildCampfire(assets, transform, outpost + new Vector3(1.7f, 0f, 3.4f), 0.29f);
        VillageProp(assets.worktable, outpost + new Vector3(-2.3f, 0f, 2.15f), 30f, 0.76f);
        VillageProp(assets.supplyCrate, outpost + new Vector3(-4.4f, 0f, 1.7f), -10f, 0.57f);
        VillageProp(assets.workshopBarrel, outpost + new Vector3(-1.85f, 0f, 4.65f), 0f, 0.72f);

        Place(assets.iceArch, Arena + new Vector3(0f, 0f, 10.3f), 0f, 5.5f);
        Place(assets.icyCliff, Arena + new Vector3(-6.5f, -0.4f, 12.8f), 28f, 5.3f);
        Place(assets.icyCliff, Arena + new Vector3(-12f, -0.38f, 8f), -35f, 3.1f);
        Place(assets.icyCliff, Arena + new Vector3(8.8f, -0.5f, 13.8f), -25f, 6.2f);
        Place(assets.rocks[0], Arena + new Vector3(13f, -0.2f, 6f), 40f, 1.9f);
        Place(assets.rocks[1], Arena + new Vector3(-12f, -0.12f, 3.1f), -80f, 1.14f);
        Place(assets.snowyHill, Arena + new Vector3(-9f, -0.5f, 8.7f), 45f, 0.9f);
        Place(assets.snowbank, Arena + new Vector3(10f, -0.06f, -6f), 25f, 0.48f);
        Place(assets.brokenIce, Arena + new Vector3(-4.3f, -0.05f, 8.2f), 30f, 0.36f);
        Material ridge = MakeMaterial(new Color(0.47f, 0.59f, 0.68f), "Universal Render Pipeline/Lit");
        VillageProp(assets.mountain, new Vector3(-28f, -5f, 71f), 25f, 17f, ridge);
        VillageProp(assets.mountain, new Vector3(3f, -5f, 74f), 92f, 20f, ridge);
        VillageProp(assets.mountain, new Vector3(31f, -5f, 69f), 175f, 16f, ridge);
    }

    void BuildFrozenPond()
    {
        Place(assets.pond, new Vector3(30f, -0.12f, 0.2f), -15f, 0.69f);
        Vector3 crossing = new Vector3(21.65f, 0f, -6.05f);
        Place(assets.footbridge, crossing - Vector3.up * 0.07f, 12f, 0.67f);
        var deck = new GameObject("Footbridge walkable deck");
        deck.transform.SetParent(transform, false);
        deck.transform.SetPositionAndRotation(crossing + Vector3.up * 0.06f, Quaternion.Euler(0f, 12f, 0f));
        deck.AddComponent<BoxCollider>().size = new Vector3(3.15f, 0.18f, 1.25f);
        Place(assets.waterfall, new Vector3(35f, -0.45f, 4.2f), 270f, 6.1f);
        Place(assets.icyCliff, new Vector3(39f, -0.65f, 4.7f), 90f, 4.8f);
        Place(assets.icyCliff, new Vector3(35.9f, -0.55f, 8.4f), 40f, 3.9f);
        Place(assets.brokenIce, new Vector3(26.55f, -0.05f, -3.1f), 25f, 0.31f);
        Place(assets.brokenIce, new Vector3(23.6f, -0.07f, -5.2f), 70f, 0.22f);
        Place(assets.rocks[1], new Vector3(28.7f, -0.2f, 5.7f), 35f, 0.96f);
        Place(assets.winterBench, new Vector3(23f, 0f, 3.4f), 115f, 0.62f);
        Place(assets.winterReeds, new Vector3(25.5f, -0.04f, 2.5f), 15f, 0.57f);
        Place(assets.winterReeds, new Vector3(31f, -0.07f, -4.4f), 90f, 0.43f);
        Place(assets.winterReeds, new Vector3(22.3f, -0.04f, -8.7f), 58f, 0.46f);
    }

    void VillageProp(GameObject prefab, Vector3 position, float yaw, float height, Material material = null)
    {
        if (prefab != null) ExpeditionAssets.Place(prefab, transform, position, yaw, height, material);
    }

    void BuildTreeline(System.Random random)
    {
        GameObject edge = new GameObject("Frostpine perimeter treeline");
        edge.transform.SetParent(transform, false);
        for (int i = 0; i < 4; i++)
        {
            GameObject wall = new GameObject("Frostpine boundary");
            wall.transform.SetParent(edge.transform);
            wall.transform.rotation = Quaternion.Euler(0f, i * 90f, 0f);
            wall.transform.position = wall.transform.forward * 53f + Vector3.up * 4f;
            wall.AddComponent<BoxCollider>().size = new Vector3(108f, 8f, 1f);
            for (int row = 0; row < 2; row++)
            {
                for (int j = 0; j < 20; j++)
                {
                    float along = -52f + 5.35f * j + row * 2.6f;
                    float depth = 52.3f + row * 4.6f + (float)random.NextDouble() * 1.2f;
                    Vector3 point = wall.transform.forward * depth + wall.transform.right * along;
                    GameObject pine = assets.pines[random.Next(4)];
                    ExpeditionAssets.PlaceWinterProp(pine, edge.transform, point, random.Next(360),
                        5.3f + (float)random.NextDouble() * 3f);
                }
            }
        }
    }

    bool NearSite(Vector3 point)
    {
        foreach (Vector3 site in SupplySites)
            if (Vector3.Distance(point, site) < 9f) return true;
        return false;
    }

    static bool NearTrail(Vector3 point, Vector3[] trail, float clearance)
    {
        for (int i = 1; i < trail.Length; i++)
        {
            Vector3 segment = trail[i] - trail[i - 1];
            float t = Mathf.Clamp01(Vector3.Dot(point - trail[i - 1], segment) / segment.sqrMagnitude);
            if ((point - (trail[i - 1] + t * segment)).sqrMagnitude < clearance * clearance) return true;
        }
        return false;
    }

    void AddSnow()
    {
        GameObject snow = new GameObject("Falling snow");
        snow.transform.SetParent(player, false);
        snow.transform.position = player.position + Vector3.up * 10f;
        ParticleSystem flakes = snow.AddComponent<ParticleSystem>();
        var main = flakes.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(0.9f, 0.97f, 1f, 0.85f);
        main.startSpeed = 1.1f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
        main.startLifetime = 7f;
        main.gravityModifier = 0.15f;
        main.maxParticles = 700;
        var emission = flakes.emission;
        emission.rateOverTime = 64f;
        var shape = flakes.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(32f, 0.5f, 32f);
        Material flakesMaterial = MakeMaterial(Color.white, "Sprites/Default");
        flakesMaterial.mainTexture = Fx.SoftTex;
        snow.GetComponent<ParticleSystemRenderer>().sharedMaterial = flakesMaterial;
        flakes.Play();
    }

    static Material MakeMaterial(Color color, string shaderName)
    {
        Material material = new Material(Shader.Find(shaderName) ?? Shader.Find("Unlit/Color"));
        material.color = color;
        return material;
    }

    void Update()
    {
        if (player == null || (playerHealth != null && playerHealth.IsDead) || Time.timeScale <= 0f) return;
        UpdateSupplyInteraction();
        if (stage == Stage.Return || Time.time < nextWolf) return;

        wolves.RemoveAll(wolf => wolf == null || wolf.IsDead);
        nextWolf = Time.time + (stage == Stage.Fight ? 6f : 2.6f);
        if (wolves.Count < (stage == Stage.Fight ? 3 : 8)) SpawnWolf();
    }

    string GetSmithPrompt()
    {
        if (stage == Stage.Meet || stage == Stage.Deliver)
            return NpcInteraction.SpeakPrompt(BlacksmithWorkshop.DisplayName);
        return null;
    }

    void InteractWithSmith()
    {
        if (stage == Stage.Meet)
        {
            GameUI.Instance.ShowQuestOffer(BlacksmithWorkshop.DisplayName, "Recover the Smithing Tools",
                "Find the hammer by the ancient pine, the tongs by the frozen pond, and the coal at the timber outpost. Bring them back to camp.", () =>
            {
                FacePlayerAndGreet(smith, player, smithAnimator);
                AcceptQuest();
            });
        }
        else if (stage == Stage.Deliver)
        {
            FacePlayerAndGreet(smith, player, smithAnimator);
            StartBoss();
        }
    }

    void UpdateSupplyInteraction()
    {
        if (stage == Stage.Collect)
        {
            for (int i = 0; i < supplies.Length; i++)
            {
                if (supplies[i] == null || !Near(SupplySites[i], 2.8f)) continue;
                supplyPrompt = "Press E to collect " + SupplyNames[i];
                GameUI.Instance?.SetPickupPrompt(supplyPrompt);
                if (Input.GetKeyDown(KeyCode.E)) Collect(i);
                return;
            }
        }
        ClearPrompt();
    }

    void AcceptQuest()
    {
        stage = Stage.Collect;
        GameUI.Instance?.ShowThoughtBubble(smith,
            "My tools are scattered by the ancient pine, frozen pond, and timber outpost. Bring them back. Then we can draw out the Guardian.", 10f);
        GameObject[] props = { assets.hammer, assets.tongs, assets.coal };
        for (int i = 0; i < supplies.Length; i++)
        {
            GameObject pickup = new GameObject(SupplyNames[i]);
            pickup.transform.SetParent(transform);
            pickup.transform.position = SupplySites[i];
            ExpeditionAssets.Place(props[i], pickup.transform, SupplySites[i] + Vector3.up * 0.35f, 30f, 0.36f);
            AddWarmLight(pickup.transform, SupplySites[i] + Vector3.up * 0.9f);
            GameUI.Instance?.ShowNameplate(pickup.transform, SupplyNames[i], 1.45f);
            supplies[i] = pickup;
        }
        UpdateCollectionObjective();
    }

    void Collect(int index)
    {
        Destroy(supplies[index]);
        supplies[index] = null;
        collected++;
        ClearPrompt();
        if (collected == supplies.Length)
        {
            stage = Stage.Deliver;
            ShowObjective("Tools recovered. Return to the Blacksmith's camp.");
        }
        else UpdateCollectionObjective();
    }

    void UpdateCollectionObjective()
    {
        ShowObjective($"Recover the Blacksmith's tools ({collected}/{supplies.Length}) | Pine, pond, outpost");
    }

    void SpawnWolf()
    {
        Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
        Vector3 position = player.position + new Vector3(direction.x, 0f, direction.y) * 13f;
        position.x = Mathf.Clamp(position.x, -50f, 50f);
        position.z = Mathf.Clamp(position.z, -50f, 50f);
        position.y = 0f;
        if (Near(position, 7f)) return;
        GameObject root = CreateCombatant("Frost Wolf", position, 38f, 5, 1, 0.68f, 1.45f);
        CapsuleCollider torso = root.GetComponent<CapsuleCollider>();
        torso.direction = 2;
        torso.height = 2.65f;
        torso.center = new Vector3(0f, 0.68f, 0.05f);
        GameObject model = ExpeditionAssets.Place(assets.wolf, root.transform, position, 0f, 1.45f);
        SetAnimator(model, assets.wolfAnimator);
        EnemyChase chase = root.AddComponent<EnemyChase>();
        chase.UsesWolfAudio = true;
        chase.speed = 3.6f;
        chase.attackDamage = 6f;
        chase.attackRange = 1.8f;
        chase.attackHeight = 0.85f;
        chase.idleState = "BattleIdle";
        chase.animationBlend = 0.18f;
        if (assets.wolfAttackClip != null)
        {
            float duration = assets.wolfAttackClip.length / ExpeditionAssets.WolfAttackPlaybackSpeed;
            chase.windup = duration * 0.25f;
            chase.recover = duration - chase.windup;
        }
        chase.deathLinger = 1.7f;
        root.GetComponent<HitFeedback>().flashOnHit = true;
        wolves.Add(root.GetComponent<Health>());
    }

    void StartBoss()
    {
        stage = Stage.Fight;
        ClearPrompt();
        GameUI.Instance?.ShowThoughtBubble(smith, "That roar came from the ice arch. I'll wait here until the way is clear.");
        ShowObjective("Defeat the Frostbound Guardian near the ice arch.");
        GameObject root = CreateCombatant("Frostbound Guardian", Arena, 465f, 100, 25, 1.65f, 4.8f);
        // Golem2's sculpt and attack clips face local -X, while the AI steers along +Z.
        GameObject model = ExpeditionAssets.Place(assets.golem, root.transform, Arena, 90f, 5.2f);
        Animator animator = SetAnimator(model, assets.golemAnimator);
        root.AddComponent<FrostGolem>().Begin(player, animator, Complete);
    }

    void Complete()
    {
        if (stage != Stage.Fight || playerHealth.IsDead) return;
        stage = Stage.Return;
        foreach (Health wolf in wolves)
            if (wolf != null && !wolf.IsDead) Destroy(wolf.gameObject);

        GameProgression.RecruitBlacksmith();
        ExpeditionRunLog report = GameProgression.FinishRunLog(true);
        PlayerLoadout loadout = player.GetComponent<PlayerLoadout>();
        PlayerExperience xp = player.GetComponent<PlayerExperience>();
        report.memoryShardsBanked = GameProgression.SaveCompletedRun(loadout,
            xp != null ? xp.currentLevel : 1);
        Vector3 exit = Arena + new Vector3(0f, 0f, -5f);
        WorldPortal.SpawnHubReturn(exit);
        smith.position = exit + Vector3.right * 4.5f + Vector3.up * (smith.position.y - Camp.y);
        ShowObjective("Return to the sanctuary through the portal by the ice arch.");
        GameUI.Instance?.ShowExpeditionReport(report, "The Blacksmith is waiting beside the return portal.");
    }

    GameObject CreateCombatant(string actorName, Vector3 position, float hp, int xp, int shards, float radius, float height)
    {
        GameObject actor = new GameObject(actorName);
        actor.SetActive(false);
        actor.tag = "Enemy";
        actor.transform.SetParent(transform);
        actor.transform.position = position;
        Health health = actor.AddComponent<Health>();
        health.maxHealth = hp;
        health.experienceReward = xp;
        health.masteryResourceReward = shards;
        health.destroyOnDeath = false;
        CapsuleCollider hitbox = actor.AddComponent<CapsuleCollider>();
        hitbox.radius = radius;
        hitbox.height = height;
        hitbox.center = Vector3.up * (height * 0.5f);
        actor.SetActive(true);
        return actor;
    }

    public static Animator SetAnimator(GameObject actor, RuntimeAnimatorController controller)
    {
        Animator animator = actor.GetComponentInChildren<Animator>();
        if (animator == null) animator = actor.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        return animator;
    }

    public static void FacePlayerAndGreet(Transform npc, Transform player, Animator animator)
    {
        Vector3 direction = player.position - npc.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f) npc.forward = direction.normalized;
        animator.CrossFadeInFixedTime("Greet", 0.12f, 0, 0f);
    }

    public static void AddWarmLight(Transform parent, Vector3 position)
    {
        Light light = new GameObject("Warm lantern glow").AddComponent<Light>();
        light.transform.SetParent(parent);
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = new Color(1f, 0.69f, 0.36f);
        light.range = 6.5f;
        light.intensity = 2.8f;
    }

    void Place(GameObject prefab, Vector3 point, float yaw, float height)
    {
        ExpeditionAssets.PlaceWinterProp(prefab, transform, point, yaw, height);
    }

    bool Near(Vector3 position, float range)
    {
        Vector3 delta = player.position - position;
        delta.y = 0f;
        return delta.sqrMagnitude <= range * range;
    }

    void ClearPrompt()
    {
        if (supplyPrompt != null) GameUI.Instance?.ClearPickupPrompt(supplyPrompt);
        supplyPrompt = null;
    }

    static void ShowObjective(string text) => GameUI.Instance?.SetExpeditionObjective(text);
}
