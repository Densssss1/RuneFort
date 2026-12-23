using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class VFXSheetOneShot : MonoBehaviour
{
    public Sprite[] frames;
    public float framesPerSecond = 14f;
    public bool destroyWhenFinished = true;

    private SpriteRenderer sr;
    private int idx;
    private float timer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (frames != null && frames.Length > 0) sr.sprite = frames[0];
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        timer += Time.deltaTime;
        float step = 1f / Mathf.Max(1f, framesPerSecond);
        if (timer >= step)
        {
            timer -= step;
            idx++;
            if (idx >= frames.Length)
            {
                if (destroyWhenFinished) Destroy(gameObject);
                else idx = frames.Length - 1;
                return;
            }
            sr.sprite = frames[idx];
        }
    }
}
