using System.Collections.Generic;
using UnityEngine;

public abstract class CombatEntity : MonoBehaviour
{
    public static readonly List<CombatEntity> ActiveEntities = new List<CombatEntity>();

    [Header("Бойові параметри")]
    public Team team = Team.Player;
    public float maxHp = 500f;
    public float currentHp = 500f;
    public bool isBuilding = false;
    public MovementLayer movementLayer = MovementLayer.Ground;
    public float targetHeightOffset = 0.55f;

    [Header("Смужка HP")]
    public Transform hpBarRoot;
    public Transform hpFillBar;
    public SpriteRenderer hpFillRenderer;
    public Sprite hpFillBlueSprite;
    public Sprite hpFillRedSprite;

    protected bool isDead;
    private float hpFillInitialScaleX = 1f;

    public bool IsAlive => !isDead && currentHp > 0f;
    public Vector3 TargetPoint => transform.position + new Vector3(0f, targetHeightOffset, 0f);

    protected virtual void OnEnable()
    {
        if (!ActiveEntities.Contains(this))
            ActiveEntities.Add(this);
    }

    protected virtual void OnDisable()
    {
        ActiveEntities.Remove(this);
    }

    protected virtual void Start()
    {
        if (!isDead && !ActiveEntities.Contains(this))
            ActiveEntities.Add(this);

        if (hpFillBar != null)
            hpFillInitialScaleX = Mathf.Abs(hpFillBar.localScale.x) > 0.001f ? hpFillBar.localScale.x : 1f;

        if (currentHp <= 0f) currentHp = maxHp;
        RefreshHpBarVisual();
    }

    public TargetMask GetEntityTypeMask()
    {
        if (isBuilding) return TargetMask.Buildings;
        return movementLayer == MovementLayer.Air ? TargetMask.Air : TargetMask.Ground;
    }

    public virtual void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f) return;

        currentHp = Mathf.Max(0f, currentHp - amount);
        RefreshHpBarVisual();
        OnDamaged(amount);

        if (currentHp <= 0f)
        {
            isDead = true;
            ActiveEntities.Remove(this);
            OnDeath();
        }
    }

    public virtual void Heal(float amount)
    {
        if (isDead || isBuilding || amount <= 0f) return;
        currentHp = Mathf.Min(maxHp, currentHp + amount);
        RefreshHpBarVisual();
        OnHealed(amount);
    }

    protected void RefreshHpBarVisual()
    {
        if (hpBarRoot == null || hpFillBar == null) return;

        float ratio = maxHp > 0f ? Mathf.Clamp01(currentHp / maxHp) : 0f;
        Vector3 sc = hpFillBar.localScale;
        sc.x = hpFillInitialScaleX * ratio;
        hpFillBar.localScale = sc;

        hpBarRoot.gameObject.SetActive(!isDead && ratio > 0f);

        if (hpFillRenderer != null)
        {
            if (team == Team.Player && hpFillBlueSprite != null)
            {
                hpFillRenderer.sprite = hpFillBlueSprite;
                hpFillRenderer.color = Color.white;
            }
            else if (team == Team.Enemy && hpFillRedSprite != null)
            {
                hpFillRenderer.sprite = hpFillRedSprite;
                hpFillRenderer.color = Color.white;
            }
        }
    }

    protected virtual void OnDamaged(float amount) { }
    protected virtual void OnHealed(float amount) { }
    protected abstract void OnDeath();
}
