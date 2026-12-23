using UnityEngine;

public class UnitController : CombatEntity
{
    [Header("Компоненти юніта")]
    public DungeonDirectionalAnimator directionalAnimator;
    public SpriteRenderer teamRingRenderer;
    public GameObject rangedProjectilePrefab;

    [Header("Параметри руху та бою")]
    public TargetMask allowedTargets = TargetMask.GroundAndBuildings;
    public float damage = 65f;
    public float attackRange = 1.1f;
    public float detectRange = 3.2f;
    public float attackCooldown = 1.1f;
    public float moveSpeed = 1.5f;

    private Transform[] laneWaypoints;
    private int waypointIndex;
    private int waypointStep = 1;
    private float attackTimer;
    private CombatEntity currentTarget;
    private float retargetTimer;
    private Lane assignedLane;

    // Захист від застрягання та бігу вперед-назад
    private Vector3 stuckAnchorPos;
    private float stuckTimer;
    private float ignoreUnitAggroTimer;
    private Vector2 lastMoveDir = Vector2.up;

    public void InitializeFromCard(CardData card, Team ownerTeam, Lane lane, Transform[] waypoints, Sprite ringSprite)
    {
        team = ownerTeam;
        assignedLane = lane;
        isBuilding = false;
        movementLayer = card.movementLayer;
        allowedTargets = card.allowedTargets;

        maxHp = card.maxHp;
        currentHp = card.maxHp;
        damage = card.damage;
        attackRange = card.attackRange;
        detectRange = card.detectRange;
        attackCooldown = card.attackCooldown;
        moveSpeed = card.moveSpeed;

        laneWaypoints = waypoints;
        waypointStep = (team == Team.Player) ? 1 : -1;
        waypointIndex = FindClosestAheadWaypoint(waypoints, team == Team.Player);
        stuckAnchorPos = transform.position;
        stuckTimer = 0f;
        ignoreUnitAggroTimer = 0f;
        lastMoveDir = (team == Team.Player) ? Vector2.up : Vector2.down;

        if (teamRingRenderer != null && ringSprite != null)
            teamRingRenderer.sprite = ringSprite;

        SpriteRenderer mainSr = GetComponent<SpriteRenderer>();
        if (mainSr != null)
            mainSr.sortingLayerName = movementLayer == MovementLayer.Air ? "AirUnits" : "Entities";

        if (directionalAnimator == null)
            directionalAnimator = GetComponent<DungeonDirectionalAnimator>();

        if (directionalAnimator != null)
        {
            directionalAnimator.SetDirectionFromVelocity(lastMoveDir);
            directionalAnimator.PlayWalk();
        }

        RefreshHpBarVisual();
    }

    private int FindClosestAheadWaypoint(Transform[] wps, bool goingUp)
    {
        if (wps == null || wps.Length == 0) return 0;
        float myY = transform.position.y;
        if (goingUp)
        {
            for (int i = 0; i < wps.Length; i++)
            {
                if (wps[i] != null && wps[i].position.y > myY + 0.2f)
                    return i;
            }
            return wps.Length;
        }
        else
        {
            for (int i = wps.Length - 1; i >= 0; i--)
            {
                if (wps[i] != null && wps[i].position.y < myY - 0.2f)
                    return i;
            }
            return -1;
        }
    }

    private void AdvancePassedWaypoints()
    {
        if (laneWaypoints == null || laneWaypoints.Length == 0) return;
        float myY = transform.position.y;

        while (waypointIndex >= 0 && waypointIndex < laneWaypoints.Length)
        {
            Transform wp = laneWaypoints[waypointIndex];
            if (wp == null)
            {
                waypointIndex += waypointStep;
                continue;
            }

            float distToWp = Vector2.Distance(transform.position, wp.position);
            bool reached = distToWp <= 0.45f;

            // Пропускаємо точки, які юніт уже пройшов по вертикалі (щоб ніколи не повертався назад)
            bool passedVertically = (waypointStep > 0)
                ? (wp.position.y <= myY + 0.12f)
                : (wp.position.y >= myY - 0.12f);

            // Якщо юніт близько до мосту і ще сильно зміщений по X, не пропускаємо вхід на міст, поки не наблизиться
            bool isBridgeWp = Mathf.Abs(wp.position.y) < 1.35f;
            bool farOffLaneX = Mathf.Abs(transform.position.x - wp.position.x) > 1.35f;
            if (passedVertically && isBridgeWp && farOffLaneX && movementLayer == MovementLayer.Ground)
            {
                // Пропускаємо тільки якщо вже точно перетнули цю точку по Y із запасом
                passedVertically = (waypointStep > 0)
                    ? (wp.position.y < myY - 0.35f)
                    : (wp.position.y > myY + 0.35f);
            }

            if (reached || passedVertically)
                waypointIndex += waypointStep;
            else
                break;
        }
    }

    private bool IsOnEnemySideOfRiver()
    {
        return (team == Team.Player)
            ? (transform.position.y >= 0.35f)
            : (transform.position.y <= -1.15f);
    }

    void Update()
    {
        if (isDead) return;
        if (MatchManager.Instance != null && MatchManager.Instance.IsPaused) return;
        if (MatchManager.Instance != null && !MatchManager.Instance.IsMatchRunning)
        {
            if (directionalAnimator != null) directionalAnimator.PlayIdle();
            return;
        }

        attackTimer -= Time.deltaTime;
        retargetTimer -= Time.deltaTime;
        if (ignoreUnitAggroTimer > 0f)
            ignoreUnitAggroTimer -= Time.deltaTime;

        // Постійно підтягуємо індекс маршруту вперед, навіть під час бою
        AdvancePassedWaypoints();

        // Скидаємо мертву або занадто далеку ціль (із гістерезисом, щоб не смикався на межі радіуса)
        if (currentTarget != null)
        {
            if (!currentTarget.IsAlive)
            {
                currentTarget = null;
            }
            else if (!currentTarget.isBuilding)
            {
                float d = GetDistanceToEntity(currentTarget);
                if (d > detectRange * 1.45f)
                    currentTarget = null;
            }
        }

        if (currentTarget == null || retargetTimer <= 0f)
        {
            currentTarget = FindBestTarget(currentTarget);
            retargetTimer = 0.3f;
        }

        if (currentTarget != null && currentTarget.IsAlive)
        {
            float dist = GetDistanceToEntity(currentTarget);
            bool canAttackBuildingFromHere = !currentTarget.isBuilding
                || movementLayer == MovementLayer.Air
                || IsOnEnemySideOfRiver();

            if (dist <= attackRange && canAttackBuildingFromHere)
            {
                // Юніт в атаці — скидаємо таймер застрягання
                stuckTimer = 0f;
                stuckAnchorPos = transform.position;

                Vector2 lookDir = (currentTarget.TargetPoint - TargetPoint);
                if (directionalAnimator != null)
                    directionalAnimator.SetDirectionFromVelocity(lookDir);

                if (attackTimer <= 0f)
                {
                    PerformAttack(currentTarget);
                    attackTimer = attackCooldown;
                }
                return;
            }

            bool hasMoreWaypoints = laneWaypoints != null && waypointIndex >= 0 && waypointIndex < laneWaypoints.Length;
            bool canGoDirectToBuilding = !hasMoreWaypoints || movementLayer == MovementLayer.Air || IsOnEnemySideOfRiver();

            if (!currentTarget.isBuilding || canGoDirectToBuilding)
            {
                MoveToward(currentTarget.transform.position);
                UpdateStuckWatchdog(false);
                return;
            }
        }

        FollowWaypoints();
        UpdateStuckWatchdog(true);
    }

    private void UpdateStuckWatchdog(bool followingWaypoints)
    {
        stuckTimer += Time.deltaTime;
        if (stuckTimer < 0.75f) return;

        float netMoved = Vector2.Distance(transform.position, stuckAnchorPos);
        stuckAnchorPos = transform.position;
        stuckTimer = 0f;

        // Якщо за 0.75 с юніт майже не просунувся (застряг або бігає вперед-назад) — примусово штовхаємо вперед
        if (netMoved < 0.16f)
        {
            if (followingWaypoints && laneWaypoints != null && waypointIndex >= 0 && waypointIndex < laneWaypoints.Length)
            {
                waypointIndex += waypointStep;
            }
            else if (currentTarget != null && !currentTarget.isBuilding)
            {
                currentTarget = FindNearestEnemyBuilding();
                ignoreUnitAggroTimer = 1.1f;
            }
            else
            {
                // Невеликий крок вперед по напрямку команди
                Vector3 nudge = new Vector3(0f, waypointStep * 0.25f, 0f);
                transform.position += nudge;
            }
        }
    }

    private void FollowWaypoints()
    {
        AdvancePassedWaypoints();

        if (laneWaypoints != null && waypointIndex >= 0 && waypointIndex < laneWaypoints.Length)
        {
            Transform wp = laneWaypoints[waypointIndex];
            if (wp != null)
            {
                MoveToward(wp.position);
                return;
            }
        }

        CombatEntity fallbackBuilding = FindNearestEnemyBuilding();
        if (fallbackBuilding != null)
            MoveToward(fallbackBuilding.transform.position);
        else if (directionalAnimator != null)
            directionalAnimator.PlayIdle();
    }

    private void MoveToward(Vector3 worldDestination)
    {
        Vector3 delta = worldDestination - transform.position;
        delta.z = 0f;
        if (delta.sqrMagnitude < 0.0004f) return;

        Vector3 dir = delta.normalized;

        // М'яке розведення юнітів того ж шару, щоб не злипались в одну точку
        Vector3 sep = ComputeSoftSeparation();
        Vector3 finalDir = (dir + sep * 0.45f);
        finalDir.z = 0f;
        if (finalDir.sqrMagnitude > 0.001f)
            finalDir.Normalize();
        else
            finalDir = dir;

        transform.position += finalDir * (moveSpeed * Time.deltaTime);

        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, -6.2f, 5.5f);
        p.y = Mathf.Clamp(p.y, -4.6f, 4.2f);
        transform.position = p;

        if (directionalAnimator != null)
        {
            // Орієнтуємо спрайт за основним напрямком до цілі (без смикання від сепарації)
            lastMoveDir = Vector2.Lerp(lastMoveDir, new Vector2(dir.x, dir.y), 0.35f);
            directionalAnimator.SetDirectionFromVelocity(lastMoveDir);
            directionalAnimator.PlayWalk();
        }
    }

    private Vector3 ComputeSoftSeparation()
    {
        const float sepRadius = 0.42f;
        Vector3 push = Vector3.zero;
        int neighbors = 0;

        for (int i = 0; i < ActiveEntities.Count; i++)
        {
            CombatEntity other = ActiveEntities[i];
            if (other == null || other == this || !other.IsAlive || other.isBuilding) continue;
            if (other.movementLayer != movementLayer) continue;

            Vector3 diff = transform.position - other.transform.position;
            diff.z = 0f;
            float sqr = diff.sqrMagnitude;
            if (sqr < sepRadius * sepRadius)
            {
                if (sqr < 0.0001f)
                    diff = new Vector3((Random.value < 0.5f) ? 0.1f : -0.1f, 0.05f, 0f);
                float d = Mathf.Sqrt(Mathf.Max(0.0001f, sqr));
                push += (diff / d) * ((sepRadius - d) / sepRadius);
                neighbors++;
                if (neighbors >= 4) break;
            }
        }

        return push;
    }

    private void PerformAttack(CombatEntity target)
    {
        if (directionalAnimator != null)
            directionalAnimator.PlayAttack();

        bool isRanged = attackRange > 1.8f && rangedProjectilePrefab != null;
        if (isRanged)
        {
            GameObject projGo = Instantiate(rangedProjectilePrefab, TargetPoint, Quaternion.identity);
            ProjectileController proj = projGo.GetComponent<ProjectileController>();
            if (proj != null)
            {
                GameObject hitVfx = MatchManager.Instance != null ? MatchManager.Instance.hitVfxPrefab : null;
                proj.Initialize(target, damage, 8.5f, hitVfx);
            }
            SoundFXManager.Instance?.PlayShoot();
        }
        else
        {
            target.TakeDamage(damage);
            if (MatchManager.Instance != null && MatchManager.Instance.hitVfxPrefab != null)
            {
                GameObject vfx = Instantiate(MatchManager.Instance.hitVfxPrefab, target.TargetPoint, Quaternion.identity);
                vfx.transform.localScale = Vector3.one * 0.25f;
            }
            SoundFXManager.Instance?.PlayHit();
        }
    }

    private CombatEntity FindBestTarget(CombatEntity existingTarget)
    {
        bool onlyBuildings = allowedTargets == TargetMask.Buildings;

        if (!onlyBuildings && ignoreUnitAggroTimer <= 0f)
        {
            CombatEntity bestUnit = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < ActiveEntities.Count; i++)
            {
                CombatEntity e = ActiveEntities[i];
                if (e == null || !e.IsAlive || e.isBuilding || e.team == team) continue;
                if ((allowedTargets & e.GetEntityTypeMask()) == 0) continue;

                float d = GetDistanceToEntity(e);
                if (d <= detectRange && d < bestDist)
                {
                    bestDist = d;
                    bestUnit = e;
                }
            }

            // Якщо вже переслідуємо живого юніта, перемикаємось лише на значно ближчого
            if (existingTarget != null && existingTarget.IsAlive && !existingTarget.isBuilding)
            {
                float curDist = GetDistanceToEntity(existingTarget);
                if (curDist <= detectRange * 1.4f)
                {
                    if (bestUnit == null || bestDist >= curDist - 0.75f)
                        return existingTarget;
                }
            }

            if (bestUnit != null) return bestUnit;
        }

        return FindNearestEnemyBuilding();
    }

    private CombatEntity FindNearestEnemyBuilding()
    {
        // Спершу перевіряємо башту на своїй лінії та головну фортецю напряму через MatchManager
        MatchManager mm = MatchManager.Instance;
        if (mm != null)
        {
            BuildingController laneTower = (team == Team.Player)
                ? (assignedLane == Lane.Left ? mm.enemyTowerLeft : mm.enemyTowerRight)
                : (assignedLane == Lane.Left ? mm.playerTowerLeft : mm.playerTowerRight);

            if (laneTower != null && laneTower.IsAlive)
            {
                // Якщо інша ворожа споруда буквально в радіусі атаки (наприклад, головна фортеця), б'ємо найближчу,
                // інакше чітко йдемо на башту своєї лінії
                BuildingController keep = (team == Team.Player) ? mm.enemyKeep : mm.playerKeep;
                if (keep != null && keep.IsAlive && GetDistanceToEntity(keep) <= attackRange && GetDistanceToEntity(keep) < GetDistanceToEntity(laneTower))
                    return keep;
                return laneTower;
            }

            BuildingController mainKeep = (team == Team.Player) ? mm.enemyKeep : mm.playerKeep;
            if (mainKeep != null && mainKeep.IsAlive)
                return mainKeep;
        }

        CombatEntity best = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < ActiveEntities.Count; i++)
        {
            CombatEntity e = ActiveEntities[i];
            if (e == null || !e.IsAlive || !e.isBuilding || e.team == team) continue;

            float d = GetDistanceToEntity(e);
            BuildingController b = e as BuildingController;
            if (b != null && !b.isMainKeep && b.lane == assignedLane)
                d -= 8.0f;
            else if (b != null && b.isMainKeep)
                d -= 1.5f;

            if (d < bestScore)
            {
                bestScore = d;
                best = e;
            }
        }

        return best;
    }

    private float GetDistanceToEntity(CombatEntity other)
    {
        float raw = Vector2.Distance(transform.position, other.transform.position);
        if (other.isBuilding)
        {
            BuildingController b = other as BuildingController;
            float radius = (b != null && b.isMainKeep) ? 0.95f : 0.65f;
            return Mathf.Max(0f, raw - radius);
        }
        return raw;
    }

    protected override void OnDamaged(float amount)
    {
        if (directionalAnimator != null)
            directionalAnimator.FlashHit();
    }

    protected override void OnDeath()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        if (teamRingRenderer != null) teamRingRenderer.enabled = false;
        if (directionalAnimator != null) directionalAnimator.PlayDeath();
        Destroy(gameObject, 0.55f);
    }
}
