using UnityEngine;

// Paints the playable plane at world scale so trail edges and clearings blend into the ground.
public sealed class LandscapeSurface
{
    readonly Color32[] pixels;
    readonly int resolution;
    readonly float halfSize;
    readonly float metresPerPixel;
    readonly float groundGrain;
    readonly float trailFeather;

    public LandscapeSurface(float halfSize, Color shade, Color sunlit, int resolution = 1024,
        float groundGrain = 0.62f, float trailFeather = 0.95f)
    {
        this.halfSize = halfSize;
        this.resolution = resolution;
        this.groundGrain = groundGrain;
        this.trailFeather = trailFeather;
        pixels = new Color32[resolution * resolution];
        metresPerPixel = 2f * halfSize / (resolution - 1);
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                Vector2 point = WorldPoint(x, y);
                float broad = Mathf.PerlinNoise(point.x * 0.13f + 32f, point.y * 0.13f + 60f);
                float grain = Mathf.PerlinNoise(point.x * 2.4f + 70f, point.y * 2.4f + 12f);
                pixels[y * resolution + x] = Color.Lerp(shade, sunlit,
                    Mathf.Clamp01(0.52f + (broad - 0.5f) * 0.65f + (grain - 0.5f) * groundGrain));
            }
        }
    }

    public void AddTrail(Vector3[] points, float halfWidth, Color color)
    {
        for (int i = 1; i < points.Length; i++)
            Paint(new Vector2(points[i - 1].x, points[i - 1].z),
                new Vector2(points[i].x, points[i].z), halfWidth, color);
    }

    public void AddClearing(Vector3 center, float radius, Color color)
    {
        Vector2 point = new Vector2(center.x, center.z);
        Paint(point, point, radius, color);
    }

    void Paint(Vector2 start, Vector2 end, float radius, Color color)
    {
        float margin = radius + trailFeather + 0.45f;
        int left = ToPixel(Mathf.Min(start.x, end.x) - margin);
        int right = ToPixel(Mathf.Max(start.x, end.x) + margin);
        int bottom = ToPixel(Mathf.Min(start.y, end.y) - margin);
        int top = ToPixel(Mathf.Max(start.y, end.y) + margin);
        Vector2 delta = end - start;
        float lengthSquared = delta.sqrMagnitude;
        for (int y = bottom; y <= top; y++)
        {
            for (int x = left; x <= right; x++)
            {
                Vector2 point = WorldPoint(x, y);
                float t = lengthSquared > 0.0001f ? Mathf.Clamp01(Vector2.Dot(point - start, delta) / lengthSquared) : 0f;
                float distance = Vector2.Distance(point, start + delta * t);
                if (distance > margin) continue;
                float wear = Mathf.PerlinNoise(point.x * 0.58f + 25f, point.y * 0.58f + 17f);
                float weight = Mathf.SmoothStep(0f, 1f, 1f - (distance - radius + (wear - 0.5f) * 0.85f) / trailFeather);
                int index = y * resolution + x;
                float grain = Mathf.PerlinNoise(point.x * 2.75f + 15f, point.y * 2.75f + 38f);
                float brightness = Mathf.Lerp(0.93f, 1.07f, wear) + (grain - 0.5f) * groundGrain * 0.1f;
                pixels[index] = Color.Lerp(pixels[index], color * brightness, weight * 0.94f);
            }
        }
    }

    public void Apply(Renderer ground, Transform lifetime, bool ownsMesh = false)
    {
        if (ground == null) return;
        Texture2D texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true);
        texture.name = "Painted landscape surface";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;
        texture.anisoLevel = 4;
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        Material material = new Material(ground.sharedMaterial) { name = texture.name, color = Color.white };
        material.mainTexture = texture;
        material.mainTextureScale = Vector2.one;
        material.mainTextureOffset = Vector2.zero;
        MeshFilter filter = ground.GetComponent<MeshFilter>();
        Mesh surface = ownsMesh ? filter.sharedMesh : Object.Instantiate(filter.sharedMesh);
        Vector3[] vertices = surface.vertices;
        var uv = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 world = filter.transform.TransformPoint(vertices[i]);
            uv[i] = new Vector2(world.x + halfSize, world.z + halfSize) / (halfSize * 2f);
        }
        surface.uv = uv;
        filter.sharedMesh = surface;
        material.SetFloat("_Smoothness", 0.04f);
        ground.sharedMaterial = material;
        LandscapeSurfaceLifetime cleanup = lifetime.gameObject.AddComponent<LandscapeSurfaceLifetime>();
        cleanup.texture = texture;
        cleanup.material = material;
        cleanup.mesh = surface;
    }

    int ToPixel(float world) => Mathf.Clamp(Mathf.RoundToInt((world + halfSize) / metresPerPixel), 0, resolution - 1);
    Vector2 WorldPoint(int x, int y) => new Vector2(x * metresPerPixel - halfSize, y * metresPerPixel - halfSize);
}
