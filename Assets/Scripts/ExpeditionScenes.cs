using UnityEngine.SceneManagement;

public static class ExpeditionScenes
{
    public const string Pinehollow = "SampleScene";
    public const string Winter = "WinterExpedition";
    public static bool InExpedition
    {
        get
        {
            string scene = SceneManager.GetActiveScene().name;
            return scene == Pinehollow || scene == Winter;
        }
    }
}
