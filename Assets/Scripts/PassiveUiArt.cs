using UnityEngine;

public static class PassiveUiArt
{
    const int Size = 56;
    static readonly Sprite[] icons = new Sprite[4];

    public static Color Accent(RunPassive passive)
    {
        switch (passive)
        {
            case RunPassive.Vitality: return GameUiTheme.Ruby;
            case RunPassive.Fleetfoot: return GameUiTheme.Frost;
            case RunPassive.Siphon: return GameUiTheme.Amethyst;
            default: return GameUiTheme.Gold;
        }
    }

    public static Sprite Icon(RunPassive passive)
    {
        int index = (int)passive;
        if (icons[index] != null) return icons[index];
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = passive + " sigil" };
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[Size * Size];
        Color accent = Accent(passive);
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                var p = new Vector2((x + 0.5f) / Size * 2f - 1f, (y + 0.5f) / Size * 2f - 1f);
                float distance = Shape(passive, p);
                float glow = Mathf.SmoothStep(0.31f, 0f, Mathf.InverseLerp(0f, 0.32f, distance));
                float edge = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(-0.022f, 0.042f, distance));
                Color pixel = Color.Lerp(accent, GameUiTheme.Ivory, Mathf.Clamp01(0.30f + p.y * 0.43f));
                pixel.a = Mathf.Max(edge, glow);
                pixels[y * Size + x] = pixel;
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return icons[index] = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), Vector2.one * 0.5f);
    }

    static float Shape(RunPassive passive, Vector2 p)
    {
        switch (passive)
        {
            case RunPassive.Vitality:
                // A shield surrounds the healing cross.
                float shield = Mathf.Max(Mathf.Abs(p.x) - 0.56f + Mathf.Max(0f, -p.y) * 0.56f, Mathf.Abs(p.y) - 0.58f);
                float cross = Mathf.Min(Box(p, 0.13f, 0.35f), Box(p, 0.33f, 0.12f));
                return Mathf.Min(Mathf.Abs(shield) - 0.054f, cross);
            case RunPassive.Fleetfoot:
                float wing = Mathf.Abs(p.y - (0.40f - p.x * 0.73f)) - 0.078f;
                float sweep = Mathf.Abs(p.y - (0.06f - p.x * 0.54f)) - 0.066f;
                return Mathf.Max(Mathf.Min(wing, sweep), Mathf.Abs(p.x + 0.075f) - 0.64f);
            case RunPassive.Siphon:
                float drop = Mathf.Max((p - Vector2.down * 0.18f).magnitude - 0.43f, p.y - 0.78f);
                float point = Mathf.Max(Mathf.Abs(p.x) + p.y * 0.55f - 0.33f, Mathf.Abs(p.y - 0.23f) - 0.48f);
                return Mathf.Min(drop, point);
            default:
                float jewel = Mathf.Abs(p.x) * 1.45f + Mathf.Abs(p.y) - 0.69f;
                float streak = Mathf.Abs(p.x + 0.56f) + Mathf.Abs(p.y - 0.29f) - 0.17f;
                return Mathf.Min(Mathf.Abs(jewel) - 0.057f, Mathf.Min(streak, jewel + 0.28f));
        }
    }

    static float Box(Vector2 p, float x, float y) => Mathf.Max(Mathf.Abs(p.x) - x, Mathf.Abs(p.y) - y);
}
