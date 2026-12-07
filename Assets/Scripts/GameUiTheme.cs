using UnityEngine;
using UnityEngine.UI;

public static class GameUiTheme
{
    public static readonly Color Ink = new Color32(15, 20, 32, 255);
    public static readonly Color Panel = new Color32(24, 30, 45, 255);
    public static readonly Color Brass = new Color32(151, 111, 63, 255);
    public static readonly Color Gold = new Color32(239, 195, 126, 255);
    public static readonly Color Ivory = new Color32(255, 242, 217, 255);
    public static readonly Color Muted = new Color32(190, 186, 183, 255);
    public static readonly Color Ruby = new Color32(224, 88, 106, 255);
    public static readonly Color Frost = new Color32(100, 204, 221, 255);
    public static readonly Color Amethyst = new Color32(183, 148, 236, 255);
    public static readonly Color Scrim = new Color32(7, 10, 20, 205);

    static Font body, display;
    static Sprite frame, gradient;

    public static Font Body => body != null ? body : body = LoadFont("Segoe UI", "Liberation Sans", "Arial");
    public static Font Display => display != null ? display : display = LoadFont("Georgia", "Cambria", "Liberation Serif");

    static Font LoadFont(params string[] names)
    {
        Font font = Font.CreateDynamicFontFromOSFont(names, 24);
        return font != null && font.HasCharacter('A') ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    public static Image Plate(Image image, Color tint)
    {
        if (frame == null) frame = BuildFrame();
        image.sprite = frame;
        image.type = Image.Type.Sliced;
        image.color = tint;
        return image;
    }

    public static void StyleButton(Button button, Color tint)
    {
        Image image = button.GetComponent<Image>();
        Plate(image, tint);
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color32(255, 215, 164, 255);
        colors.selectedColor = new Color32(255, 225, 180, 255);
        colors.pressedColor = new Color32(206, 166, 119, 255);
        colors.disabledColor = new Color32(131, 130, 136, 205);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
    }

    public static void Title(Text label)
    {
        label.font = Display;
        label.fontStyle = FontStyle.Bold;
        label.color = Ivory;
    }

    public static void Shadow(Text label)
    {
        Shadow shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color32(6, 8, 15, 230);
        shadow.effectDistance = new Vector2(1f, -2f);
    }

    public static Image CreateImage(Transform parent, string name, Color color, bool raycast = false)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    public static Text Label(Transform parent, string name, string content, int size, TextAnchor alignment, Color color)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = Body;
        text.text = content;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    public static void Box(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public static void Stretch(RectTransform rect, Vector2 inset = default)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = inset;
        rect.offsetMax = -inset;
    }

    public static void Rule(Transform parent, float y, float width, Color color)
    {
        Image line = CreateImage(parent, "Divider", color);
        Box(line.rectTransform, new Vector2(0f, y), new Vector2(width, 1f));
        Image diamond = CreateImage(parent, "Divider Diamond", color);
        Box(diamond.rectTransform, new Vector2(0f, y), Vector2.one * 7f);
        diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    public static void Gradient(Image image, bool fadeToTop)
    {
        if (gradient == null)
        {
            var texture = new Texture2D(1, 64, TextureFormat.RGBA32, false) { name = "UI vertical gradient" };
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[64];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, i / 63f));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            gradient = Sprite.Create(texture, new Rect(0f, 0f, 1f, 64f), Vector2.one * 0.5f);
        }
        image.sprite = gradient;
        image.type = Image.Type.Simple;
        image.rectTransform.localRotation = fadeToTop ? Quaternion.identity : Quaternion.Euler(0f, 0f, 180f);
    }

    static Sprite BuildFrame()
    {
        const int size = 48;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int u = Mathf.Min(x, size - 1 - x);
                int v = Mathf.Min(y, size - 1 - y);
                int edge = Mathf.Min(u, v);
                if (u + v < 5) continue;
                Color32 color = edge <= 1 || u + v <= 6 ? Brass :
                    edge == 2 ? new Color32(6, 8, 14, 255) :
                    edge == 3 || u + v == 9 ? new Color32(88, 69, 58, 255) :
                    new Color32(24, 30, 45, 255);
                if ((u == 6 && v <= 7 && v >= 4) || (v == 6 && u <= 7 && u >= 4))
                    color = Gold;
                pixels[y * size + x] = color;
            }
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Brass-cut UI frame" };
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, 100f, 0,
            SpriteMeshType.FullRect, new Vector4(10f, 10f, 10f, 10f));
    }
}
