using System.Collections.Generic;
using UnityEngine;

public sealed class ExpeditionAssets : ScriptableObject
{
    public const float WolfAttackPlaybackSpeed = 1.65f;
    public const float WolfDeathPlaybackSpeed = 4f;

    public GameObject portal;
    public Material portalMaterial;
    public GameObject blacksmith;
    public Material blacksmithMaterial;
    public RuntimeAnimatorController blacksmithAnimator;
    public GameObject anvil, hammer, tongs, coal, shelter, bench, firewood;
    public GameObject workshopRoof, workshopLogs, workshopBarrel;
    public GameObject wolf, golem;
    public RuntimeAnimatorController wolfAnimator, golemAnimator;
    public AnimationClip wolfAttackClip;
    public GameObject[] pines, undergrowth, rocks;
    public GameObject ancientPine, iceArch, waterfall, pond, lantern, campfire, campfireFx;
    public GameObject footbridge, lowFence, signpost, winterBench, icyCliff, snowbank;
    public GameObject supplyCrate, wagon, worktable, woodenFence, pineTree, tinyStones, flowers, grass, routeRock;
    public GameObject snowyHill, brokenIce, mountain, winterReeds;
    public GameObject broadleaf, cabin, well;

    static ExpeditionAssets instance;
    static readonly Dictionary<Material, Material> urpMaterials = new Dictionary<Material, Material>();
    public static ExpeditionAssets Load()
    {
        if (instance == null) instance = Resources.Load<ExpeditionAssets>("ExpeditionAssets");
        return instance;
    }

    public static GameObject Place(GameObject prefab, Transform parent, Vector3 position,
        float yaw = 0f, float height = 0f, Material overrideMaterial = null)
    {
        return Place(prefab, parent, position, Quaternion.Euler(0f, yaw, 0f), height, overrideMaterial);
    }

    public static GameObject PlaceWinterProp(GameObject prefab, Transform parent, Vector3 position,
        float yaw, float height)
    {
        Quaternion orientation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);
        return Place(prefab, parent, position, orientation, height, null);
    }

    static GameObject Place(GameObject prefab, Transform parent, Vector3 position,
        Quaternion rotation, float height, Material overrideMaterial)
    {
        GameObject model = Instantiate(prefab, position, rotation, parent);
        model.name = prefab.name;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return model;

        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Material original = materials[i];
                materials[i] = overrideMaterial != null ? overrideMaterial : ToUrp(original);
                changed |= materials[i] != original;
            }
            if (changed) renderer.sharedMaterials = materials;
        }

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        float scale = height > 0f && bounds.size.y > 0.001f ? height / bounds.size.y : 1f;
        model.transform.localScale *= scale;
        Vector3 bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        model.transform.position -= (bottom - position) * scale;
        return model;
    }

    static Material ToUrp(Material source)
    {
        if (source == null || source.shader == null ||
            (source.shader.name != "Standard" && source.shader.name != "Standard (Specular setup)"))
            return source;
        if (urpMaterials.TryGetValue(source, out Material converted) && converted != null) return converted;
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return source;
        converted = new Material(lit) { name = source.name + " (URP)", color = source.color };
        converted.mainTexture = source.mainTexture;
        converted.mainTextureScale = source.mainTextureScale;
        converted.mainTextureOffset = source.mainTextureOffset;
        converted.SetFloat("_Smoothness", source.GetFloat("_Glossiness"));
        if (source.IsKeywordEnabled("_EMISSION"))
        {
            converted.EnableKeyword("_EMISSION");
            converted.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
            converted.SetTexture("_EmissionMap", source.GetTexture("_EmissionMap"));
        }
        urpMaterials[source] = converted;
        return converted;
    }
}
