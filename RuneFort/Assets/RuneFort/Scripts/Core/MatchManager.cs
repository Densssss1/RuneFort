using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance { get; private set; }
    public static bool AutoStartNextLoad = false;

    [Header("Правила матчу")]
    public float matchDurationSeconds = 240f;
    public float doubleEnergyLastSeconds = 60f;
    public bool waitForStartButton = true;

    [Header("Енергія та колоди")]
    public EnergySystem playerEnergy = new EnergySystem();
    public EnergySystem enemyEnergy = new EnergySystem();
    public DeckManager playerDeck = new DeckManager();
    public DeckManager enemyDeck = new DeckManager();

    [Header("Посилання на сцену")]
    public Transform unitsContainer;
    public Transform[] waypointsLeft;
    public Transform[] waypointsRight;

    [Header("Споруди")]
    public BuildingController playerKeep;
    public BuildingController playerTowerLeft;
    public BuildingController playerTowerRight;
    public BuildingController enemyKeep;
    public BuildingController enemyTowerLeft;
    public BuildingController enemyTowerRight;

    [Header("Спільні візуали")]
    public Sprite ringBlueSprite;
    public Sprite ringRedSprite;
    public GameObject hitVfxPrefab;
    public GameObject fireballVfxPrefab;

    public float RemainingTime { get; private set; }
    public bool IsMatchRunning { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsDoubleEnergy => RemainingTime <= doubleEnergyLastSeconds;
    public int PlayerCrowns { get; private set; }
    public int EnemyCrowns { get; private set; }
    public MatchResult Result { get; private set; } = MatchResult.None;

    public event Action OnMatchStarted;
    public event Action<bool> OnPauseChanged;
    public event Action<MatchResult> OnMatchEnded;

    void Awake()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        Instance = this;
        CombatEntity.ActiveEntities.RemoveAll(e => e == null);
    }

    void Start()
    {
        RemainingTime = matchDurationSeconds;
        PlayerCrowns = 0;
        EnemyCrowns = 0;
        Result = MatchResult.None;
        IsPaused = false;
        Time.timeScale = 1f;

        // Гарантована реєстрація всіх 6 споруд незалежно від порядку Awake/OnEnable
        RegisterBuilding(playerKeep);
        RegisterBuilding(playerTowerLeft);
        RegisterBuilding(playerTowerRight);
        RegisterBuilding(enemyKeep);
        RegisterBuilding(enemyTowerLeft);
        RegisterBuilding(enemyTowerRight);

        bool autoStart = AutoStartNextLoad || !waitForStartButton;
        AutoStartNextLoad = false;
        IsMatchRunning = autoStart;

        // Збалансований темп енергії: цікавий бій без перекосу на користь бота
        playerEnergy.startEnergy = 5.5f;
        playerEnergy.baseRegenPerSecond = 0.52f;
        enemyEnergy.startEnergy = 3.5f;
        enemyEnergy.baseRegenPerSecond = 0.40f;

        playerEnergy.Initialize();
        enemyEnergy.Initialize();
        playerDeck.Initialize(true);
        enemyDeck.Initialize(true);

        if (IsMatchRunning)
            OnMatchStarted?.Invoke();
    }

    private static void RegisterBuilding(BuildingController b)
    {
        if (b != null && b.IsAlive && !CombatEntity.ActiveEntities.Contains(b))
            CombatEntity.ActiveEntities.Add(b);
    }

    public void StartMatch()
    {
        if (IsMatchRunning || Result != MatchResult.None) return;
        IsMatchRunning = true;
        SetPaused(false);
        SoundFXManager.Instance?.PlayDeploy();
        OnMatchStarted?.Invoke();
    }

    public void TogglePause()
    {
        if (!IsMatchRunning) return;
        SetPaused(!IsPaused);
    }

    public void SetPaused(bool paused)
    {
        if (paused && !IsMatchRunning) return;
        if (IsPaused == paused && Mathf.Approximately(Time.timeScale, paused ? 0f : 1f))
            return;

        IsPaused = paused;
        Time.timeScale = IsPaused ? 0f : 1f;
        OnPauseChanged?.Invoke(IsPaused);
    }

    void Update()
    {
        if (!IsMatchRunning || IsPaused) return;

        RemainingTime = Mathf.Max(0f, RemainingTime - Time.deltaTime);
        bool x2 = IsDoubleEnergy;

        playerEnergy.Tick(Time.deltaTime, x2);
        enemyEnergy.Tick(Time.deltaTime, x2);

        if (RemainingTime <= 0f)
            ResolveTimeUp();
    }

    public bool TryPlayPlayerCard(int slotIndex, Vector3 worldPos)
    {
        if (!IsMatchRunning || IsPaused) return false;
        CardData card = playerDeck.GetCardAt(slotIndex);
        if (card == null) return false;
        if (!playerEnergy.CanAfford(card.energyCost)) return false;

        if (card.kind == CardKind.Unit)
        {
            if (worldPos.y > 0.15f) return false;
            if (!playerEnergy.TrySpend(card.energyCost)) return false;

            Lane lane = worldPos.x < 0f ? Lane.Left : Lane.Right;
            float clampedX = lane == Lane.Left
                ? Mathf.Clamp(worldPos.x, -5.6f, -1.8f)
                : Mathf.Clamp(worldPos.x, 1.8f, 5.4f);
            float clampedY = Mathf.Clamp(worldPos.y, -3.7f, -1.25f);

            SpawnUnitFromCard(card, Team.Player, new Vector3(clampedX, clampedY, 0f), lane);
            playerDeck.CycleSlot(slotIndex);
            SoundFXManager.Instance?.PlayDeploy();
            return true;
        }
        else
        {
            if (!playerEnergy.TrySpend(card.energyCost)) return false;

            Vector3 clampedPos = new Vector3(
                Mathf.Clamp(worldPos.x, -6.2f, 5.6f),
                Mathf.Clamp(worldPos.y, -4.5f, 4.2f),
                0f
            );
            SpellCaster.Cast(card, Team.Player, clampedPos);
            playerDeck.CycleSlot(slotIndex);
            return true;
        }
    }

    public void SpawnUnitFromCard(CardData card, Team team, Vector3 worldPos, Lane lane)
    {
        if (card == null || card.unitPrefab == null) return;

        Transform[] wps = lane == Lane.Left ? waypointsLeft : waypointsRight;
        Sprite ring = team == Team.Player ? ringBlueSprite : ringRedSprite;
        int count = Mathf.Max(1, card.spawnCount);

        for (int i = 0; i < count; i++)
        {
            Vector3 offset = count > 1
                ? new Vector3(Mathf.Cos(i * 2.1f) * 0.4f, Mathf.Sin(i * 2.1f) * 0.3f, 0f)
                : Vector3.zero;

            GameObject go = Instantiate(card.unitPrefab, worldPos + offset, Quaternion.identity, unitsContainer);
            UnitController unit = go.GetComponent<UnitController>();
            if (unit != null)
                unit.InitializeFromCard(card, team, lane, wps, ring);
        }
    }

    public void OnBuildingDestroyed(BuildingController bld)
    {
        if (!IsMatchRunning || bld == null) return;

        if (bld.team == Team.Enemy)
        {
            PlayerCrowns = bld.isMainKeep ? 3 : Mathf.Min(3, PlayerCrowns + 1);
            if (bld.isMainKeep)
                EndMatch(MatchResult.Victory);
        }
        else
        {
            EnemyCrowns = bld.isMainKeep ? 3 : Mathf.Min(3, EnemyCrowns + 1);
            if (bld.isMainKeep)
                EndMatch(MatchResult.Defeat);
        }
    }

    private void ResolveTimeUp()
    {
        if (PlayerCrowns > EnemyCrowns) { EndMatch(MatchResult.Victory); return; }
        if (EnemyCrowns > PlayerCrowns) { EndMatch(MatchResult.Defeat); return; }

        float pHp = SumTeamBuildingHp(Team.Player);
        float eHp = SumTeamBuildingHp(Team.Enemy);
        if (Mathf.Abs(pHp - eHp) < 1f)
            EndMatch(MatchResult.Draw);
        else
            EndMatch(pHp > eHp ? MatchResult.Victory : MatchResult.Defeat);
    }

    private float SumTeamBuildingHp(Team team)
    {
        float sum = 0f;
        BuildingController[] all = { playerKeep, playerTowerLeft, playerTowerRight, enemyKeep, enemyTowerLeft, enemyTowerRight };
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].team == team && all[i].IsAlive)
                sum += all[i].currentHp;
        }
        return sum;
    }

    private void EndMatch(MatchResult res)
    {
        if (!IsMatchRunning) return;
        IsPaused = false;
        Time.timeScale = 1f;
        OnPauseChanged?.Invoke(false);

        IsMatchRunning = false;
        Result = res;

        if (res == MatchResult.Victory) SoundFXManager.Instance?.PlayVictory();
        else SoundFXManager.Instance?.PlayDefeat();

        OnMatchEnded?.Invoke(res);
    }

    public void RestartMatch()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AutoStartNextLoad = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AutoStartNextLoad = false;
        if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            SceneManager.LoadScene("MainMenu");
        else
            SceneManager.LoadScene(0);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
