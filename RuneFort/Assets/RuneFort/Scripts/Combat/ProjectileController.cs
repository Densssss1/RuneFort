using UnityEngine;

public class ProjectileController : MonoBehaviour
{
    public float speed = 7.5f;
    public float hitRadius = 0.22f;

    private CombatEntity target;
    private Vector3 lastTargetPos;
    private float damage;
    private GameObject impactVfxPrefab;

    public void Initialize(CombatEntity targetEntity, float dmg, float moveSpeed, GameObject impactVfx = null)
    {
        target = targetEntity;
        damage = dmg;
        if (moveSpeed > 0.1f) speed = moveSpeed;
        impactVfxPrefab = impactVfx;
        lastTargetPos = target != null ? target.TargetPoint : transform.position + Vector3.up;
    }

    void Update()
    {
        if (MatchManager.Instance != null && !MatchManager.Instance.IsMatchRunning)
        {
            Destroy(gameObject);
            return;
        }
        if (MatchManager.Instance != null && MatchManager.Instance.IsPaused)
            return;

        if (target != null && target.IsAlive)
            lastTargetPos = target.TargetPoint;

        Vector3 toTarget = lastTargetPos - transform.position;
        float dist = toTarget.magnitude;

        if (dist <= hitRadius || dist <= speed * Time.deltaTime)
        {
            if (target != null && target.IsAlive)
                target.TakeDamage(damage);

            if (impactVfxPrefab != null)
            {
                GameObject vfx = Instantiate(impactVfxPrefab, lastTargetPos, Quaternion.identity);
                vfx.transform.localScale = Vector3.one * 0.22f;
            }

            Destroy(gameObject);
            return;
        }

        Vector3 dir = toTarget / dist;
        transform.position += dir * (speed * Time.deltaTime);

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
