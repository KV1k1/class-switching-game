using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.Collections;

public partial class GameUI : MonoBehaviour
{
    public static GameUI Instance;
    static Sprite thoughtDotSprite;
    class ThoughtBubbleEntry
    {
        public Transform speaker;
        public RectTransform bubble;
        public GameObject root;
    }
    public Health playerHealth;

    RectTransform healthFill;
    Text healthText;
    Image flash;
    GameObject endScreen;
    Text endTitle, endSub;
    GameObject expeditionReportScreen;
    Text expeditionReportTitle, expeditionReportDetails;
    bool expeditionReportOpen;
    Font font;
    float flashAlpha;
    bool ended;

    // Boss bar
    GameObject bossBar;
    RectTransform bossFill;
    Text bossNameText;
    Health bossHealth;

    // Pause menu
    GameObject pauseScreen;
    bool isPaused;
    Text pauseSchemeText;

    // Run XP and level-up choices
    PlayerExperience playerExperience;
    RectTransform experienceFill;
    Text experienceText, masteryResourceText;
    Text expeditionTimerText;
    Text expeditionStatusText;
    Text expeditionObjectiveText;
    Text pickupPromptText;
    GameObject notification;
    GameObject levelUpScreen;
    RunPassive[] offeredPassives = new RunPassive[3];
    Button[] passiveChoiceButtons = new Button[3];
    Transform uiRoot;
    GameObject archivistMenu;
    Text archivistBalanceText, archivistClassText, archivistUpgradeText;
    Button archivistUpgradeButton;
    readonly List<Button> archivistClassButtons = new List<Button>();
    readonly List<string> archivistClassNames = new List<string>();
    readonly List<ThoughtBubbleEntry> thoughtBubbles = new List<ThoughtBubbleEntry>();
    string selectedMasteryClass;
    int selectedMasteryPage;
    bool archivistMenuOpen;
    GameObject questOfferPanel;
    Text questGiverText, questTitleText, questDescriptionText;
    System.Action acceptQuest;
    float expeditionStartedAt;
    Coroutine expeditionStatusRoutine;
    int passiveSelectionFrame = -1;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        font = GameUiTheme.Body;

        GameObject canvasObj = new GameObject("GameUI Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvasObj.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Transform root = canvasObj.transform;
        uiRoot = root;

        playerExperience = playerHealth.GetComponent<PlayerExperience>();
        bool inExpedition = ExpeditionScenes.InExpedition;

        flash = NewImage(root, "Damage Flash", Color.clear);
        Stretch(flash.rectTransform);
        flash.raycastTarget = false;
        BuildExpeditionHud(root, inExpedition);
        Transform pause = BuildModal(root, "Pause Screen", new Vector2(650, 505), out pauseScreen);
        Text pauseTitle = NewText(pause, "Title", "Paused", 54, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        GameUiTheme.Title(pauseTitle);
        SetBox(pauseTitle.rectTransform, new Vector2(0, 174), new Vector2(550, 76));
        GameUiTheme.Rule(pause, 118, 550, GameUiTheme.Brass);
        pauseSchemeText = NewText(pause, "Input Scheme", "", 23, TextAnchor.MiddleCenter, GameUiTheme.Muted);
        SetBox(pauseSchemeText.rectTransform, new Vector2(0, 66), new Vector2(550, 42));
        CreateButton(pause, "Click-to-Move", new Vector2(-132, 0), () => SetInputScheme(InputScheme.ClickToMove), new Vector2(244, 56));
        CreateButton(pause, "WASD", new Vector2(132, 0), () => SetInputScheme(InputScheme.Wasd), new Vector2(244, 56));
        CreateButton(pause, "Resume", new Vector2(0, -105), TogglePause, new Vector2(508, 60));
        Text pauseHelp = NewText(pause, "Pause Controls", "Esc  Resume     ·     Backspace  Quit", 18, TextAnchor.MiddleCenter, GameUiTheme.Muted);
        SetBox(pauseHelp.rectTransform, new Vector2(0, -178), new Vector2(570, 40));
        pauseScreen.SetActive(false);

        Transform ending = BuildModal(root, "End Screen", new Vector2(745, 520), out endScreen);
        endTitle = NewText(ending, "Title", "", 60, TextAnchor.MiddleCenter, GameUiTheme.Ruby);
        GameUiTheme.Title(endTitle);
        SetBox(endTitle.rectTransform, new Vector2(0, 165), new Vector2(660, 89));
        GameUiTheme.Rule(ending, 105, 640, GameUiTheme.Brass);
        endSub = NewText(ending, "Sub", "", 24, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        SetBox(endSub.rectTransform, new Vector2(0, -40), new Vector2(640, 250));
        endScreen.SetActive(false);

        Transform report = BuildModal(root, "Expedition Report Screen", new Vector2(820, 560), out expeditionReportScreen);
        expeditionReportTitle = NewText(report, "Expedition Report Title", "Expedition Report", 45, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        GameUiTheme.Title(expeditionReportTitle);
        SetBox(expeditionReportTitle.rectTransform, new Vector2(0f, 192f), new Vector2(740f, 72f));
        GameUiTheme.Rule(report, 140, 708, GameUiTheme.Brass);
        expeditionReportDetails = NewText(report, "Expedition Report Details", "", 24, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        SetBox(expeditionReportDetails.rectTransform, new Vector2(0f, -12f), new Vector2(704f, 278f));
        CreateButton(report, "Continue to Portal", new Vector2(0f, -212f),
            CloseExpeditionReport, new Vector2(360f, 58f));
        expeditionReportScreen.SetActive(false);

        BuildPassiveChoices(root);

        playerHealth.Damaged += OnPlayerDamaged;

        if (SceneManager.GetActiveScene().name == "HubScene")
            HubWorldController.Initialize(playerHealth);
        else if (SceneManager.GetActiveScene().name == ExpeditionScenes.Pinehollow)
        {
            ArchivistNpcController archivist = ArchivistNpcController.SpawnForFirstExpedition(playerHealth);
            SetExpeditionObjective(archivist != null && !GameProgression.ArchivistQuestAccepted
                ? "Follow the plank trail and speak to the Archivist in the village plaza."
                : EnemySpawner.AwaitGuardianObjective);
        }
    }

    void OnDestroy()
    {
        if (playerHealth != null) playerHealth.Damaged -= OnPlayerDamaged;
        if (forgePreview != null) forgePreview.Dispose();
    }

    void OnPlayerDamaged(float amount)
    {
        flashAlpha = 0.45f;
    }

    void Update()
    {
        if (blacksmithMenu != null && blacksmithMenu.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) CloseBlacksmithMenu();
            return;
        }

        if (acceptQuest != null)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) CloseQuestOffer(false);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) CloseQuestOffer(true);
            return;
        }

        if (expeditionReportOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return))
                CloseExpeditionReport();
            return;
        }

        if (archivistMenuOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseArchivistMenu();
            return;
        }

        // Handle Pause Input
        if (!archivistMenuOpen && !ended && (levelUpScreen == null || !levelUpScreen.activeSelf) && Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }

        if (pauseSchemeText != null)
            pauseSchemeText.text = "Input scheme: " + SchemeName(InputSchemeSettings.Current);

        if (playerExperience != null && experienceFill != null)
        {
            experienceFill.anchorMax = new Vector2(
                Mathf.Clamp01((float)playerExperience.currentExperience / playerExperience.experienceToNextLevel), 1f);
            levelText.text = "LEVEL " + playerExperience.currentLevel;
            experienceText.text = playerExperience.currentExperience + " / " + playerExperience.experienceToNextLevel + " XP";
            masteryResourceText.text = GameProgression.RunMasteryResource + " Memory Shards";
            int elapsedSeconds = Mathf.Max(0, Mathf.FloorToInt(Time.time - expeditionStartedAt));
            expeditionTimerText.text = "Time  " + (elapsedSeconds / 60).ToString("00") + ":" + (elapsedSeconds % 60).ToString("00");

            if (!ended && !isPaused && playerExperience.PendingLevelChoices > 0 && !levelUpScreen.activeSelf)
                ShowLevelUpChoices();
        }

        if (levelUpScreen.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) ChoosePassive(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) ChoosePassive(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) ChoosePassive(2);
        }

        if (archivistMenuOpen) RenderArchivistMenu();
        UpdateThoughtBubbles();

        // Handle Quit while paused
        if (isPaused && Input.GetKeyDown(KeyCode.Backspace))
        {
            Application.Quit();
        }

        float fraction = Mathf.Clamp01(playerHealth.Current / playerHealth.maxHealth);
        healthFill.anchorMax = new Vector2(fraction, 1f);
        healthText.text = Mathf.CeilToInt(playerHealth.Current) + " / " + Mathf.CeilToInt(playerHealth.maxHealth);

        if (bossHealth != null)
            bossFill.anchorMax = new Vector2(Mathf.Clamp01(bossHealth.Current / bossHealth.maxHealth), 1f);

        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.unscaledDeltaTime * 1.5f);
        flash.color = new Color(1f, 0f, 0f, flashAlpha);

        if (ended && Input.GetKeyDown(KeyCode.R))
        {
            Time.timeScale = 1f; // Ensure time is reset if restarting
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void ShowBossBar(string bossName, Health boss)
    {
        bossHealth = boss;
        bossNameText.text = bossName;
        bossBar.SetActive(true);
    }

    void TogglePause()
    {
        isPaused = !isPaused;
        if (isPaused) pauseScreen.transform.SetAsLastSibling();
        pauseScreen.SetActive(isPaused);
        Time.timeScale = isPaused ? 0f : 1f;
    }

    void SetInputScheme(InputScheme scheme)
    {
        InputSchemeSettings.Set(scheme);
    }

    static string SchemeName(InputScheme scheme)
    {
        return scheme == InputScheme.Wasd ? "WASD" : "Click-to-Move";
    }

    Transform BuildModal(Transform parent, string name, Vector2 size, out GameObject modal)
    {
        Image scrim = NewImage(parent, name, GameUiTheme.Scrim, true);
        Stretch(scrim.rectTransform);
        modal = scrim.gameObject;
        Image panel = GameUiTheme.Plate(NewImage(scrim.transform, "Panel", Color.white), Color.white);
        SetBox(panel.rectTransform, Vector2.zero, size);
        return panel.transform;
    }

    Button CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        return CreateButton(parent, label, position, action, new Vector2(360f, 54f));
    }

    Button CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action, Vector2 size)
    {
        GameObject buttonObject = new GameObject(label + " Button");
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        buttonObject.AddComponent<Image>();
        Button button = buttonObject.AddComponent<Button>();
        GameUiTheme.StyleButton(button, Color.white);
        button.onClick.AddListener(action);

        Text text = NewText(buttonObject.transform, "Label", label, size.y > 80f ? 24 : 23, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        Stretch(text.rectTransform);
        return button;
    }

    void ShowLevelUpChoices()
    {
        RunPassive[] allPassives = { RunPassive.Vitality, RunPassive.Fleetfoot, RunPassive.Siphon, RunPassive.Bounty };
        List<RunPassive> choices = new List<RunPassive>(allPassives);
        for (int i = 0; i < offeredPassives.Length; i++)
        {
            int selected = Random.Range(0, choices.Count);
            offeredPassives[i] = choices[selected];
            choices.RemoveAt(selected);
        }

        for (int i = 0; i < offeredPassives.Length; i++)
        {
            RunPassive passive = offeredPassives[i];
            passiveNames[i].text = PassiveName(passive);
            passiveEffects[i].text = PassiveDescription(passive);
            passiveIcons[i].sprite = PassiveUiArt.Icon(passive);
            passiveAccents[i].color = PassiveUiArt.Accent(passive);
        }

        Time.timeScale = 0f;
        levelUpScreen.transform.SetAsLastSibling();
        levelUpScreen.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    void ChoosePassive(int buttonIndex)
    {
        if (!levelUpScreen.activeSelf || buttonIndex < 0 || buttonIndex >= offeredPassives.Length) return;
        passiveSelectionFrame = Time.frameCount;
        playerExperience.ChoosePassive(offeredPassives[buttonIndex]);
        levelUpScreen.SetActive(false);

        if (playerExperience.PendingLevelChoices > 0)
            ShowLevelUpChoices();
        else
            Time.timeScale = 1f;
    }

    public bool ConsumedPassiveKeyThisFrame(int slot)
    {
        return passiveSelectionFrame == Time.frameCount && slot >= 0 && slot < 3;
    }

    static string PassiveName(RunPassive passive)
    {
        switch (passive)
        {
            case RunPassive.Vitality: return "Vitality";
            case RunPassive.Fleetfoot: return "Fleetfoot";
            case RunPassive.Siphon: return "Siphon";
            default: return "Bounty";
        }
    }

    static string PassiveDescription(RunPassive passive)
    {
        switch (passive)
        {
            case RunPassive.Vitality: return "+20 max health and heal 20";
            case RunPassive.Fleetfoot: return "+0.75 movement speed";
            case RunPassive.Siphon: return "+2 health restored per kill";
            default: return "+20% XP from future kills";
        }
    }

    void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    public void OpenArchivistMenu()
    {
        if (SceneManager.GetActiveScene().name != "HubScene" || !GameProgression.ArchivistRecruited)
            return;

        EnsureArchivistMenu();
        if (archivistClassNames.Count > 0 && string.IsNullOrEmpty(selectedMasteryClass))
            selectedMasteryClass = archivistClassNames[0];
        archivistMenuOpen = true;
        archivistMenu.transform.SetAsLastSibling();
        archivistMenu.SetActive(true);
        Time.timeScale = 0f;
        RenderArchivistMenu();
    }

    void EnsureArchivistMenu()
    {
        if (archivistMenu != null) return;

        archivistMenu = new GameObject("Archivist Memory Menu");
        archivistMenu.transform.SetParent(uiRoot, false);
        Image dim = archivistMenu.AddComponent<Image>();
        dim.color = GameUiTheme.Scrim;
        Stretch(dim.rectTransform);

        Image panel = GameUiTheme.Plate(NewImage(archivistMenu.transform, "Memory Archive Panel", Color.white), new Color32(222, 218, 255, 255));
        SetBox(panel.rectTransform, Vector2.zero, new Vector2(1080f, 690f));

        Text title = NewText(panel.transform, "Title", "The Archivist’s Memory Archive", 45, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        GameUiTheme.Title(title);
        SetBox(title.rectTransform, new Vector2(0f, 285f), new Vector2(980f, 70f));
        archivistBalanceText = NewText(panel.transform, "Memory Shard Balance", "MEMORY SHARDS  0", 30, TextAnchor.MiddleCenter, new Color(0.83f, 0.75f, 1f));
        SetBox(archivistBalanceText.rectTransform, new Vector2(0f, 228f), new Vector2(900f, 50f));

        CreateButton(panel.transform, "WEAPON MASTERY TRAITS", new Vector2(-245f, 163f), () => SelectMasteryPage(0), new Vector2(430f, 60f));
        CreateButton(panel.transform, "CLASS SKILL TREES", new Vector2(245f, 163f), () => SelectMasteryPage(1), new Vector2(430f, 60f));

        archivistClassText = NewText(panel.transform, "Selected Class", "SELECT A CLASS", 27, TextAnchor.MiddleCenter, Color.white);
        SetBox(archivistClassText.rectTransform, new Vector2(0f, 106f), new Vector2(900f, 45f));

        string[] unlockedNames = GameProgression.GetUnlockedClassNames();
        System.Array.Sort(unlockedNames);
        for (int i = 0; i < unlockedNames.Length && i < 4; i++)
        {
            string className = unlockedNames[i];
            float x = (i - (Mathf.Min(unlockedNames.Length, 4) - 1) * 0.5f) * 225f;
            Button classButton = CreateButton(panel.transform, className, new Vector2(x, 48f), () => SelectMasteryClass(className), new Vector2(205f, 54f));
            archivistClassButtons.Add(classButton);
            archivistClassNames.Add(className);
        }

        archivistUpgradeButton = CreateButton(panel.transform, "", new Vector2(0f, -95f), PurchaseSelectedMastery, new Vector2(830f, 185f));
        archivistUpgradeText = archivistUpgradeButton.GetComponentInChildren<Text>();
        Text help = NewText(panel.transform, "Menu Help", "Upgrades use banked Memory Shards and last for this session.", 19, TextAnchor.MiddleCenter, GameUiTheme.Muted);
        SetBox(help.rectTransform, new Vector2(0f, -225f), new Vector2(940f, 45f));
        CreateButton(panel.transform, "BACK", new Vector2(0f, -290f), CloseArchivistMenu, new Vector2(250f, 58f));
        archivistMenu.SetActive(false);
    }

    void SelectMasteryPage(int page)
    {
        selectedMasteryPage = Mathf.Clamp(page, 0, 1);
        RenderArchivistMenu();
    }

    void SelectMasteryClass(string className)
    {
        selectedMasteryClass = className;
        RenderArchivistMenu();
    }

    void PurchaseSelectedMastery()
    {
        if (string.IsNullOrEmpty(selectedMasteryClass)) return;
        if (selectedMasteryPage == 0)
            GameProgression.TryUpgradeWeaponTrait(selectedMasteryClass);
        else
            GameProgression.TryUpgradeSkillTree(selectedMasteryClass);
        RenderArchivistMenu();
    }

    void RenderArchivistMenu()
    {
        if (archivistBalanceText == null) return;
        archivistBalanceText.text = "MEMORY SHARDS  " + GameProgression.MasteryResourceBalance;
        archivistClassText.text = string.IsNullOrEmpty(selectedMasteryClass)
            ? "No unlocked class is available"
            : selectedMasteryClass + (selectedMasteryPage == 0 ? "  /  WEAPON MASTERY" : "  /  CLASS SKILL TREE");

        for (int i = 0; i < archivistClassButtons.Count; i++)
        {
            archivistClassButtons[i].image.color = archivistClassNames[i] == selectedMasteryClass
                ? new Color32(211, 186, 255, 255) : Color.white;
        }

        if (string.IsNullOrEmpty(selectedMasteryClass))
        {
            archivistUpgradeText.text = "UNAVAILABLE\nUnlock a class during an expedition to study its memories.";
            archivistUpgradeButton.interactable = false;
            return;
        }

        bool weaponTrait = selectedMasteryPage == 0;
        int tier = weaponTrait
            ? GameProgression.GetWeaponTraitTier(selectedMasteryClass)
            : GameProgression.GetSkillTreeTier(selectedMasteryClass);
        int cost = weaponTrait
            ? GameProgression.GetWeaponTraitCost(selectedMasteryClass)
            : GameProgression.GetSkillTreeCost(selectedMasteryClass);
        string title = weaponTrait ? "WEAPON DISCIPLINE" : "EMPOWERED SKILLS";
        string effect = weaponTrait
            ? "Reduce this class's skill cooldowns by 6% per tier."
            : "Increase this class's skill damage by 10% per tier.";

        if (cost < 0)
        {
            archivistUpgradeText.text = title + "  •  MAX RANK\n" + effect + "\nCurrent rank: " + tier + "/" + GameProgression.MaximumMasteryTier;
            archivistUpgradeButton.interactable = false;
        }
        else
        {
            archivistUpgradeText.text = title + "  •  RANK " + tier + "/" + GameProgression.MaximumMasteryTier +
                "\n" + effect + "\n\nUPGRADE  •  " + cost + " MEMORY SHARDS";
            archivistUpgradeButton.interactable = GameProgression.MasteryResourceBalance >= cost;
        }
    }

    void CloseArchivistMenu()
    {
        archivistMenuOpen = false;
        if (archivistMenu != null) archivistMenu.SetActive(false);
        Time.timeScale = 1f;
    }

    public void ShowNameplate(Transform subject, string name, float height)
    {
        if (subject != null && uiRoot != null)
            WorldNameplate.Attach(uiRoot, subject, name, height);
    }

    public void ShowQuestOffer(string questGiver, string title, string description, System.Action onAccept)
    {
        if (uiRoot == null || Time.timeScale <= 0f || acceptQuest != null || onAccept == null) return;

        if (questOfferPanel == null) BuildQuestOffer();
        questGiverText.text = questGiver;
        questTitleText.text = title;
        questDescriptionText.text = description;
        acceptQuest = onAccept;
        questOfferPanel.transform.SetAsLastSibling();
        questOfferPanel.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(null);
        Time.timeScale = 0f;
    }

    void BuildQuestOffer()
    {
        Image scrim = NewImage(uiRoot, "Quest Offer", GameUiTheme.Scrim, true);
        Stretch(scrim.rectTransform);
        questOfferPanel = scrim.gameObject;

        Image card = GameUiTheme.Plate(NewImage(scrim.transform, "Quest Card", Color.white), Color.white);
        SetBox(card.rectTransform, Vector2.zero, new Vector2(680f, 360f));

        questGiverText = NewText(card.transform, "Quest Giver", "", 23, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.62f));
        SetBox(questGiverText.rectTransform, new Vector2(0f, 127f), new Vector2(590f, 36f));
        questTitleText = NewText(card.transform, "Quest Title", "", 38, TextAnchor.MiddleCenter, Color.white);
        GameUiTheme.Title(questTitleText);
        SetBox(questTitleText.rectTransform, new Vector2(0f, 79f), new Vector2(600f, 55f));
        GameUiTheme.Rule(card.transform, 46, 544, GameUiTheme.Brass);
        questDescriptionText = NewText(card.transform, "Quest Objective", "", 23, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        questDescriptionText.verticalOverflow = VerticalWrapMode.Truncate;
        SetBox(questDescriptionText.rectTransform, new Vector2(0f, -12f), new Vector2(576f, 112f));

        var size = new Vector2(200f, 58f);
        CreateButton(card.transform, "Decline", new Vector2(-114f, -117f), () => CloseQuestOffer(false), size);
        Button accept = CreateButton(card.transform, "Accept", new Vector2(114f, -117f), () => CloseQuestOffer(true), size);
        accept.image.color = GameUiTheme.Gold;
    }

    void CloseQuestOffer(bool accepted)
    {
        if (acceptQuest == null) return;

        System.Action callback = acceptQuest;
        acceptQuest = null;
        questOfferPanel.SetActive(false);
        Time.timeScale = 1f;
        if (accepted) callback();
    }

    public void ShowThoughtBubble(Transform speaker, string message, float duration = 6f)
    {
        if (speaker == null || uiRoot == null) return;

        for (int i = thoughtBubbles.Count - 1; i >= 0; i--)
        {
            ThoughtBubbleEntry previous = thoughtBubbles[i];
            if (previous == null || previous.speaker != speaker) continue;
            if (previous.root != null) Destroy(previous.root);
            thoughtBubbles.RemoveAt(i);
        }

        GameObject bubbleObject = new GameObject("NPC Thought Bubble");
        bubbleObject.transform.SetParent(uiRoot, false);
        RectTransform bubbleRect = bubbleObject.AddComponent<RectTransform>();
        bubbleRect.anchorMin = bubbleRect.anchorMax = new Vector2(0.5f, 0.5f);
        bubbleRect.pivot = new Vector2(0.5f, 0.5f);
        bubbleRect.sizeDelta = new Vector2(500f, 126f);

        Image background = GameUiTheme.Plate(NewImage(bubbleObject.transform, "Thought Bubble", Color.white),
            new Color(1f, 1f, 1f, 0.91f));
        Stretch(background.rectTransform);
        background.raycastTarget = false;

        Text dialogue = NewText(bubbleObject.transform, "Dialogue", message, 26, TextAnchor.MiddleCenter, Color.white);
        dialogue.color = GameUiTheme.Ivory;
        dialogue.horizontalOverflow = HorizontalWrapMode.Wrap;
        dialogue.verticalOverflow = VerticalWrapMode.Truncate;
        dialogue.resizeTextForBestFit = true;
        dialogue.resizeTextMinSize = 18;
        dialogue.resizeTextMaxSize = 26;
        SetBox(dialogue.rectTransform, Vector2.zero, new Vector2(452f, 104f));

        Sprite circle = GetThoughtDotSprite();
        AddThoughtDot(bubbleObject.transform, circle, new Vector2(0f, -75f), 25f);
        AddThoughtDot(bubbleObject.transform, circle, new Vector2(27f, -99f), 18f);
        AddThoughtDot(bubbleObject.transform, circle, new Vector2(47f, -116f), 12f);
        thoughtBubbles.Add(new ThoughtBubbleEntry { speaker = speaker, bubble = bubbleRect, root = bubbleObject });
        UpdateThoughtBubblePosition(thoughtBubbles[thoughtBubbles.Count - 1]);
        StartCoroutine(DestroyThoughtBubble(bubbleObject, duration));
    }

    void AddThoughtDot(Transform parent, Sprite circle, Vector2 position, float size)
    {
        Image dot = NewImage(parent, "Thought Dot", new Color(0.10f, 0.13f, 0.20f, 0.91f));
        dot.sprite = circle;
        dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        dot.rectTransform.sizeDelta = new Vector2(size, size);
        dot.rectTransform.anchoredPosition = position;
        Outline outline = dot.gameObject.AddComponent<Outline>();
        outline.effectColor = GameUiTheme.Brass;
        outline.effectDistance = new Vector2(1.5f, 1.5f);
    }

    static Sprite GetThoughtDotSprite()
    {
        if (thoughtDotSprite != null) return thoughtDotSprite;

        const int textureSize = 48;
        Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        texture.name = "Thought Bubble Dot Texture";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[textureSize * textureSize];
        float center = (textureSize - 1) * 0.5f;
        float radius = textureSize * 0.43f;
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01(radius + 0.75f - distance);
                pixels[y * textureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        thoughtDotSprite = Sprite.Create(texture, new Rect(0f, 0f, textureSize, textureSize),
            new Vector2(0.5f, 0.5f), 100f);
        thoughtDotSprite.name = "Thought Bubble Dot";
        return thoughtDotSprite;
    }

    IEnumerator DestroyThoughtBubble(GameObject bubble, float duration)
    {
        yield return new WaitForSeconds(duration);
        if (bubble != null)
        {
            thoughtBubbles.RemoveAll(entry => entry == null || entry.root == bubble);
            Destroy(bubble);
        }
    }

    void UpdateThoughtBubbles()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null) return;
        for (int i = thoughtBubbles.Count - 1; i >= 0; i--)
        {
            ThoughtBubbleEntry entry = thoughtBubbles[i];
            if (entry == null || entry.root == null || entry.speaker == null)
            {
                thoughtBubbles.RemoveAt(i);
                continue;
            }
            UpdateThoughtBubblePosition(entry);
        }
    }

    void UpdateThoughtBubblePosition(ThoughtBubbleEntry entry)
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null || entry == null || entry.speaker == null || entry.bubble == null) return;
        Vector3 screenPosition = mainCamera.WorldToScreenPoint(entry.speaker.position + Vector3.up * 3.2f);
        bool visible = screenPosition.z > 0f;
        entry.root.SetActive(visible);
        if (!visible) return;

        RectTransform canvasRect = uiRoot as RectTransform;
        if (canvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPosition, null, out Vector2 localPosition))
            entry.bubble.anchoredPosition = localPosition + new Vector2(0f, 72f);
    }

    public void ShowExpeditionStatus(string message, float duration = 2.2f)
    {
        if (expeditionStatusText == null) return;
        expeditionStatusText.text = message;
        expeditionStatusText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        if (expeditionStatusRoutine != null) StopCoroutine(expeditionStatusRoutine);
        if (!string.IsNullOrEmpty(message))
            expeditionStatusRoutine = StartCoroutine(ClearExpeditionStatus(duration, message));
    }

    IEnumerator ClearExpeditionStatus(float duration, string message)
    {
        yield return new WaitForSeconds(duration);
        if (expeditionStatusText != null && expeditionStatusText.text == message)
        {
            expeditionStatusText.text = "";
            expeditionStatusText.gameObject.SetActive(false);
        }
        expeditionStatusRoutine = null;
    }

    public void ShowNotification(string message)
    {
        if (uiRoot == null) return;
        if (notification != null) Destroy(notification);
        Image toast = GameUiTheme.Plate(NewImage(uiRoot, "Notification", Color.white), Color.white);
        RectTransform rt = toast.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -126f);
        rt.sizeDelta = new Vector2(560f, 72f);
        Text label = NewText(toast.transform, "Message", message, 22, TextAnchor.MiddleCenter, GameUiTheme.Gold);
        GameUiTheme.Stretch(label.rectTransform, new Vector2(16f, 4f));
        notification = toast.gameObject;
        Destroy(notification, 4f);
    }

    public void SetPickupPrompt(string message)
    {
        if (pickupPromptText == null) return;
        pickupPromptText.text = message;
        interactionPlate.SetActive(!string.IsNullOrEmpty(message));
    }

    public void ClearPickupPrompt(string message)
    {
        if (pickupPromptText != null && pickupPromptText.text == message) SetPickupPrompt("");
    }

    public void HideBossBar()
    {
        bossHealth = null;
        bossBar.SetActive(false);
    }

    public void ShowEnd(string title, string subtitle, Color titleColor)
    {
        ended = true;
        endScreen.transform.SetAsLastSibling();
        endScreen.SetActive(true);
        endTitle.text = title;
        endTitle.color = Color.Lerp(titleColor, GameUiTheme.Ivory, 0.28f);
        endSub.text = subtitle;
        endSub.fontSize = subtitle.Contains("Enemies killed:") ? 23 : 26;
    }

    public void ShowExpeditionReport(ExpeditionRunLog runLog, bool archivistRescued)
    {
        ShowExpeditionReport(runLog, archivistRescued
            ? "The Archivist is waiting beside the plaza portal."
            : "The return portal has opened in the village plaza.");
    }

    public void SetExpeditionObjective(string objective)
    {
        if (expeditionObjectiveText == null) return;
        expeditionObjectiveText.text = objective;
        objectivePlate.SetActive(!string.IsNullOrEmpty(objective));
    }

    public void ShowExpeditionReport(ExpeditionRunLog runLog, string returnMessage)
    {
        if (runLog == null || expeditionReportScreen == null) return;

        expeditionReportTitle.text = "Expedition Report  ·  Run " + runLog.runNumber;
        expeditionReportDetails.text = runLog.ToDisplayString() + "\n" + returnMessage;
        if (levelUpScreen != null) levelUpScreen.SetActive(false);
        expeditionReportScreen.transform.SetAsLastSibling();
        expeditionReportScreen.SetActive(true);
        expeditionReportOpen = true;
        Time.timeScale = 0f;
    }

    void CloseExpeditionReport()
    {
        expeditionReportOpen = false;
        if (expeditionReportScreen != null) expeditionReportScreen.SetActive(false);
        Time.timeScale = 1f;
    }

    // ---- small helpers ----
    Image NewImage(Transform parent, string name, Color c, bool raycast = false) => GameUiTheme.CreateImage(parent, name, c, raycast);

    Text NewText(Transform parent, string name, string content, int size, TextAnchor align, Color c)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text t = go.AddComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.alignment = align;
        t.color = c;
        t.raycastTarget = false;
        return t;
    }

    void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void SetBox(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}
