using UnityEngine;

public static class BlacksmithWorkshop
{
    public const string DisplayName = "The Blacksmith";
    public static void Build(Vector3 position)
    {
        ExpeditionAssets assets = ExpeditionAssets.Load();
        GameObject site = new GameObject("Sanctuary Smithy");
        site.transform.position = position;
        GameObject model = ExpeditionAssets.Place(assets.blacksmith, site.transform, position, 205f, NpcInteraction.ModelHeight,
            assets.blacksmithMaterial);
        Transform smith = model.transform;
        Animator animator = WinterExpedition.SetAnimator(model, assets.blacksmithAnimator);
        model.name = DisplayName;
        Transform player = GameObject.FindGameObjectWithTag("Player")?.transform;
        NpcInteraction.Configure(smith, player, DisplayName, position.y, () => "Press E to upgrade weapons", () =>
        {
            WinterExpedition.FacePlayerAndGreet(smith, player, animator);
            GameUI.Instance.OpenBlacksmithMenu();
        });
        ExpeditionAssets.Place(assets.workshopRoof, site.transform, position + new Vector3(0.7f, 0f, 3.9f), 180f, 2.85f);
        ExpeditionAssets.Place(assets.anvil, site.transform, position + new Vector3(1.05f, 0f, -1.55f), 60f, 0.93f);
        Vector3 table = position + new Vector3(2.7f, 0f, 1.1f);
        ExpeditionAssets.Place(assets.worktable, site.transform, table, 90f, 0.98f);
        ExpeditionAssets.Place(assets.hammer, site.transform, table + new Vector3(0f, 0.98f, -0.31f), 70f, 0.10f);
        ExpeditionAssets.Place(assets.tongs, site.transform, table + new Vector3(0.05f, 0.98f, 0.2f), 35f, 0.075f);
        ExpeditionAssets.Place(assets.coal, site.transform, position + new Vector3(3.1f, 0f, 2.6f), 0f, 0.20f);
        ExpeditionAssets.Place(assets.workshopLogs, site.transform, position + new Vector3(-2.5f, 0f, 3.25f), 90f, 0.52f);
        ExpeditionAssets.Place(assets.workshopBarrel, site.transform, position + new Vector3(-1.85f, 0f, 1.3f), 0f, 0.74f);
        ExpeditionAssets.Place(assets.supplyCrate, site.transform, position + new Vector3(2.3f, 0f, 3.8f), -10f, 0.57f);
        ExpeditionAssets.Place(assets.woodenFence, site.transform, position + new Vector3(4.05f, 0f, 1.4f), 90f, 0.9f);
        ExpeditionAssets.Place(assets.woodenFence, site.transform, position + new Vector3(4.05f, 0f, 3.8f), 90f, 0.9f);
        Vector3 hearth = position + new Vector3(-2.5f, 0f, 0.05f);
        BuildCampfire(assets, site.transform, hearth, 0.33f);
    }

    public static void BuildCampfire(ExpeditionAssets assets, Transform parent, Vector3 position, float height)
    {
        ExpeditionAssets.PlaceWinterProp(assets.campfire, parent, position, 0f, height);
        WinterExpedition.AddWarmLight(parent, position + Vector3.up);
        if (assets.campfireFx != null)
        {
            GameObject flame = Object.Instantiate(assets.campfireFx, position + Vector3.up * height, Quaternion.identity, parent);
            flame.transform.localScale *= height * 1.8f;
            foreach (Light light in flame.GetComponentsInChildren<Light>())
                light.enabled = false;
        }
    }

}
