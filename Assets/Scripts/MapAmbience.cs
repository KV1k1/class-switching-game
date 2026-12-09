using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class MapAmbience : MonoBehaviour
{
    const string ClipFolder = "TestamentAudio/";
    const float FadeSeconds = 1.6f;
    AudioSource source;
    float fullVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;

        string clipName;
        float volume;
        switch (scene.name)
        {
            case "HubScene":
                clipName = "AmbienceSanctuary";
                volume = 0.054f;
                break;
            case ExpeditionScenes.Pinehollow:
                clipName = "AmbiencePinehollow";
                volume = 0.046f;
                break;
            case ExpeditionScenes.Winter:
                clipName = "AmbienceFrostpine";
                volume = 0.050f;
                break;
            default:
                return;
        }

        AudioClip clip = Resources.Load<AudioClip>(ClipFolder + clipName);
        if (clip == null)
        {
            Debug.LogWarning("Missing map ambience clip: " + clipName);
            return;
        }

        GameObject root = new GameObject("Map Ambience");
        SceneManager.MoveGameObjectToScene(root, scene);
        MapAmbience ambience = root.AddComponent<MapAmbience>();
        ambience.fullVolume = volume;
        ambience.source = root.AddComponent<AudioSource>();
        ambience.source.playOnAwake = false;
        ambience.source.spatialBlend = 0f;
        ambience.source.loop = true;
        ambience.source.priority = 110;
        ambience.source.clip = clip;
        ambience.source.volume = 0f;
        ambience.source.Play();
    }

    void Update()
    {
        float target = fullVolume * (Time.timeScale <= 0f ? 0.55f : 1f);
        source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * fullVolume / FadeSeconds);
    }
}
