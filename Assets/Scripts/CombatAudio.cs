using UnityEngine;

internal enum CombatCue
{
    Step, StepAlt, Swing, DoubleSlash, Whirl, BladeImpact, Leap, Landing, WarriorLanding, Shot, RapidShot, SpinFire,
    Smoke, Zap, FireCast, FireImpact, Frost, Blink, MeteorWarning, MeteorImpact, Spiral,
    Switch, Pickup, LevelUp, Wave, NpcTalk, NpcTalkAlt,
    VoiceAttack, VoiceAttackAlt, VoiceHeavy, VoiceHurt, VoiceHurtAlt, VoiceDeath,
    EnemyHit, ZombieAttack, ZombieDeath, WolfAttack, WolfDeath,
    BossWake, BossWarning, BossSlam, BossVolley, BossDeath,
    GolemWake, GolemWarning, GolemImpact, GolemDeath
}

internal sealed class CombatAudio : MonoBehaviour
{
    const int VoiceCount = 24;
    const string ClipFolder = "TestamentAudio/";
    static CombatAudio instance;

    readonly AudioClip[] clips = new AudioClip[System.Enum.GetValues(typeof(CombatCue)).Length];
    readonly float[] nextCue = new float[System.Enum.GetValues(typeof(CombatCue)).Length];
    readonly AudioSource[] sources = new AudioSource[VoiceCount];
    readonly double[] busyUntil = new double[VoiceCount];
    readonly System.Random variation = new System.Random();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetInstance() => instance = null;

    internal static void Play(CombatCue cue, Vector3 position, float volume = 0.6f,
        float interval = 0f, bool centered = false, int priority = 128)
    {
        if (instance == null)
            instance = new GameObject("Combat Audio").AddComponent<CombatAudio>();

        instance.Emit(cue, position, volume, interval, centered, priority);
    }

    void Emit(CombatCue cue, Vector3 position, float volume, float interval, bool centered, int priority)
    {
        int cueIndex = (int)cue;
        float now = Time.unscaledTime;
        if (now < nextCue[cueIndex]) return;

        // Avoid spending pooled voices on combat across the map.
        Camera camera = Camera.main;
        if (!centered && camera != null && (camera.transform.position - position).sqrMagnitude > 48f * 48f)
            return;

        double dspTime = AudioSettings.dspTime;
        int slot = FindVoice(priority, dspTime);
        if (slot < 0) return;

        CombatCue clipCue = cue;
        if (variation.Next(2) == 1)
        {
            clipCue = cue switch
            {
                CombatCue.Step => CombatCue.StepAlt,
                CombatCue.NpcTalk => CombatCue.NpcTalkAlt,
                CombatCue.VoiceAttack => CombatCue.VoiceAttackAlt,
                CombatCue.VoiceHurt => CombatCue.VoiceHurtAlt,
                _ => cue
            };
        }
        int clipIndex = (int)clipCue;
        AudioClip clip = clips[clipIndex];
        if (clip == null)
        {
            clip = Resources.Load<AudioClip>(ClipFolder + clipCue);
            if (clip == null)
            {
                nextCue[cueIndex] = float.PositiveInfinity;
                Debug.LogWarning("Missing combat audio clip: " + clipCue, this);
                return;
            }
            clips[clipIndex] = clip;
        }

        AudioSource source = sources[slot];
        if (source == null)
        {
            GameObject emitter = new GameObject("Combat Emitter");
            emitter.transform.SetParent(transform);
            source = emitter.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 11f;
            source.maxDistance = 48f;
            sources[slot] = source;
        }

        source.Stop();
        source.transform.position = position;
        source.clip = clip;
        source.spatialBlend = centered ? 0f : 0.8f;
        bool characterVoice = cue >= CombatCue.VoiceAttack && cue <= CombatCue.VoiceDeath;
        float randomPitch = (float)variation.NextDouble();
        source.pitch = characterVoice ? 0.99f + randomPitch * 0.05f : 0.93f + randomPitch * 0.14f;
        source.volume = volume;
        source.priority = priority;
        source.Play();
        busyUntil[slot] = dspTime + clip.length / source.pitch;
        nextCue[cueIndex] = now + interval;
    }

    int FindVoice(int priority, double dspTime)
    {
        int candidate = -1;
        for (int i = 0; i < VoiceCount; i++)
        {
            if (sources[i] == null || busyUntil[i] <= dspTime) return i;
            int current = sources[i].priority;
            if (current <= priority) continue;
            if (candidate < 0 || current > sources[candidate].priority ||
                (current == sources[candidate].priority && busyUntil[i] < busyUntil[candidate]))
                candidate = i;
        }
        return candidate;
    }
}
