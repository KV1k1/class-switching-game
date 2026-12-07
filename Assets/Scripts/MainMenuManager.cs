using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    Transform menuRoot;
    GameObject settingsPanel;
    Text currentSchemeText;
    Button clickButton, wasdButton;

    void Start()
    {
        BuildSettingsMenu();
    }

    public void PlayGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("HubScene");
    }

    public void QuitGame()
    {
        Debug.Log("Game Quit!");
        Application.Quit();
    }

    void BuildSettingsMenu()
    {
        GameObject playButton = GameObject.Find("PlayButton");
        GameObject quitButton = GameObject.Find("QuitButton");
        if (playButton == null || quitButton == null)
        {
            Debug.LogError("Main menu PlayButton or QuitButton was not found.");
            return;
        }

        menuRoot = playButton.transform.parent;
        CanvasScaler scaler = menuRoot.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        foreach (TMPro.TMP_Text oldTitle in menuRoot.GetComponentsInChildren<TMPro.TMP_Text>())
            oldTitle.enabled = false;
        Image sceneArt = menuRoot.Find("Panel")?.GetComponent<Image>();
        if (sceneArt != null)
        {
            sceneArt.color = Color.white;
            sceneArt.raycastTarget = false;
            sceneArt.preserveAspect = true;
        }

        Image fade = GameUiTheme.CreateImage(menuRoot, "Bottom Shade", new Color32(9, 12, 24, 245));
        fade.rectTransform.SetSiblingIndex(1);
        fade.rectTransform.anchorMin = Vector2.zero;
        fade.rectTransform.anchorMax = new Vector2(1f, 0.52f);
        fade.rectTransform.offsetMin = fade.rectTransform.offsetMax = Vector2.zero;
        GameUiTheme.Gradient(fade, true);

        Image pedestal = GameUiTheme.Plate(GameUiTheme.CreateImage(menuRoot, "Menu Actions", Color.white), Color.white);
        pedestal.rectTransform.anchorMin = pedestal.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        pedestal.rectTransform.anchoredPosition = new Vector2(0f, 190f);
        pedestal.rectTransform.sizeDelta = new Vector2(348f, 270f);
        ConfigureAction(playButton.GetComponent<Button>(), pedestal.transform, "Play", new Vector2(0f, 79f), GameUiTheme.Gold);
        NewAction(pedestal.transform, "SettingsButton", "Settings", Vector2.zero, OpenSettings);
        ConfigureAction(quitButton.GetComponent<Button>(), pedestal.transform, "Quit", new Vector2(0f, -79f), Color.white);

        Image overlay = GameUiTheme.CreateImage(menuRoot, "Settings Window", GameUiTheme.Scrim, true);
        GameUiTheme.Stretch(overlay.rectTransform);
        settingsPanel = overlay.gameObject;
        Image panel = GameUiTheme.Plate(GameUiTheme.CreateImage(overlay.transform, "Settings Panel", Color.white), Color.white);
        GameUiTheme.Box(panel.rectTransform, Vector2.zero, new Vector2(760f, 475f));
        Text title = GameUiTheme.Label(panel.transform, "Settings Title", "Settings", 56, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        GameUiTheme.Title(title);
        GameUiTheme.Box(title.rectTransform, new Vector2(0f, 145f), new Vector2(660f, 80f));
        GameUiTheme.Rule(panel.transform, 88f, 650f, GameUiTheme.Brass);
        currentSchemeText = GameUiTheme.Label(panel.transform, "Current Input", "", 25, TextAnchor.MiddleCenter, GameUiTheme.Muted);
        GameUiTheme.Box(currentSchemeText.rectTransform, new Vector2(0f, 42f), new Vector2(650f, 51f));
        clickButton = NewAction(panel.transform, "ClickToMoveButton", "Click-to-Move", new Vector2(-165f, -37f), () => SelectScheme(InputScheme.ClickToMove));
        wasdButton = NewAction(panel.transform, "WASDButton", "WASD", new Vector2(165f, -37f), () => SelectScheme(InputScheme.Wasd));
        NewAction(panel.transform, "BackButton", "Back", new Vector2(0f, -143f), CloseSettings);
        RefreshSettings();
        settingsPanel.SetActive(false);
    }

    static Button NewAction(Transform parent, string name, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        var button = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
        ConfigureAction(button, parent, label, position, Color.white);
        button.onClick.AddListener(onClick);
        return button;
    }

    static void ConfigureAction(Button button, Transform parent, string label, Vector2 position, Color tint)
    {
        button.transform.SetParent(parent, false);
        button.transform.localScale = Vector3.one;
        GameUiTheme.Box((RectTransform)button.transform, position, new Vector2(288f, 61f));
        GameUiTheme.StyleButton(button, tint);
        Text text = GameUiTheme.Label(button.transform, "Label", label, 28, TextAnchor.MiddleCenter, GameUiTheme.Ivory);
        GameUiTheme.Title(text);
        GameUiTheme.Stretch(text.rectTransform);
    }

    void SelectScheme(InputScheme scheme)
    {
        InputSchemeSettings.Set(scheme);
        RefreshSettings();
    }

    void RefreshSettings()
    {
        InputScheme scheme = InputSchemeSettings.Current;
        currentSchemeText.text = "Input  ·  " + SchemeName(scheme);
        clickButton.image.color = scheme == InputScheme.ClickToMove ? GameUiTheme.Gold : Color.white;
        wasdButton.image.color = scheme == InputScheme.Wasd ? GameUiTheme.Gold : Color.white;
    }

    public void OpenSettings()
    {
        if (settingsPanel == null) return;
        RefreshSettings();
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    static string SchemeName(InputScheme scheme)
    {
        return scheme == InputScheme.Wasd ? "WASD" : "Click-to-Move";
    }

}
