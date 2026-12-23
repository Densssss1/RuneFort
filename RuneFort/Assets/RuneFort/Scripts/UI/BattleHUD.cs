using UnityEngine;
using UnityEngine.UI;

public class BattleHUD : MonoBehaviour
{
    [Header("Верхня панель")]
    public Text timerText;
    public Text scoreText;
    public GameObject doubleEnergyIcon;
    public Button pauseButton;
    public Button hudMusicButton;
    public Image hudMusicIcon;
    public Button hudSfxButton;
    public Image hudSfxIcon;

    [Header("Іконки звуку")]
    public Sprite musicOnSprite;
    public Sprite musicOffSprite;
    public Sprite sfxOnSprite;
    public Sprite sfxOffSprite;

    [Header("Енергія")]
    public Image energyFillImage;
    public Text energyValueText;

    [Header("4 слоти руки + наступна карта")]
    public Button[] cardButtons = new Button[4];
    public Image[] cardArtImages = new Image[4];
    public Image[] cardSelectionGlows = new Image[4];
    public Text[] cardCostTexts = new Text[4];
    public Image nextCardImage;

    [Header("Підказка")]
    public Text hintText;

    [Header("Стартова панель запуску бою")]
    public GameObject startOverlayPanel;
    public Button startMatchButton;
    public Button startQuitButton;

    [Header("Панель паузи")]
    public GameObject pausePanel;
    public Button resumeButton;
    public Button pauseMusicButton;
    public Text pauseMusicLabel;
    public Image pauseMusicIcon;
    public Button pauseSfxButton;
    public Text pauseSfxLabel;
    public Image pauseSfxIcon;
    public Button pauseRestartButton;
    public Button pauseMenuButton;
    public Button pauseQuitButton;

    [Header("Екран завершення матчу")]
    public GameObject endGamePanel;
    public Image endBannerImage;
    public Sprite victoryBannerSprite;
    public Sprite defeatBannerSprite;
    public Sprite drawBannerSprite;
    public Text endScoreText;
    public Button restartButton;
    public Button menuButton;
    public Button endQuitButton;

    [Header("Контролер вибору карт")]
    public CardDeployController deployController;

    void Start()
    {
        for (int i = 0; i < cardButtons.Length; i++)
        {
            int idx = i;
            if (cardButtons[i] != null)
            {
                cardButtons[i].onClick.RemoveAllListeners();
                cardButtons[i].onClick.AddListener(() =>
                {
                    if (deployController != null)
                        deployController.ToggleSelectSlot(idx);
                });
            }
        }

        BindButton(startMatchButton, () =>
        {
            MatchManager.Instance?.StartMatch();
            if (startOverlayPanel != null)
                startOverlayPanel.SetActive(false);
        });
        BindButton(startQuitButton, () => MatchManager.Instance?.QuitGame());

        BindButton(pauseButton, () => MatchManager.Instance?.TogglePause());
        BindButton(resumeButton, () => MatchManager.Instance?.SetPaused(false));
        BindButton(pauseRestartButton, () => MatchManager.Instance?.RestartMatch());
        BindButton(pauseMenuButton, () => MatchManager.Instance?.GoToMainMenu());
        BindButton(pauseQuitButton, () => MatchManager.Instance?.QuitGame());

        BindButton(hudMusicButton, () => MusicManager.Instance?.ToggleMute());
        BindButton(pauseMusicButton, () => MusicManager.Instance?.ToggleMute());
        BindButton(hudSfxButton, () => SoundFXManager.Instance?.ToggleMute());
        BindButton(pauseSfxButton, () => SoundFXManager.Instance?.ToggleMute());

        BindButton(restartButton, () => MatchManager.Instance?.RestartMatch());
        BindButton(menuButton, () => MatchManager.Instance?.GoToMainMenu());
        BindButton(endQuitButton, () => MatchManager.Instance?.QuitGame());

        if (pausePanel != null)
            pausePanel.SetActive(false);
        if (endGamePanel != null)
            endGamePanel.SetActive(false);

        if (MatchManager.Instance != null)
        {
            MatchManager.Instance.OnMatchStarted += HandleMatchStarted;
            MatchManager.Instance.OnPauseChanged += HandlePauseChanged;
            MatchManager.Instance.OnMatchEnded += HandleMatchEnded;
            MatchManager.Instance.playerDeck.OnHandChanged += RefreshHandSprites;
            RefreshHandSprites();

            if (startOverlayPanel != null)
            {
                bool showStart = !MatchManager.Instance.IsMatchRunning && MatchManager.Instance.Result == MatchResult.None;
                startOverlayPanel.SetActive(showStart);
            }
        }

        if (MusicManager.Instance != null)
            MusicManager.Instance.OnMuteChanged += HandleMusicMuteChanged;
        if (SoundFXManager.Instance != null)
            SoundFXManager.Instance.OnMuteChanged += HandleSfxMuteChanged;

        RefreshAudioUI();
    }

    void OnDestroy()
    {
        if (MatchManager.Instance != null)
        {
            MatchManager.Instance.OnMatchStarted -= HandleMatchStarted;
            MatchManager.Instance.OnPauseChanged -= HandlePauseChanged;
            MatchManager.Instance.OnMatchEnded -= HandleMatchEnded;
            MatchManager.Instance.playerDeck.OnHandChanged -= RefreshHandSprites;
        }

        if (MusicManager.Instance != null)
            MusicManager.Instance.OnMuteChanged -= HandleMusicMuteChanged;
        if (SoundFXManager.Instance != null)
            SoundFXManager.Instance.OnMuteChanged -= HandleSfxMuteChanged;
    }

    private static void BindButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    private void HandleMatchStarted()
    {
        if (startOverlayPanel != null)
            startOverlayPanel.SetActive(false);
    }

    private void HandlePauseChanged(bool paused)
    {
        if (pausePanel != null)
            pausePanel.SetActive(paused);
        RefreshAudioUI();
    }

    private void HandleMusicMuteChanged(bool muted) => RefreshAudioUI();
    private void HandleSfxMuteChanged(bool muted) => RefreshAudioUI();

    private void RefreshAudioUI()
    {
        bool musicMuted = MusicManager.Instance != null && MusicManager.Instance.IsMuted;
        bool sfxMuted = SoundFXManager.Instance != null && SoundFXManager.Instance.IsMuted;

        Sprite musicSp = musicMuted ? musicOffSprite : musicOnSprite;
        Sprite sfxSp = sfxMuted ? sfxOffSprite : sfxOnSprite;

        SetSprite(hudMusicIcon, musicSp);
        SetSprite(pauseMusicIcon, musicSp);
        SetSprite(hudSfxIcon, sfxSp);
        SetSprite(pauseSfxIcon, sfxSp);

        SetLabel(pauseMusicLabel, musicMuted ? "Музика: ВИМК" : "Музика: УВІМК");
        SetLabel(pauseSfxLabel, sfxMuted ? "Ефекти: ВИМК" : "Ефекти: УВІМК");

        TintButton(pauseMusicButton, musicMuted);
        TintButton(pauseSfxButton, sfxMuted);
    }

    private static void SetSprite(Image img, Sprite sp)
    {
        if (img != null && sp != null)
            img.sprite = sp;
    }

    private static void SetLabel(Text t, string value)
    {
        if (t != null) t.text = value;
    }

    private static void TintButton(Button btn, bool muted)
    {
        if (btn == null || btn.targetGraphic == null) return;
        btn.targetGraphic.color = muted
            ? new Color(0.72f, 0.56f, 0.56f, 0.96f)
            : Color.white;
    }

    void Update()
    {
        MatchManager mm = MatchManager.Instance;
        if (mm == null) return;

        if (pauseButton != null)
            pauseButton.interactable = mm.IsMatchRunning;

        if (timerText != null)
        {
            int totalSec = Mathf.CeilToInt(mm.RemainingTime);
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            timerText.text = $"{mins:00}:{secs:00}";
            timerText.color = mm.IsDoubleEnergy ? new Color(1f, 0.85f, 0.25f) : Color.white;
        }

        if (doubleEnergyIcon != null)
            doubleEnergyIcon.SetActive(mm.IsDoubleEnergy && mm.IsMatchRunning);

        if (scoreText != null)
            scoreText.text = $"{mm.PlayerCrowns}  :  {mm.EnemyCrowns}";

        EnergySystem e = mm.playerEnergy;
        if (energyFillImage != null)
            energyFillImage.fillAmount = e.maxEnergy > 0f ? e.CurrentEnergy / e.maxEnergy : 0f;
        if (energyValueText != null)
            energyValueText.text = $"{e.CurrentEnergyInt} / {(int)e.maxEnergy}";

        int selected = deployController != null ? deployController.SelectedSlot : -1;
        for (int i = 0; i < 4; i++)
        {
            CardData card = mm.playerDeck.GetCardAt(i);
            bool canAfford = mm.IsMatchRunning && !mm.IsPaused && card != null && e.CanAfford(card.energyCost);

            if (cardArtImages[i] != null)
                cardArtImages[i].color = canAfford ? Color.white : new Color(0.45f, 0.45f, 0.50f, 1f);

            if (cardSelectionGlows[i] != null)
                cardSelectionGlows[i].enabled = (selected == i);
        }

        if (hintText != null)
        {
            if (!mm.IsMatchRunning)
            {
                hintText.text = mm.Result == MatchResult.None ? "Натисни PLAY, щоб розпочати бій!" : "";
            }
            else if (mm.IsPaused)
            {
                hintText.text = "Пауза  •  P / Esc — продовжити  •  M — музика";
            }
            else if (selected >= 0)
            {
                CardData selCard = mm.playerDeck.GetCardAt(selected);
                if (selCard != null)
                {
                    if (!e.CanAfford(selCard.energyCost))
                        hintText.text = $"Недостатньо енергії для {selCard.displayName} ({selCard.energyCost})";
                    else if (selCard.kind == CardKind.Spell)
                        hintText.text = $"Обрано {selCard.displayName} — клікни будь-де на арені (ПКМ — скасувати)";
                    else
                        hintText.text = $"Обрано {selCard.displayName} — клікни по синій зоні зліва чи справа (ПКМ — скасувати)";
                }
            }
            else
            {
                hintText.text = "Карти (1–4)  •  P / Esc — пауза  •  M — музика";
            }
        }
    }

    private void RefreshHandSprites()
    {
        MatchManager mm = MatchManager.Instance;
        if (mm == null) return;

        for (int i = 0; i < 4; i++)
        {
            CardData c = mm.playerDeck.GetCardAt(i);
            if (cardArtImages[i] != null)
            {
                cardArtImages[i].sprite = c != null ? c.cardSprite : null;
                cardArtImages[i].enabled = c != null && c.cardSprite != null;
            }
            if (cardCostTexts[i] != null)
                cardCostTexts[i].text = c != null ? c.energyCost.ToString() : "";
        }

        if (nextCardImage != null)
        {
            CardData next = mm.playerDeck.NextCard;
            nextCardImage.sprite = next != null ? next.cardSprite : null;
            nextCardImage.enabled = next != null && next.cardSprite != null;
        }
    }

    private void HandleMatchEnded(MatchResult res)
    {
        if (startOverlayPanel != null)
            startOverlayPanel.SetActive(false);
        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (endGamePanel == null) return;
        endGamePanel.SetActive(true);

        if (endBannerImage != null)
        {
            if (res == MatchResult.Victory && victoryBannerSprite != null)
                endBannerImage.sprite = victoryBannerSprite;
            else if (res == MatchResult.Defeat && defeatBannerSprite != null)
                endBannerImage.sprite = defeatBannerSprite;
            else if (drawBannerSprite != null)
                endBannerImage.sprite = drawBannerSprite;
        }

        if (endScoreText != null && MatchManager.Instance != null)
            endScoreText.text = $"Рахунок башт: {MatchManager.Instance.PlayerCrowns} — {MatchManager.Instance.EnemyCrowns}";
    }
}
