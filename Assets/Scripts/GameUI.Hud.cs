using UnityEngine;
using UnityEngine.UI;

public partial class GameUI
{
    GameObject interactionPlate, objectivePlate;
    Text levelText;
    Text[] passiveNames = new Text[3];
    Text[] passiveEffects = new Text[3];
    Image[] passiveIcons = new Image[3];
    Image[] passiveAccents = new Image[3];

    void BuildExpeditionHud(Transform root, bool inExpedition)
    {
        Image card = GameUiTheme.Plate(NewImage(root, "Player Vitals", Color.white), Color.white);
        TopLeft(card.rectTransform, 32f, -32f, 340f, inExpedition ? 151f : 71f);
        Transform vitals = card.transform;
        Text healthLabel = NewText(vitals, "Health Label", "HEALTH", 16, TextAnchor.MiddleLeft, GameUiTheme.Gold);
        TopLeft(healthLabel.rectTransform, 15f, -8f, 155f, 25f);
        healthLabel.fontStyle = FontStyle.Bold;
        healthText = NewText(vitals, "HP Text", "", 19, TextAnchor.MiddleRight, GameUiTheme.Ivory);
        TopLeft(healthText.rectTransform, 155f, -7f, 169f, 25f);
        healthFill = BuildMeter(vitals, "Health Bar", GameUiTheme.Ruby, 15, -38, 310, 18);

        if (inExpedition)
        {
            levelText = NewText(vitals, "Level", "", 16, TextAnchor.MiddleLeft, GameUiTheme.Frost);
            levelText.fontStyle = FontStyle.Bold;
            TopLeft(levelText.rectTransform, 15, -66, 131, 25);
            experienceText = NewText(vitals, "Experience Text", "", 18, TextAnchor.MiddleRight, GameUiTheme.Ivory);
            TopLeft(experienceText.rectTransform, 138, -66, 186, 25);
            experienceFill = BuildMeter(vitals, "Experience Bar", GameUiTheme.Frost, 15, -94, 310, 9);

            masteryResourceText = NewText(vitals, "Run Mastery Resource", "", 16, TextAnchor.MiddleLeft, GameUiTheme.Amethyst);
            TopLeft(masteryResourceText.rectTransform, 15, -113, 188, 26);
            expeditionTimerText = NewText(vitals, "Expedition Timer", "", 17, TextAnchor.MiddleRight, GameUiTheme.Ivory);
            TopLeft(expeditionTimerText.rectTransform, 189, -112, 135, 26);
            Image objectiveCard = GameUiTheme.Plate(NewImage(root, "Objective Plate", Color.white), Color.white);
            TopLeft(objectiveCard.rectTransform, 32, -193, 340, 91);
            objectivePlate = objectiveCard.gameObject;
            objectivePlate.SetActive(false);
            Text trackerLabel = NewText(objectiveCard.transform, "Objective Label", "OBJECTIVE", 14, TextAnchor.MiddleLeft, GameUiTheme.Gold);
            trackerLabel.fontStyle = FontStyle.Bold;
            TopLeft(trackerLabel.rectTransform, 15, -7, 310, 22);
            expeditionObjectiveText = NewText(objectiveCard.transform, "Expedition Objective", "", 17, TextAnchor.MiddleLeft, GameUiTheme.Ivory);
            TopLeft(expeditionObjectiveText.rectTransform, 15, -29, 310, 50);
            expeditionObjectiveText.resizeTextForBestFit = true;
            expeditionObjectiveText.resizeTextMinSize = 14;
            expeditionObjectiveText.resizeTextMaxSize = 17;

            expeditionStatusText = NewText(root, "Expedition Status", "", 19, TextAnchor.MiddleLeft, GameUiTheme.Gold);
            expeditionStatusText.fontStyle = FontStyle.Bold;
            GameUiTheme.Shadow(expeditionStatusText);
            TopLeft(expeditionStatusText.rectTransform, 43, -290, 420, 42);
            expeditionStatusText.gameObject.SetActive(false);
        }
        expeditionStartedAt = Time.time;

        Image prompt = GameUiTheme.Plate(NewImage(root, "Interaction Plate", Color.white), Color.white);
        RectTransform promptRect = prompt.rectTransform;
        promptRect.anchorMin = promptRect.anchorMax = new Vector2(0.5f, 0f);
        promptRect.anchoredPosition = new Vector2(0f, 178f);
        promptRect.sizeDelta = new Vector2(520f, 45f);
        interactionPlate = prompt.gameObject;
        pickupPromptText = NewText(prompt.transform, "Pickup Prompt", "", 20, TextAnchor.MiddleCenter, GameUiTheme.Gold);
        GameUiTheme.Stretch(pickupPromptText.rectTransform, new Vector2(12f, 2f));
        interactionPlate.SetActive(false);

        Image boss = GameUiTheme.Plate(NewImage(root, "Boss Bar", Color.white), Color.white);
        bossBar = boss.gameObject;
        RectTransform bossRect = boss.rectTransform;
        bossRect.anchorMin = bossRect.anchorMax = bossRect.pivot = new Vector2(0.5f, 1f);
        bossRect.anchoredPosition = new Vector2(0f, -32f);
        bossRect.sizeDelta = new Vector2(590f, 77f);
        bossNameText = NewText(boss.transform, "Boss Name", "", 24, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        GameUiTheme.Title(bossNameText);
        TopLeft(bossNameText.rectTransform, 12, -9, 566, 32);
        bossFill = BuildMeter(boss.transform, "Boss Health", GameUiTheme.Amethyst, 16, -48, 558, 12);
        bossBar.SetActive(false);
    }

    RectTransform BuildMeter(Transform parent, string name, Color color, float x, float y, float width, float height)
    {
        Image track = NewImage(parent, name, new Color32(7, 11, 19, 255));
        TopLeft(track.rectTransform, x, y, width, height);
        Outline edge = track.gameObject.AddComponent<Outline>();
        edge.effectColor = GameUiTheme.Brass * 0.75f;
        edge.effectDistance = Vector2.one;
        Image fill = NewImage(track.transform, "Fill", Color.Lerp(color, GameUiTheme.Ink, 0.32f));
        Stretch(fill.rectTransform);
        Image light = NewImage(fill.transform, "Highlight", color);
        Stretch(light.rectTransform);
        GameUiTheme.Gradient(light, false);
        return fill.rectTransform;
    }

    static void TopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    void BuildPassiveChoices(Transform root)
    {
        levelUpScreen = NewImage(root, "Level Up Screen", GameUiTheme.Scrim, true).gameObject;
        Stretch((RectTransform)levelUpScreen.transform);
        Image sheet = GameUiTheme.Plate(NewImage(levelUpScreen.transform, "Passive Selection", Color.white), Color.white);
        SetBox(sheet.rectTransform, Vector2.zero, new Vector2(1140f, 590f));
        Text title = NewText(sheet.transform, "Level Up Title", "Choose a Run Passive", 48, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        GameUiTheme.Title(title);
        SetBox(title.rectTransform, new Vector2(0f, 227f), new Vector2(850f, 68f));
        Text subtitle = NewText(sheet.transform, "Level Up Subtitle", "Your choice lasts for this expedition.", 22, TextAnchor.MiddleCenter, GameUiTheme.Muted);
        SetBox(subtitle.rectTransform, new Vector2(0f, 172f), new Vector2(760f, 37f));
        GameUiTheme.Rule(sheet.transform, 140f, 990f, GameUiTheme.Brass);

        for (int i = 0; i < passiveChoiceButtons.Length; i++)
        {
            int choice = i;
            Button card = CreateButton(sheet.transform, "", new Vector2((i - 1) * 332f, -40f),
                () => ChoosePassive(choice), new Vector2(306f, 309f));
            card.name = "Passive Card " + (i + 1);
            passiveChoiceButtons[i] = card;
            passiveAccents[i] = NewImage(card.transform, "Accent", GameUiTheme.Gold);
            SetBox(passiveAccents[i].rectTransform, new Vector2(0f, 140f), new Vector2(267f, 3f));
            Image medallion = GameUiTheme.Plate(NewImage(card.transform, "Medallion", Color.white), Color.white);
            SetBox(medallion.rectTransform, new Vector2(0f, 76f), new Vector2(78f, 78f));
            passiveIcons[i] = NewImage(medallion.transform, "Passive Icon", Color.white);
            SetBox(passiveIcons[i].rectTransform, Vector2.zero, new Vector2(52f, 52f));
            passiveNames[i] = NewText(card.transform, "Passive Name", "", 31, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
            GameUiTheme.Title(passiveNames[i]);
            SetBox(passiveNames[i].rectTransform, new Vector2(0f, -3f), new Vector2(270f, 48f));
            passiveEffects[i] = NewText(card.transform, "Passive Effect", "", 22, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
            SetBox(passiveEffects[i].rectTransform, new Vector2(0f, -67f), new Vector2(252f, 66f));
            Text key = NewText(card.transform, "Choice Key", (i + 1).ToString(), 20, TextAnchor.MiddleCenter, GameUiTheme.Muted);
            SetBox(key.rectTransform, new Vector2(0f, -124f), new Vector2(54f, 33f));
        }
        levelUpScreen.SetActive(false);
    }
}
