using UnityEngine;

/// <summary>
/// Synthesised sound effects (no audio files needed yet): horns, punches, police siren,
/// engine hum and a soft city ambience. Replace with recorded audio later.
/// </summary>
public static class SoundFx
{
    private const int Rate = 22050;
    private static AudioClip horn, punch, siren, engine, ambience, pickup, success, fail;

    private static AudioClip Make(string name, float seconds, System.Func<float, float> wave, bool loop = false)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f);
        if (!loop)
        {
            int fade = Mathf.Min(n / 10, 400);
            for (int i = 0; i < fade; i++) { data[i] *= i / (float)fade; data[n - 1 - i] *= i / (float)fade; }
        }
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static float Sq(float t, float f) => Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t));
    private static float Saw(float t, float f) => 2f * (t * f - Mathf.Floor(t * f + 0.5f));
    private static float Hash(float t) => Mathf.Repeat(Mathf.Sin(t * 12.9898f * 43758.5453f) * 43758.5453f, 1f) * 2f - 1f;

    public static AudioClip HornClip => horn ??= Make("Horn", 0.45f, t => 0.22f * (Sq(t, 415f) + Sq(t, 520f)) * 0.5f);
    public static AudioClip PunchClip => punch ??= Make("Punch", 0.18f, t => Hash(t) * Mathf.Exp(-t * 30f) * 0.8f + Mathf.Sin(2 * Mathf.PI * 90f * t) * Mathf.Exp(-t * 20f) * 0.6f);
    public static AudioClip SirenClip => siren ??= Make("Siren", 2f, t => 0.18f * Mathf.Sin(2 * Mathf.PI * (650f + 250f * Mathf.Sin(2 * Mathf.PI * 0.5f * t)) * t), true);
    public static AudioClip EngineClip => engine ??= Make("Engine", 1f, t => 0.25f * Saw(t, 55f) + 0.12f * Saw(t, 110f) + 0.05f * Hash(t), true);
    public static AudioClip AmbienceClip => ambience ??= Make("City", 6f, t => 0.05f * Hash(t) * (0.6f + 0.4f * Mathf.Sin(t * 0.7f)) + 0.03f * Sq(t, 420f) * (Mathf.Repeat(t, 3.1f) < 0.25f ? 1f : 0f), true);
    public static AudioClip PickupClip => pickup ??= Make("Pickup", 0.3f, t => 0.3f * Mathf.Sin(2 * Mathf.PI * (660f + 600f * t) * t));
    public static AudioClip SuccessClip => success ??= Make("Success", 1.2f, t => 0.25f * Mathf.Sin(2 * Mathf.PI * (t < 0.3f ? 523f : t < 0.6f ? 659f : 784f) * t) * Mathf.Exp(-Mathf.Repeat(t, 0.3f) * 3f));
    public static AudioClip FailClip => fail ??= Make("Fail", 1.0f, t => 0.25f * Sq(t, t < 0.5f ? 220f : 165f) * 0.5f * Mathf.Exp(-Mathf.Repeat(t, 0.5f) * 2f));

    public static void Play(AudioClip clip, Vector3 pos, float volume = 1f, float pitch = 1f)
    {
        if (!Application.isPlaying) return;
        GameObject go = new GameObject("Sfx " + clip.name);
        go.transform.position = pos;
        var src = go.AddComponent<AudioSource>();
        src.clip = clip; src.volume = volume; src.pitch = pitch; src.spatialBlend = 0.85f; src.maxDistance = 120f; src.rolloffMode = AudioRolloffMode.Linear;
        src.Play();
        Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
    }

    public static void Horn(Vector3 pos, float pitch = 1f) => Play(HornClip, pos, 0.7f, pitch);
    public static void Punch(Vector3 pos) => Play(PunchClip, pos, 0.9f, Random.Range(0.9f, 1.1f));
    public static void UiPickup() { if (Camera.main != null) Play(PickupClip, Camera.main.transform.position, 0.6f); }
    public static void UiSuccess() { if (Camera.main != null) Play(SuccessClip, Camera.main.transform.position, 0.7f); }
    public static void UiFail() { if (Camera.main != null) Play(FailClip, Camera.main.transform.position, 0.7f); }

    public static AudioSource Loop(GameObject host, AudioClip clip, float volume, float spatial = 1f)
    {
        var src = host.AddComponent<AudioSource>();
        src.clip = clip; src.loop = true; src.volume = volume; src.spatialBlend = spatial; src.maxDistance = 150f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.Play();
        return src;
    }
}
