using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MusicManager : MonoBehaviour
{
    public const string MutePrefKey = "RF_MusicMuted";

    public static MusicManager Instance { get; private set; }

    [Header("Фонова музика")]
    public AudioClip menuMusic;
    public AudioClip battleMusic;

    [Header("Гучність")]
    [Range(0f, 1f)] public float menuVolume = 0.42f;
    [Range(0f, 1f)] public float battleVolume = 0.28f;

    private AudioSource musicSource;
    private bool isMuted;

    public bool IsMuted => isMuted;
    public event Action<bool> OnMuteChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        isMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;

        musicSource = GetComponent<AudioSource>();
        if (musicSource == null)
            musicSource = gameObject.AddComponent<AudioSource>();

        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;

        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplySceneMusic(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Update()
    {
        if (RuneFortInput.WasMuteKeyPressedThisFrame())
            ToggleMute();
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

        if (musicSource != null)
            musicSource.mute = isMuted;

        OnMuteChanged?.Invoke(isMuted);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySceneMusic(scene.name);
    }

    private void ApplySceneMusic(string sceneName)
    {
        if (musicSource == null) return;

        bool isBattle = sceneName == "BattleArena";
        AudioClip targetClip = isBattle ? battleMusic : menuMusic;
        float targetVolume = isBattle ? battleVolume : menuVolume;

        musicSource.volume = targetVolume;
        musicSource.mute = isMuted;

        if (targetClip != null && musicSource.clip != targetClip)
        {
            musicSource.clip = targetClip;
            musicSource.Play();
        }
        else if (targetClip != null && !musicSource.isPlaying)
        {
            musicSource.Play();
        }
    }
}
