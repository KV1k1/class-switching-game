using UnityEngine;

public sealed class LandscapeSurfaceLifetime : MonoBehaviour
{
    public Texture2D texture;
    public Material material;
    public Mesh mesh;

    void OnDestroy()
    {
        Destroy(texture);
        Destroy(material);
        Destroy(mesh);
    }
}
