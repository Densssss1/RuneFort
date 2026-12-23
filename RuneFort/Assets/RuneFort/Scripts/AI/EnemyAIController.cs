using UnityEngine;

public class EnemyAIController : MonoBehaviour
{
    [Header("Темп та поведінка ШІ")]
    public float initialDelay = 3.2f;
    public float minDecisionInterval = 2.3f;
    public float maxDecisionInterval = 3.7f;
    [Range(0f, 1f)] public float suboptimalMoveChance = 0.22f;
    [Range(0f, 1f)] public float counterPushChance = 0.30f;
    [Range(0f, 1f)] public float comboPushChance = 0.45f;

    private float decisionTimer;
    private float spellCooldownTimer;

    // Підтримка комбо-атаки (танк попереду + підтримка позаду)
    private bool pendingSupport;
    private Lane pendingSupportLane;
    private float pendingSupportTimer;

    void Start()
    {
        decisionTimer = initialDelay;
        spellCooldownTimer = 5f;
        pendingSupport = false;
    }

    void Update()
    {
        MatchManager mm = MatchManager.Instance;
        if (mm == null || !mm.IsMatchRunning || mm.IsPaused) return;

        if (spellCooldownTimer > 0f)
            spellCooldownTimer -= Time.deltaTime;

        // Завершуємо комбо: через ~1.2 с після танка докидаємо лучника або кажана позаду
        if (pendingSupport)
        {
            pendingSupportTimer -= Time.deltaTime;
            if (pendingSupportTimer <= 0f)
            {
                pendingSupport = false;
                TrySpawnSupportBehindTank(mm, pendingSupportLane);
                decisionTimer = Random.Range(minDecisionInterval, maxDecisionInterval);
                return;
            }
        }

        decisionTimer -= Time.deltaTime;
        if (decisionTimer > 0f) return;

        // Легке динамічне підлаштування темпу, щоб матч був живим, але не душив гравця
        float pacingMult = 1.0f;
        if (mm.EnemyCrowns > mm.PlayerCrowns) pacingMult = 1.25f;
        else if (mm.PlayerCrowns > mm.EnemyCrowns) pacingMult = 0.88f;

        decisionTimer = Random.Range(minDecisionInterval, maxDecisionInterval) * pacingMult;
        MakeDecision(mm);
    }

    private void MakeDecision(MatchManager mm)
    {
        EnergySystem energy = mm.enemyEnergy;
        DeckManager deck = mm.enemyDeck;
        if (energy == null || deck == null) return;

        // 1. Скануємо поле бою: загрози гравця та поранені союзники бота
        int leftThreat = 0, rightThreat = 0;
        int leftNearTower = 0, rightNearTower = 0;
        bool leftHasAir = false, rightHasAir = false;
        Vector3 leftClusterPos = Vector3.zero, rightClusterPos = Vector3.zero;

        int injuredAllies = 0;
        Vector3 injuredCenter = Vector3.zero;
        bool injuredTankInCombat = false;

        for (int i = 0; i < CombatEntity.ActiveEntities.Count; i++)
        {
            CombatEntity e = CombatEntity.ActiveEntities[i];
            if (e == null || !e.IsAlive || e.isBuilding) continue;

            if (e.team == Team.Player)
            {
                if (e.transform.position.y < -0.35f) continue;

                if (e.transform.position.x < 0f)
                {
                    leftThreat++;
                    leftClusterPos += e.transform.position;
                    if (e.movementLayer == MovementLayer.Air) leftHasAir = true;
                    if (e.transform.position.y > 0.65f) leftNearTower++;
                }
                else
                {
                    rightThreat++;
                    rightClusterPos += e.transform.position;
                    if (e.movementLayer == MovementLayer.Air) rightHasAir = true;
                    if (e.transform.position.y > 0.65f) rightNearTower++;
                }
            }
            else if (e.team == Team.Enemy)
            {
                float hpRatio = e.maxHp > 0f ? e.currentHp / e.maxHp : 1f;
                if (hpRatio < 0.68f)
                {
                    injuredAllies++;
                    injuredCenter += e.transform.position;
                    if (e.maxHp >= 900f && hpRatio < 0.58f)
                        injuredTankInCombat = true;
                }
            }
        }

        // 2. Розумне лікування (Heal Aura) для своїх поранених юнітів у бою
        if (spellCooldownTimer <= 0f && (injuredAllies >= 2 || injuredTankInCombat))
        {
            int healSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Spell && c.isHealSpell);
            if (healSlot >= 0 && Random.value > suboptimalMoveChance)
            {
                Vector3 healPos = injuredCenter / Mathf.Max(1, injuredAllies);
                PlaySpellSlot(mm, healSlot, healPos);
                spellCooldownTimer = 9.5f;
                return;
            }
        }

        // 3. Fireball по скупченню (3+ юнітів або 2+ прямо біля ворожої башти)
        bool goodFireball = (leftThreat >= 3 || rightThreat >= 3 || leftNearTower >= 2 || rightNearTower >= 2);
        if (spellCooldownTimer <= 0f && goodFireball && Random.value > suboptimalMoveChance)
        {
            int fbSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Spell && !c.isHealSpell);
            if (fbSlot >= 0)
            {
                bool targetLeft = (leftThreat > rightThreat) || (leftThreat == rightThreat && leftNearTower >= rightNearTower);
                Vector3 rawPos = targetLeft
                    ? (leftClusterPos / Mathf.Max(1, leftThreat))
                    : (rightClusterPos / Mathf.Max(1, rightThreat));
                // Легке випередження + невелика «людська» похибка
                Vector3 targetPos = rawPos + new Vector3(Random.Range(-0.35f, 0.35f), 0.35f, 0f);
                PlaySpellSlot(mm, fbSlot, targetPos);
                spellCooldownTimer = 10.5f;
                return;
            }
        }

        // 4. Реакція на атаку гравця (захист або хитрий контр-пуш по іншій лінії)
        if (leftThreat > 0 || rightThreat > 0)
        {
            Lane threatLane = leftThreat >= rightThreat ? Lane.Left : Lane.Right;
            int threatCount = Mathf.Max(leftThreat, rightThreat);
            bool needAntiAir = threatLane == Lane.Left ? leftHasAir : rightHasAir;

            // Якщо загроза помірна і є запас енергії — інколи контратакуємо протилежну лінію!
            if (threatCount == 1 && energy.CurrentEnergy >= 6.0f && Random.value < counterPushChance)
            {
                Lane oppositeLane = (threatLane == Lane.Left) ? Lane.Right : Lane.Left;
                int counterSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Unit && (c.movementLayer == MovementLayer.Air || c.allowedTargets == TargetMask.Buildings));
                if (counterSlot < 0)
                    counterSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Unit);

                if (counterSlot >= 0)
                {
                    PlayUnitSlot(mm, counterSlot, oppositeLane, false);
                    return;
                }
            }

            // Інакше захищаємо лінію під загрозою
            int defSlot = -1;
            if (Random.value > suboptimalMoveChance)
            {
                if (needAntiAir)
                    defSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Unit && (c.allowedTargets & TargetMask.Air) != 0);
                if (defSlot < 0)
                    defSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Unit && c.allowedTargets != TargetMask.Buildings);
            }
            if (defSlot < 0)
                defSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Unit);

            if (defSlot >= 0)
            {
                PlayUnitSlot(mm, defSlot, threatLane, true);
                return;
            }
        }

        // 5. Планова атака або комбо-пуш (Танк + Підтримка)
        float comboThreshold = energy.IsDoubleEnergy ? 6.5f : 7.5f;
        if (energy.CurrentEnergy >= comboThreshold && Random.value < comboPushChance)
        {
            int tankSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Unit && c.maxHp >= 600f);
            if (tankSlot >= 0)
            {
                Lane attackLane = ChooseInterestingAttackLane(mm);
                PlayUnitSlot(mm, tankSlot, attackLane, false);
                pendingSupport = true;
                pendingSupportLane = attackLane;
                pendingSupportTimer = 1.25f;
                return;
            }
        }

        float pushThreshold = energy.IsDoubleEnergy ? 5.5f : 6.2f;
        if (energy.CurrentEnergy < pushThreshold) return;

        Lane laneToPush = ChooseInterestingAttackLane(mm);
        int atkSlot = -1;
        if (Random.value > suboptimalMoveChance)
            atkSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Unit && (c.allowedTargets == TargetMask.Buildings || c.movementLayer == MovementLayer.Air));
        if (atkSlot < 0)
            atkSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Unit);

        if (atkSlot >= 0)
            PlayUnitSlot(mm, atkSlot, laneToPush, false);
    }

    private void TrySpawnSupportBehindTank(MatchManager mm, Lane lane)
    {
        EnergySystem energy = mm.enemyEnergy;
        DeckManager deck = mm.enemyDeck;
        if (energy == null || deck == null) return;

        int supSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Unit && (c.attackRange > 1.8f || c.movementLayer == MovementLayer.Air));
        if (supSlot < 0)
            supSlot = FindCardSlot(deck, energy, c => c.kind == CardKind.Unit && c.energyCost <= 3);

        if (supSlot >= 0)
            PlayUnitSlot(mm, supSlot, lane, true);
    }

    private Lane ChooseInterestingAttackLane(MatchManager mm)
    {
        if (Random.value < 0.30f)
            return Random.value < 0.5f ? Lane.Left : Lane.Right;

        float leftHp = mm.playerTowerLeft != null && mm.playerTowerLeft.IsAlive ? mm.playerTowerLeft.currentHp : 99999f;
        float rightHp = mm.playerTowerRight != null && mm.playerTowerRight.IsAlive ? mm.playerTowerRight.currentHp : 99999f;
        if (Mathf.Approximately(leftHp, rightHp))
            return Random.value < 0.5f ? Lane.Left : Lane.Right;
        return leftHp < rightHp ? Lane.Left : Lane.Right;
    }

    private int FindCardSlot(DeckManager deck, EnergySystem energy, System.Predicate<CardData> match)
    {
        int start = Random.Range(0, 4);
        for (int k = 0; k < 4; k++)
        {
            int i = (start + k) % 4;
            CardData c = deck.GetCardAt(i);
            if (c != null && energy.CanAfford(c.energyCost) && match(c))
                return i;
        }
        return -1;
    }

    private void PlayUnitSlot(MatchManager mm, int slot, Lane lane, bool behindLine)
    {
        CardData card = mm.enemyDeck.GetCardAt(slot);
        if (card == null || !mm.enemyEnergy.TrySpend(card.energyCost)) return;

        float laneX = lane == Lane.Left ? -4.20f : 4.20f;
        float spawnY = behindLine ? 1.85f : 1.05f;
        Vector3 pos = new Vector3(laneX + Random.Range(-0.35f, 0.35f), spawnY + Random.Range(-0.18f, 0.18f), 0f);

        mm.SpawnUnitFromCard(card, Team.Enemy, pos, lane);
        mm.enemyDeck.CycleSlot(slot);
    }

    private void PlaySpellSlot(MatchManager mm, int slot, Vector3 targetPos)
    {
        CardData card = mm.enemyDeck.GetCardAt(slot);
        if (card == null || !mm.enemyEnergy.TrySpend(card.energyCost)) return;

        SpellCaster.Cast(card, Team.Enemy, targetPos);
        mm.enemyDeck.CycleSlot(slot);
    }
}
