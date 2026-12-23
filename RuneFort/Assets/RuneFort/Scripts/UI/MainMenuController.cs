using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    public Button playButton;
    public Button quitButton;
    public string battleSceneName = "BattleArena";

    [Header("Звук у меню")]
    public Button musicButton;
    public Image musicIconImage;
    public Sprite musicOnSprite;
    public Sprite musicOffSprite;

    public Button sfxButton;
    public Image sfxIconImage;
    public Sprite sfxOnSprite;
    public Sprite sfxOffSprite;

    void Start()
    {
        Time.timeScale = 1f;

        if (playButton != null)
        {
            playButton.onClick.RemoveAllListeners();
            playButton.onClick.AddListener(StartGame);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(QuitGame);
        }

        if (musicButton != null)
        {
            musicButton.onClick.RemoveAllListeners();
            musicButton.onClick.AddListener(ToggleMusic);
        }

        if (sfxButton != null)
        {
            sfxButton.onClick.RemoveAllListeners();
            sfxButton.onClick.AddListener(ToggleSfx);
        }

        if (MusicManager.Instance != null)
            MusicManager.Instance.OnMuteChanged += HandleMusicMuteChanged;

        RefreshAudioIcons();
    }

    void OnDestroy()
    {
        if (MusicManager.Instance != null)
            MusicManager.Instance.OnMuteChanged -= HandleMusicMuteChanged;
    }

    private void HandleMusicMuteChanged(bool muted)
    {
        RefreshAudioIcons();
    }

    public void ToggleMusic()
    {
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.ToggleMute();
        }
        else
        {
            bool next = PlayerPrefs.GetInt(MusicManager.MutePrefKey, 0) == 0;
            PlayerPrefs.SetInt(MusicManager.MutePrefKey, next ? 1 : 0);
            PlayerPrefs.Save();
            RefreshAudioIcons();
        }
    }

    public void ToggleSfx()
    {
        if (SoundFXManager.Instance != null)
        {
            SoundFXManager.Instance.ToggleMute();
        }
        else
        {
            bool next = PlayerPrefs.GetInt(SoundFXManager.MutePrefKey, 0) == 0;
            PlayerPrefs.SetInt(SoundFXManager.MutePrefKey, next ? 1 : 0);
            PlayerPrefs.Save();
        }
        RefreshAudioIcons();
    }

    private void RefreshAudioIcons()
    {
        bool musicMuted = MusicManager.Instance != null
            ? MusicManager.Instance.IsMuted
            : PlayerPrefs.GetInt(MusicManager.MutePrefKey, 0) == 1;

        bool sfxMuted = SoundFXManager.Instance != null
            ? SoundFXManager.Instance.IsMuted
            : PlayerPrefs.GetInt(SoundFXManager.MutePrefKey, 0) == 1;

        if (musicIconImage != null)
        {
            Sprite sp = musicMuted ? musicOffSprite : musicOnSprite;
            if (sp != null) musicIconImage.sprite = sp;
        }

        if (sfxIconImage != null)
        {
            Sprite sp = sfxMuted ? sfxOffSprite : sfxOnSprite;
            if (sp != null) sfxIconImage.sprite = sp;
        }
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        MatchManager.AutoStartNextLoad = true;
        SceneManager.LoadScene(battleSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
