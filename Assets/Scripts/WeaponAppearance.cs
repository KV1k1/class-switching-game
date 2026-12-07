using UnityEngine;

public sealed class WeaponAppearance : MonoBehaviour
{
    Material inlayMaterial;

    public static GameObject Create(ClassData weaponClass, Transform parent, bool forged)
    {
        ForgedWeapon upgrade = forged ? weaponClass.forgedWeapon : null;
        if (upgrade?.IsConfigured != true) upgrade = null;
        GameObject prefab = upgrade != null ? upgrade.prefab : weaponClass.weaponPrefab;
        if (prefab == null || parent == null) return null;

        GameObject weapon = Instantiate(prefab, parent);
        weapon.name = upgrade != null ? upgrade.displayName : prefab.name;
        weapon.transform.localPosition = weaponClass.weaponPosition + (upgrade?.positionOffset ?? Vector3.zero);
        weapon.transform.localRotation = Quaternion.Euler(weaponClass.weaponRotation) *
            Quaternion.Euler(upgrade?.rotationOffset ?? Vector3.zero);
        weapon.transform.localScale = Vector3.Scale(weaponClass.weaponScale, upgrade?.scaleMultiplier ?? Vector3.one);
        foreach (Collider collider in weapon.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        if (upgrade?.bladeInlay == true)
            weapon.AddComponent<WeaponAppearance>().AddBladeInlay();
        return weapon;
    }

    void AddBladeInlay()
    {
        var gold = new Color(0.91f, 0.63f, 0.24f);
        inlayMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = gold };
        inlayMaterial.SetFloat("_Metallic", 0.5f);
        inlayMaterial.SetFloat("_Smoothness", 0.52f);
        inlayMaterial.EnableKeyword("_EMISSION");
        inlayMaterial.SetColor("_EmissionColor", gold * 0.16f);

        AddMetalPiece("Reinforced Guard", new Vector3(0f, 0.015f, 0f), new Vector3(0.112f, 0.024f, 0.037f));
        AddMetalPiece("Guard Quillon", new Vector3(-0.078f, 0.026f, 0f), new Vector3(0.078f, 0.022f, 0.034f), -20f);
        AddMetalPiece("Guard Quillon", new Vector3(0.078f, 0.026f, 0f), new Vector3(0.078f, 0.022f, 0.034f), 20f);
        AddMetalPiece("Blade Inlay", new Vector3(0f, 0.36f, 0.009f), new Vector3(0.013f, 0.66f, 0.007f));
        AddMetalPiece("Blade Inlay", new Vector3(0f, 0.36f, -0.009f), new Vector3(0.013f, 0.66f, 0.007f));
        AddMetalPiece("Pommel Cap", new Vector3(0f, -0.19f, 0f), new Vector3(0.042f, 0.037f, 0.043f));
    }

    void AddMetalPiece(string name, Vector3 position, Vector3 size, float angle = 0f)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name = name;
        piece.transform.SetParent(transform, false);
        piece.transform.localPosition = position;
        piece.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        piece.transform.localScale = size;
        Collider collider = piece.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        piece.GetComponent<Renderer>().sharedMaterial = inlayMaterial;
    }

    void OnDestroy() => Destroy(inlayMaterial);
}
