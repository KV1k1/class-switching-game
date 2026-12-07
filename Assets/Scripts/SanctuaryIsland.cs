using System.Collections.Generic;
using UnityEngine;

public sealed class SanctuaryIsland : MonoBehaviour
{
    const int RimSegments = 36;
    const float GuardrailRadius = 0.94f;
    static readonly Vector3 Center = new Vector3(0f, 0f, 2.5f);
    static readonly Color[] CliffColors =
    {
        new Color(0.39f, 0.41f, 0.43f),
        new Color(0.44f, 0.46f, 0.48f),
        new Color(0.50f, 0.50f, 0.48f),
        new Color(0.47f, 0.49f, 0.50f),
        new Color(0.32f, 0.37f, 0.44f),
        new Color(0.40f, 0.38f, 0.32f)
    };

    readonly List<Material> islandMaterials = new List<Material>();
    Vector3[] border;
    CharacterController traveller;
    Material cloudSea;
    Material previousSkybox;
    Texture3D cloudNoise;
    Mesh cliffMesh;

    public Renderer Build(GameObject oldGround, CharacterController player)
    {
        traveller = player;
        var rim = new Vector3[RimSegments];
        border = new Vector3[RimSegments];
        for (int i = 0; i < rim.Length; i++)
        {
            float angle = i * 2f * Mathf.PI / rim.Length;
            rim[i] = PointAt(angle, 1f);
            border[i] = PointAt(angle, GuardrailRadius);
        }

        Renderer oldSurface = oldGround.GetComponent<Renderer>();
        Material groundMaterial = oldSurface.sharedMaterial;
        oldSurface.enabled = false;
        oldGround.GetComponent<Collider>().enabled = false;
        Renderer surface = BuildSurface(rim, groundMaterial);
        BuildCliffs(rim);
        BuildGuardrail();
        BuildCloudSea();
        return surface;
    }

    public Vector3 PointAt(float angle, float radius)
    {
        float irregularity = 1f + 0.047f * Mathf.Sin(3f * angle + 0.5f) + 0.029f * Mathf.Sin(7f * angle - 0.8f);
        return Center + new Vector3(28f * Mathf.Cos(angle), 0f, 31f * Mathf.Sin(angle)) * (radius * irregularity);
    }

    Renderer BuildSurface(Vector3[] rim, Material material)
    {
        var vertices = new Vector3[rim.Length + 1];
        vertices[0] = Center;
        rim.CopyTo(vertices, 1);
        var triangles = new int[rim.Length * 3];
        for (int i = 0; i < rim.Length; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = (i + 1) % rim.Length + 1;
            triangles[i * 3 + 2] = i + 1;
        }

        var surface = new Mesh { name = "Sanctuary turf", vertices = vertices, triangles = triangles };
        surface.RecalculateNormals();
        GameObject ground = AddChild("Island Ground", transform);
        ground.AddComponent<MeshFilter>().sharedMesh = surface;
        ground.AddComponent<MeshCollider>().sharedMesh = surface;
        MeshRenderer renderer = ground.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    void BuildCliffs(Vector3[] rim)
    {
        var random = new System.Random(348);
        Vector3[][] layers = { rim, new Vector3[rim.Length], new Vector3[rim.Length], new Vector3[rim.Length] };
        for (int i = 0; i < rim.Length; i++)
        {
            Vector3 radial = rim[i] - Center;
            layers[1][i] = rim[i] + Vector3.down * (0.9f + 0.45f * (float)random.NextDouble());
            layers[2][i] = Center + radial * (0.76f + 0.17f * (float)random.NextDouble()) +
                new Vector3(-1.3f, -5.2f - (float)random.NextDouble() * 3.2f, 0.4f);
            layers[3][i] = Center + radial * (0.39f + 0.16f * (float)random.NextDouble()) +
                new Vector3(-1.8f, -11.2f - (float)random.NextDouble() * 4.3f, -0.5f);
        }

        Vector3 basePoint = Center + new Vector3(-2.2f, -18.5f, -0.8f);
        var vertices = new List<Vector3>();
        var faces = new List<int>[CliffColors.Length];
        var materials = new Material[CliffColors.Length];
        for (int i = 0; i < materials.Length; i++)
        {
            faces[i] = new List<int>();
            materials[i] = MakeMaterial("Cliff strata", CliffColors[i]);
        }

        for (int i = 0; i < rim.Length; i++)
        {
            int next = (i + 1) % rim.Length;
            for (int level = 0; level < layers.Length - 1; level++)
            {
                int shade = level == 0 ? 5 : random.Next(5);
                AddFace(vertices, faces[shade], layers[level][i], layers[level][next], layers[level + 1][i]);
                AddFace(vertices, faces[level == 0 ? 5 : random.Next(5)],
                    layers[level][next], layers[level + 1][next], layers[level + 1][i]);
            }
            AddFace(vertices, faces[4], layers[3][i], layers[3][next], basePoint);
        }

        cliffMesh = new Mesh { name = "Faceted Sanctuary cliffs", subMeshCount = faces.Length };
        cliffMesh.SetVertices(vertices);
        for (int i = 0; i < faces.Length; i++) cliffMesh.SetTriangles(faces[i], i);
        cliffMesh.RecalculateNormals();
        GameObject cliffs = AddChild("Island Cliffs", transform);
        cliffs.AddComponent<MeshFilter>().sharedMesh = cliffMesh;
        cliffs.AddComponent<MeshRenderer>().sharedMaterials = materials;
        cliffMesh.UploadMeshData(true);
    }

    static void AddFace(List<Vector3> vertices, List<int> faces, Vector3 a, Vector3 b, Vector3 c)
    {
        int index = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        faces.Add(index);
        faces.Add(index + 1);
        faces.Add(index + 2);
    }

    void BuildGuardrail()
    {
        Transform boundary = AddChild("Sanctuary Guardrail", transform).transform;
        Material stone = MakeMaterial("Guardrail stone", new Color(0.57f, 0.54f, 0.47f));
        Material timber = MakeMaterial("Guardrail timber", new Color(0.37f, 0.26f, 0.17f));
        for (int i = 0; i < border.Length; i++)
        {
            Vector3 start = border[i];
            Vector3 end = border[(i + 1) % border.Length];
            Quaternion along = Quaternion.LookRotation(end - start);
            float length = Vector3.Distance(start, end);
            Transform section = AddChild("Guardrail Section", boundary).transform;
            section.SetPositionAndRotation((start + end) * 0.5f, along);

            var collision = section.gameObject.AddComponent<BoxCollider>();
            collision.center = new Vector3(0f, 4f, 0f);
            collision.size = new Vector3(0.35f, 10f, length + 0.45f);
            AddRailPiece(section, "Stone post", new Vector3(0f, 0.64f, -length * 0.5f),
                new Vector3(0.47f, 1.28f, 0.53f), stone);
            AddRailPiece(section, "Post cap", new Vector3(0f, 1.32f, -length * 0.5f),
                new Vector3(0.58f, 0.14f, 0.64f), stone);
            AddRailPiece(section, "Top rail", new Vector3(0f, 0.98f, 0f), new Vector3(0.21f, 0.18f, length), timber);
            AddRailPiece(section, "Bottom rail", new Vector3(0f, 0.44f, 0f), new Vector3(0.16f, 0.14f, length), timber);
        }
    }

    static void AddRailPiece(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name = name;
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = position;
        piece.transform.localScale = scale;
        Collider collider = piece.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        piece.GetComponent<Renderer>().sharedMaterial = material;
    }

    void BuildCloudSea()
    {
        Shader shader = Resources.Load<Shader>("SanctuaryCloudSea");
        if (shader == null) return;
        previousSkybox = RenderSettings.skybox;
        cloudSea = new Material(shader) { name = "Sanctuary cloud sea" };
        cloudNoise = SanctuaryCloudNoise.Create();
        cloudSea.SetTexture("_CloudNoise", cloudNoise);
        RenderSettings.skybox = cloudSea;
    }

    void LateUpdate()
    {
        if (traveller == null || !traveller.enabled) return;
        Vector3 position = traveller.transform.position;
        if (position.y >= -2f && IsInsideRim(position)) return;

        traveller.enabled = false;
        traveller.transform.position = HubWorldController.Arrival;
        traveller.enabled = true;
    }

    bool IsInsideRim(Vector3 point)
    {
        bool inside = false;
        for (int i = 0, j = border.Length - 1; i < border.Length; j = i++)
        {
            Vector3 a = border[i];
            Vector3 b = border[j];
            if ((a.z > point.z) == (b.z > point.z)) continue;
            float crossing = (b.x - a.x) * (point.z - a.z) / (b.z - a.z) + a.x;
            if (point.x < crossing) inside = !inside;
        }
        return inside;
    }

    Material MakeMaterial(string name, Color color)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
        material.SetFloat("_Smoothness", 0.04f);
        islandMaterials.Add(material);
        return material;
    }

    static GameObject AddChild(string name, Transform parent)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child;
    }

    void OnDestroy()
    {
        if (cloudSea != null && RenderSettings.skybox == cloudSea)
            RenderSettings.skybox = previousSkybox;
        Destroy(cloudSea);
        Destroy(cloudNoise);
        Destroy(cliffMesh);
        foreach (Material material in islandMaterials) Destroy(material);
    }
}
