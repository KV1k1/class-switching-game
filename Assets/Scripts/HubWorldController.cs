using UnityEngine;

public static class HubWorldController
{
    const string HubRootName = "Sanctuary Woodland";
    public static readonly Vector3 Arrival = new Vector3(0f, 1f, -8f);
    static readonly Vector3 ArchivistGlade = new Vector3(-7f, 0f, 2f);
    static readonly Vector3 ForgeYard = new Vector3(9f, 0f, 5f);
    static readonly Vector3 PinehollowGate = new Vector3(-5f, 0f, 20f);
    static readonly Vector3 FrostpineGate = new Vector3(5f, 0f, 20f);

    public static void Initialize(Health playerHealth)
    {
        foreach (EnemySpawner spawner in Object.FindObjectsByType<EnemySpawner>())
        {
            spawner.CancelInvoke();
            spawner.enabled = false;
        }

        foreach (BossAI boss in Object.FindObjectsByType<BossAI>())
            boss.gameObject.SetActive(false);

        foreach (EnemyChase enemy in Object.FindObjectsByType<EnemyChase>())
            enemy.gameObject.SetActive(false);

        if (playerHealth != null)
        {
            CharacterController controller = playerHealth.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            playerHealth.transform.position = Arrival;
            playerHealth.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            if (controller != null) controller.enabled = true;
        }

        BuildWoodlandClearing(playerHealth != null ? playerHealth.GetComponent<CharacterController>() : null);
        WorldPortal.SpawnToFirstMap(PinehollowGate);
        WorldPortal.SpawnToWinter(FrostpineGate);
        if (GameProgression.ArchivistRecruited)
            ArchivistNpcController.SpawnForHub(ArchivistGlade + Vector3.right * 0.6f);
        if (GameProgression.BlacksmithRecruited)
            BlacksmithWorkshop.Build(ForgeYard);
    }

    static void BuildWoodlandClearing(CharacterController traveller)
    {
        GameObject oldRoot = GameObject.Find(HubRootName);
        if (oldRoot != null) Object.Destroy(oldRoot);

        GameObject root = new GameObject(HubRootName);
        ExpeditionAssets assets = ExpeditionAssets.Load();
        SanctuaryIsland island = root.AddComponent<SanctuaryIsland>();
        Renderer ground = island.Build(GameObject.Find("ground"), traveller);
        BuildGround(root.transform, ground);
        if (assets != null && assets.pineTree != null)
            DressClearing(root.transform, assets, island);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        var cloudMist = new Color(0.73f, 0.81f, 0.90f);
        RenderSettings.fogColor = cloudMist;
        RenderSettings.fogStartDistance = 43f;
        RenderSettings.fogEndDistance = 155f;
        Camera camera = Camera.main;
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = cloudMist;
            if (camera.TryGetComponent(out CameraFollow follow)) follow.offset = new Vector3(0f, 14f, -11f);
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.61f);
        if (GameObject.Find("Directional Light")?.GetComponent<Light>() is Light sun)
        {
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.15f;
            sun.transform.rotation = Quaternion.Euler(53f, -34f, 0f);
        }
    }

    static void BuildGround(Transform root, Renderer surface)
    {
        Color road = new Color(0.51f, 0.46f, 0.37f);
        var ground = new LandscapeSurface(37f, new Color(0.29f, 0.38f, 0.28f), new Color(0.42f, 0.49f, 0.34f),
            resolution: 2048, groundGrain: 0.17f, trailFeather: 0.72f);
        Vector3 fork = new Vector3(0f, 0f, 15f);
        ground.AddTrail(new[] { new Vector3(0f, 0f, -12f), new Vector3(-0.7f, 0f, -4f),
            new Vector3(0.7f, 0f, 5f), fork }, 1.55f, road);
        ground.AddTrail(new[] { fork, PinehollowGate }, 1.35f, road);
        ground.AddTrail(new[] { fork, FrostpineGate }, 1.35f, road);
        ground.AddTrail(new[] { new Vector3(0f, 0f, 1f), new Vector3(-4f, 0f, 1f), ArchivistGlade }, 1f, road);
        ground.AddTrail(new[] { new Vector3(0.5f, 0f, 2f), new Vector3(5.5f, 0f, 2f),
            ForgeYard + Vector3.back * 1.6f }, 1.15f, road);
        ground.AddClearing(ArchivistGlade + new Vector3(-0.9f, 0f, 0.75f), 3.8f, road);
        ground.AddClearing(ForgeYard + Vector3.forward, 5.2f, new Color(0.49f, 0.43f, 0.35f));
        ground.AddClearing(new Vector3(0f, 0f, 19.5f), 7.2f, new Color(0.54f, 0.51f, 0.44f));
        ground.AddClearing(new Vector3(-4.3f, 0f, 12.35f), 1.45f, road);
        ground.AddTrail(new[] { new Vector3(0f, 0f, -9f), new Vector3(-1.3f, 0f, -16f),
            new Vector3(0f, 0f, -21.4f) }, 1.25f, road);
        ground.AddClearing(new Vector3(0f, 0f, -21.4f), 2.85f, road);
        ground.Apply(surface, root, ownsMesh: true);
    }

    static void DressClearing(Transform root, ExpeditionAssets assets, SanctuaryIsland island)
    {
        var random = new System.Random(87);
        for (int i = 0; i < 31; i++)
        {
            float angle = (i + (float)random.NextDouble() * 0.45f) * Mathf.PI * 2f / 31f;
            Vector3 at = island.PointAt(angle, 0.71f + (float)random.NextDouble() * 0.12f);
            if (at.z < -14f && Mathf.Abs(at.x) < 7f ||
                Vector3.Distance(at, PinehollowGate) < 5.2f || Vector3.Distance(at, FrostpineGate) < 5.2f) continue;
            ExpeditionAssets.Place(assets.pineTree, root, at, random.Next(360),
                3.8f + (float)random.NextDouble() * 2.1f);
        }

        Vector3[] pockets = { new Vector3(-12f, 0f, -6f), new Vector3(11f, 0f, -7f),
            new Vector3(-12.5f, 0f, 9.5f), new Vector3(15f, 0f, 12f), new Vector3(-5.3f, 0f, 11f),
            new Vector3(4.5f, 0f, 11.6f), new Vector3(-12f, 0f, 19f), new Vector3(12.5f, 0f, 19f) };
        foreach (Vector3 spot in pockets)
        {
            for (int i = 0; i < 7; i++)
            {
                float angle = i * 137.5f * Mathf.Deg2Rad;
                Vector3 at = spot + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (0.65f * Mathf.Sqrt(i));
                if (Vector3.Distance(at, ForgeYard) < 6.4f || Vector3.Distance(at, ArchivistGlade) < 3.8f) continue;
                GameObject prop = i == 0 ? assets.routeRock : i == 1 ? assets.tinyStones :
                    i % 3 == 0 ? assets.flowers : assets.grass;
                float height = i == 0 ? 0.52f : i == 1 ? 0.13f : 0.26f + (float)random.NextDouble() * 0.24f;
                ExpeditionAssets.Place(prop, root, at, random.Next(360), height);
            }
        }
        foreach (Vector3 at in new[] { new Vector3(-14f, 0f, 4f), new Vector3(-10f, 0f, 12f),
            new Vector3(17f, 0f, 7f), new Vector3(15f, 0f, 14f) })
            ExpeditionAssets.Place(assets.pineTree, root, at, random.Next(360), 4.4f);

        foreach (Vector3 at in new[] { new Vector3(-2.6f, 0f, -6f), new Vector3(2.6f, 0f, 0f),
            new Vector3(-2.7f, 0f, 7f), new Vector3(2.8f, 0f, 12f),
            new Vector3(-7.9f, 0f, 17.1f), new Vector3(7.9f, 0f, 17.1f),
            new Vector3(-3.2f, 0f, -21.5f), new Vector3(3.2f, 0f, -21.5f) })
        {
            ExpeditionAssets.PlaceWinterProp(assets.lantern, root, at, at.x < 0f ? 180f : 0f, 1.95f);
            WinterExpedition.AddWarmLight(root, at + Vector3.up * 1.65f);
        }
        ExpeditionAssets.Place(assets.broadleaf, root, ArchivistGlade + new Vector3(-4.4f, 0f, 5.25f), 16f, 5.2f);
        ExpeditionAssets.Place(assets.broadleaf, root, new Vector3(9.8f, 0f, -4.1f), 105f, 4.7f);
        ExpeditionAssets.Place(assets.broadleaf, root, new Vector3(-5.3f, 0f, -6.5f), -60f, 4.1f);
        if (GameProgression.ArchivistRecruited) BuildArchivistStudy(root, assets);
        ExpeditionAssets.Place(assets.well, root, new Vector3(-4.3f, 0f, 12.35f), -20f, 2.45f);
        ExpeditionAssets.Place(assets.cabin, root, new Vector3(13.4f, 0f, 12.1f), 210f, 5.2f);
        var cabinFootprint = new GameObject("Storehouse footprint");
        cabinFootprint.transform.SetParent(root, false);
        cabinFootprint.transform.SetPositionAndRotation(new Vector3(13.4f, 1.55f, 12.1f), Quaternion.Euler(0f, 210f, 0f));
        cabinFootprint.AddComponent<BoxCollider>().size = new Vector3(3.8f, 3.1f, 3.6f);
        ExpeditionAssets.Place(assets.supplyCrate, root, new Vector3(15.7f, 0f, 9.5f), -25f, 0.55f);
        ExpeditionAssets.Place(assets.workshopLogs, root, new Vector3(10.85f, 0f, 11.7f), 30f, 0.61f);
        for (int i = 0; i < 5; i++)
            ExpeditionAssets.Place(assets.woodenFence, root, new Vector3(i * 2.6f - 5.2f, 0f, 23.8f), 0f, 0.95f);
    }

    static void BuildArchivistStudy(Transform root, ExpeditionAssets assets)
    {
        GameObject study = new GameObject("Archivist's Study");
        study.transform.SetParent(root, false);
        study.transform.position = ArchivistGlade;
        Transform props = study.transform;

        ExpeditionAssets.Place(assets.workshopRoof, props, props.TransformPoint(-1.75f, 0f, 2.85f), 180f, 2.65f);
        Vector3 desk = props.TransformPoint(-1.65f, 0f, 0.7f);
        ExpeditionAssets.Place(assets.worktable, props, desk, 0f, 0.95f);
        ExpeditionAssets.Place(assets.bench, props, props.TransformPoint(-2.6f, 0f, -1.1f), 5f, 0.64f);
        ExpeditionAssets.Place(assets.supplyCrate, props, props.TransformPoint(-3.48f, 0f, 2.2f), -15f, 0.53f);
        ExpeditionAssets.Place(assets.workshopBarrel, props, props.TransformPoint(-3.4f, 0f, 0.9f), 30f, 0.65f);
        ExpeditionAssets.Place(assets.woodenFence, props, props.TransformPoint(-0.15f, 0f, 4.65f), 0f, 0.88f);
        Vector3 lantern = props.TransformPoint(0.65f, 0f, 2.5f);
        ExpeditionAssets.PlaceWinterProp(assets.lantern, props, lantern, 180f, 1.8f);
        WinterExpedition.AddWarmLight(props, lantern + Vector3.up * 1.55f);

        PlaceBook(props, desk + new Vector3(-0.45f, 0.95f, 0f), -12f, new Color(0.26f, 0.18f, 0.37f));
        PlaceBook(props, desk + new Vector3(-0.43f, 1.04f, 0.04f), 9f, new Color(0.29f, 0.39f, 0.28f));
        PlaceBook(props, desk + new Vector3(0.45f, 0.95f, -0.12f), 18f, new Color(0.39f, 0.19f, 0.16f));
    }

    static void PlaceBook(Transform parent, Vector3 position, float yaw, Color cover)
    {
        GameObject book = new GameObject("Bound Journal");
        book.transform.SetParent(parent, false);
        book.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        BookPart(book.transform, "Binding", new Vector3(-0.175f, 0.045f, 0f), new Vector3(0.05f, 0.09f, 0.53f), cover);
        BookPart(book.transform, "Front Cover", new Vector3(0f, 0.084f, 0f), new Vector3(0.4f, 0.012f, 0.53f), cover);
        BookPart(book.transform, "Back Cover", new Vector3(0f, 0.006f, 0f), new Vector3(0.4f, 0.012f, 0.53f), cover);
        BookPart(book.transform, "Pages", new Vector3(0.014f, 0.045f, 0f), new Vector3(0.35f, 0.066f, 0.5f),
            new Color(0.84f, 0.76f, 0.58f));
    }

    static void BookPart(Transform book, string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(book, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Object.Destroy(part.GetComponent<Collider>());
        var renderer = part.GetComponent<Renderer>();
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", color);
        renderer.SetPropertyBlock(properties);
    }
}
