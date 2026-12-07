using UnityEngine;

public static class SanctuaryCloudNoise
{
    const int Resolution = 64;

    public static Texture3D Create()
    {
        var random = new System.Random(5801);
        var billows = new NoiseGrid(5, random);
        var folds = new NoiseGrid(10, random);
        var swirls = new NoiseGrid(19, random);
        var wisps = new NoiseGrid(31, random);
        var voxels = new Color32[Resolution * Resolution * Resolution];
        int index = 0;
        for (int z = 0; z < Resolution; z++)
        {
            for (int y = 0; y < Resolution; y++)
            {
                for (int x = 0; x < Resolution; x++)
                {
                    var position = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) / Resolution;
                    voxels[index++] = new Color32(billows.Sample(position), folds.Sample(position),
                        swirls.Sample(position), wisps.Sample(position));
                }
            }
        }

        var texture = new Texture3D(Resolution, Resolution, Resolution, TextureFormat.RGBA32, false)
        {
            name = "Sanctuary cloud density",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Repeat
        };
        texture.SetPixels32(voxels);
        texture.Apply(false, true);
        return texture;
    }

    sealed class NoiseGrid
    {
        readonly int size;
        readonly float[] values;

        public NoiseGrid(int size, System.Random random)
        {
            this.size = size;
            values = new float[size * size * size];
            for (int i = 0; i < values.Length; i++)
                values[i] = (float)random.NextDouble();
        }

        public byte Sample(Vector3 position)
        {
            Vector3 cell = position * size;
            Vector3Int low = Vector3Int.FloorToInt(cell);
            Vector3 fraction = cell - (Vector3)low;
            float x = Mathf.SmoothStep(0f, 1f, fraction.x);
            float y = Mathf.SmoothStep(0f, 1f, fraction.y);
            float z = Mathf.SmoothStep(0f, 1f, fraction.z);
            int nextX = (low.x + 1) % size;
            int nextY = (low.y + 1) % size;
            int nextZ = (low.z + 1) % size;

            float lower = Mathf.Lerp(
                Mathf.Lerp(Value(low.x, low.y, low.z), Value(nextX, low.y, low.z), x),
                Mathf.Lerp(Value(low.x, nextY, low.z), Value(nextX, nextY, low.z), x), y);
            float upper = Mathf.Lerp(
                Mathf.Lerp(Value(low.x, low.y, nextZ), Value(nextX, low.y, nextZ), x),
                Mathf.Lerp(Value(low.x, nextY, nextZ), Value(nextX, nextY, nextZ), x), y);
            return (byte)Mathf.RoundToInt(Mathf.Lerp(lower, upper, z) * 255f);
        }

        float Value(int x, int y, int z) => values[(z * size + y) * size + x];
    }
}
