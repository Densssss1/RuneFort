using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class TowerVisualState : MonoBehaviour
{
    public Sprite intactSprite;
    public Sprite damagedSprite;
    public Sprite ruinsSprite;

    private SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (intactSprite != null) sr.sprite = intactSprite;
    }

    public void UpdateHealthVisual(float currentHp, float maxHp)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        float ratio = maxHp > 0f ? currentHp / maxHp : 0f;

        if (ratio <= 0f && ruinsSprite != null)
            sr.sprite = ruinsSprite;
        else if (ratio <= 0.5f && damagedSprite != null)
            sr.sprite = damagedSprite;
        else if (intactSprite != null)
            sr.sprite = intactSprite;
    }
}
