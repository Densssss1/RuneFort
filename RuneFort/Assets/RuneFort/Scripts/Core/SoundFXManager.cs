using System;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundFXManager : MonoBehaviour
{
    public const string MutePrefKey = "RF_SfxMuted";

    public static SoundFXManager Instance { get; private set; }

    [Range(0f, 1f)] public float masterVolume = 0.35f;

    private AudioSource sfxSource;
    private bool isMuted;

    private AudioClip clipDeploy;
    private AudioClip clipHit;
    private AudioClip clipShoot;
    private AudioClip clipFireball;
    private AudioClip clipHeal;
    private AudioClip clipTowerFall;
    private AudioClip clipVictory;
    private AudioClip clipDefeat;

    public bool IsMuted => isMuted;
    public event Action<bool> OnMuteChanged;

    void Awake()
    {
        Instance = this;
        isMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;

        sfxSource = GetComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.mute = isMuted;

        clipDeploy    = MakeSweep("Deploy", 360f, 720f, 0.14f, 0.25f, false);
        clipHit       = MakeSweep("Hit", 190f, 70f, 0.08f, 0.22f, true);
        clipShoot     = MakeSweep("Shoot", 640f, 280f, 0.09f, 0.16f, false);
        clipFireball  = MakeSweep("Fireball", 160f, 42f, 0.35f, 0.38f, true);
        clipHeal      = MakeChord("Heal", new[] { 523.25f, 659.25f, 783.99f }, 0.36f, 0.24f);
        clipTowerFall = MakeSweep("TowerFall", 120f, 32f, 0.55f, 0.42f, true);
        clipVictory   = MakeChord("Victory", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.65f, 0.28f);
        clipDefeat    = MakeChord("Defeat", new[] { 311.13f, 277.18f, 233.08f }, 0.65f, 0.28f);
    }

    public void ToggleMute()
    {
        SetMuted(!isMuted);
    }

    public void SetMuted(bool muted)
    {
        isMuted = muted;
        PlayerPrefs.SetInt(MutePrefKey, isMuted ? 1 : 0);
        PlayerPrefs.Save();

        if (sfxSource != null)
            sfxSource.mute = isMuted;

        OnMuteChanged?.Invoke(isMuted);
    }

    public void PlayDeploy()         => Play(clipDeploy, 0.85f);
    public void PlayHit()            => Play(clipHit, 0.55f);
    public void PlayShoot()          => Play(clipShoot, 0.55f);
    public void PlayFireball()       => Play(clipFireball, 1.0f);
    public void PlayHeal()           => Play(clipHeal, 0.9f);
    public void PlayTowerDestroyed() => Play(clipTowerFall, 1.0f);
    public void PlayVictory()        => Play(clipVictory, 1.0f);
    public void PlayDefeat()         => Play(clipDefeat, 1.0f);

    private void Play(AudioClip clip, float scale)
    {
        if (isMuted) return;
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip, masterVolume * scale);
    }

    private static AudioClip MakeSweep(string name, float fStart, float fEnd, float duration, float amp, bool addNoise)
    {
        const int sr = 22050;
        int len = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
        float[] data = new float[len];
        float phase = 0f;
        System.Random rng = new System.Random(name.GetHashCode());

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float env = Mathf.Sin(Mathf.Min(1f, t * 12f) * Mathf.PI * 0.5f) * (1f - t) * (1f - t);
            float freq = Mathf.Lerp(fStart, fEnd, t);
            phase += 2f * Mathf.PI * freq / sr;
            float s = Mathf.Sin(phase);
            if (addNoise)
                s = s * 0.6f + ((float)rng.NextDouble() * 2f - 1f) * 0.4f;
            data[i] = Mathf.Clamp(s * env * amp, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(name, len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip MakeChord(string name, float[] freqs, float duration, float amp)
    {
        const int sr = 22050;
        int len = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
        float[] data = new float[len];

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float env = Mathf.Sin(Mathf.Min(1f, t * 10f) * Mathf.PI * 0.5f) * (1f - t);
            float sum = 0f;
            for (int f = 0; f < freqs.Length; f++)
            {
                float delay = f * 0.08f;
                if (t < delay) continue;
                float lt = (float)i / sr;
                sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * lt);
            }
            data[i] = Mathf.Clamp((sum / freqs.Length) * env * amp, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(name, len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}
