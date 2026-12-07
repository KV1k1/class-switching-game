using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class GameUI
{
    static readonly Color ForgeGold = GameUiTheme.Gold;
    static readonly Color ForgeBrown = new Color32(255, 207, 165, 255);
    readonly List<Button> forgeClassButtons = new List<Button>();
    readonly List<ClassData> forgeClasses = new List<ClassData>();
    GameObject blacksmithMenu;
    Text forgeBalance, forgeWeaponName, forgeEffect, forgeStatus, forgePurchaseLabel;
    Button forgePurchaseButton;
    RawImage forgeImage;
    WeaponPreview forgePreview;
    ClassData selectedForgeClass;
    PlayerLoadout forgeLoadout;

    public void OpenBlacksmithMenu()
    {
        if (Time.timeScale <= 0f || uiRoot == null || playerHealth == null || !GameProgression.BlacksmithRecruited ||
            SceneManager.GetActiveScene().name != "HubScene") return;

        forgeLoadout = playerHealth.GetComponent<PlayerLoadout>();
        if (forgeLoadout == null) return;
        if (blacksmithMenu == null) BuildBlacksmithMenu();

        selectedForgeClass = forgeClasses.Contains(forgeLoadout.CurrentClass)
            ? forgeLoadout.CurrentClass : forgeClasses.Count > 0 ? forgeClasses[0] : null;
        forgeStatus.text = "";
        blacksmithMenu.transform.SetAsLastSibling();
        blacksmithMenu.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(null);
        Time.timeScale = 0f;
        RefreshForge();
    }

    void BuildBlacksmithMenu()
    {
        Image scrim = NewImage(uiRoot, "Blacksmith Weapon Menu", GameUiTheme.Scrim, true);
        Stretch(scrim.rectTransform);
        blacksmithMenu = scrim.gameObject;
        Image card = GameUiTheme.Plate(NewImage(blacksmithMenu.transform, "Forge Panel", Color.white), new Color32(240, 218, 198, 255));
        SetBox(card.rectTransform, Vector2.zero, new Vector2(1020f, 640f));

        Text title = NewText(card.transform, "Title", "Blacksmith’s Forge", 46, TextAnchor.MiddleLeft, Color.white);
        GameUiTheme.Title(title);
        SetBox(title.rectTransform, new Vector2(-190f, 258f), new Vector2(555f, 70f));
        forgeBalance = NewText(card.transform, "Shard Balance", "", 25, TextAnchor.MiddleRight, ForgeGold);
        SetBox(forgeBalance.rectTransform, new Vector2(281f, 258f), new Vector2(370f, 50f));
        GameUiTheme.Rule(card.transform, 216f, 940f, GameUiTheme.Brass);

        foreach (ClassData weaponClass in forgeLoadout.classes)
            if (weaponClass != null && weaponClass.forgedWeapon?.IsConfigured == true)
                forgeClasses.Add(weaponClass);

        for (int i = 0; i < forgeClasses.Count; i++)
        {
            ClassData weaponClass = forgeClasses[i];
            float x = (i - (forgeClasses.Count - 1) * 0.5f) * 213f;
            forgeClassButtons.Add(CreateButton(card.transform, weaponClass.className, new Vector2(x, 179f), () =>
            {
                selectedForgeClass = weaponClass;
                forgeStatus.text = "";
                RefreshForge();
            }, new Vector2(196f, 50f)));
        }

        Image well = GameUiTheme.Plate(NewImage(card.transform, "Weapon Preview Backdrop", Color.white), Color.white);
        SetBox(well.rectTransform, new Vector2(-237f, -31f), new Vector2(460f, 326f));
        var imageObject = new GameObject("Upgraded Weapon Preview", typeof(RectTransform), typeof(RawImage));
        imageObject.transform.SetParent(well.transform, false);
        forgeImage = imageObject.GetComponent<RawImage>();
        forgeImage.raycastTarget = false;
        GameUiTheme.Stretch(forgeImage.rectTransform, new Vector2(5f, 5f));

        forgeWeaponName = NewText(card.transform, "Upgraded Weapon Name", "", 35, TextAnchor.MiddleLeft, ForgeGold);
        GameUiTheme.Title(forgeWeaponName);
        forgeWeaponName.color = ForgeGold;
        SetBox(forgeWeaponName.rectTransform, new Vector2(242f, 82f), new Vector2(416f, 75f));
        forgeEffect = NewText(card.transform, "Upgrade Effect", "", 24, TextAnchor.MiddleLeft, Color.white);
        SetBox(forgeEffect.rectTransform, new Vector2(242f, 0f), new Vector2(416f, 88f));
        forgePurchaseButton = CreateButton(card.transform, "Forge Weapon", new Vector2(224f, -88f), PurchaseForgeUpgrade, new Vector2(380f, 58f));
        forgePurchaseButton.image.color = ForgeBrown;
        forgePurchaseLabel = forgePurchaseButton.GetComponentInChildren<Text>();
        forgeStatus = NewText(card.transform, "Forge Status", "", 21, TextAnchor.MiddleLeft, ForgeGold);
        SetBox(forgeStatus.rectTransform, new Vector2(243f, -154f), new Vector2(417f, 55f));

        CreateButton(card.transform, "Back", new Vector2(340f, -251f), CloseBlacksmithMenu, new Vector2(190f, 54f));
    }

    void RefreshForge()
    {
        forgeBalance.text = $"{GameProgression.MasteryResourceBalance} Memory Shards";
        for (int i = 0; i < forgeClassButtons.Count; i++)
            forgeClassButtons[i].image.color = forgeClasses[i] == selectedForgeClass ? ForgeBrown : Color.white;

        if (selectedForgeClass == null)
        {
            forgeWeaponName.text = "No weapons available";
            forgePurchaseButton.interactable = false;
            forgeImage.enabled = false;
            return;
        }

        bool forged = GameProgression.IsWeaponForged(selectedForgeClass);
        int cost = GameProgression.WeaponForgeCost;
        forgeWeaponName.text = selectedForgeClass.forgedWeapon.displayName;
        forgeEffect.text = $"+{GameProgression.ForgedWeaponDamageBonusPercent}% {selectedForgeClass.className} damage";
        forgePurchaseLabel.text = forged ? "Already Forged" : $"Forge  ·  {cost} Memory Shards";
        forgePurchaseButton.interactable = !forged && GameProgression.MasteryResourceBalance >= cost;
        if (forgeStatus.text.Length == 0 && !forged && GameProgression.MasteryResourceBalance < cost)
            forgeStatus.text = $"Earn {cost - GameProgression.MasteryResourceBalance} more Memory Shards.";

        forgePreview ??= new WeaponPreview();
        forgeImage.texture = forgePreview.GetImage(selectedForgeClass);
        forgeImage.enabled = forgeImage.texture != null;
    }

    void PurchaseForgeUpgrade()
    {
        if (!GameProgression.TryForgeWeapon(selectedForgeClass)) return;
        if (forgeLoadout.CurrentClass == selectedForgeClass) forgeLoadout.RefreshEquippedWeapon();
        forgeStatus.text = $"{selectedForgeClass.forgedWeapon.displayName} is ready.";
        RefreshForge();
    }

    void CloseBlacksmithMenu()
    {
        blacksmithMenu.SetActive(false);
        forgeImage.texture = null;
        Time.timeScale = 1f;
    }
}
