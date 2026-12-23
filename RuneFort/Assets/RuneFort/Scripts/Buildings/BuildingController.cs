using UnityEngine;

public class BuildingController : CombatEntity
{
    [Header("Налаштування споруди")]
    public bool isMainKeep = false;
    public Lane lane = Lane.Left;
    public float attackRange = 3.7f;
    public float attackDamage = 52f;
    public float attackCooldown = 1.05f;
    public Transform firePoint;
    public GameObject projectilePrefab;

    private TowerVisualState visualState;
    private float attackTimer;
    private SpriteRenderer mainSr;
    private Color baseColor = Color.white;
    private float hitFlashTimer;

    protected override void Start()
    {
        isBuilding = true;
        base.Start();
        visualState = GetComponent<TowerVisualState>();
        mainSr = GetComponent<SpriteRenderer>();
        if (mainSr != null) baseColor = mainSr.color;
        if (visualState != null) visualState.UpdateHealthVisual(currentHp, maxHp);
    }

    void Update()
    {
        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;
            if (hitFlashTimer <= 0f && mainSr != null)
                mainSr.color = baseColor;
        }

        if (isDead) return;
        if (MatchManager.Instance != null && (!MatchManager.Instance.IsMatchRunning || MatchManager.Instance.IsPaused)) return;

        attackTimer -= Time.deltaTime;
        if (attackTimer > 0f) return;

        CombatEntity target = FindNearestEnemyUnitInRange();
        if (target != null)
        {
            FireAt(target);
            attackTimer = attackCooldown;
        }
    }

    private CombatEntity FindNearestEnemyUnitInRange()
    {
        CombatEntity best = null;
        float bestDist = attackRange;

        for (int i = 0; i < ActiveEntities.Count; i++)
        {
            CombatEntity e = ActiveEntities[i];
            if (e == null || !e.IsAlive || e.isBuilding || e.team == team) continue;

            float d = Vector2.Distance(transform.position, e.transform.position);
            if (d <= bestDist)
            {
                bestDist = d;
                best = e;
            }
        }

        return best;
    }

    private void FireAt(CombatEntity target)
    {
        Vector3 origin = firePoint != null ? firePoint.position : TargetPoint;
        if (projectilePrefab != null)
        {
            GameObject go = Instantiate(projectilePrefab, origin, Quaternion.identity);
            ProjectileController proj = go.GetComponent<ProjectileController>();
            if (proj != null)
            {
                GameObject hitVfx = MatchManager.Instance != null ? MatchManager.Instance.hitVfxPrefab : null;
                proj.Initialize(target, attackDamage, 9.0f, hitVfx);
            }
        }
        else
        {
            target.TakeDamage(attackDamage);
        }

        SoundFXManager.Instance?.PlayShoot();
    }

    protected override void OnDamaged(float amount)
    {
        if (visualState != null)
            visualState.UpdateHealthVisual(currentHp, maxHp);

        if (mainSr != null)
        {
            mainSr.color = new Color(1f, 0.55f, 0.55f, 1f);
            hitFlashTimer = 0.09f;
        }
    }

    protected override void OnDeath()
    {
        if (visualState != null)
            visualState.UpdateHealthVisual(0f, maxHp);

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        if (MatchManager.Instance != null)
        {
            if (MatchManager.Instance.fireballVfxPrefab != null)
            {
                GameObject boom = Instantiate(MatchManager.Instance.fireballVfxPrefab, TargetPoint, Quaternion.identity);
                boom.transform.localScale = Vector3.one * (isMainKeep ? 1.15f : 0.85f);
            }
            MatchManager.Instance.OnBuildingDestroyed(this);
        }

        SoundFXManager.Instance?.PlayTowerDestroyed();
    }
}
