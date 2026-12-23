using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class DungeonDirectionalAnimator : MonoBehaviour
{
    public enum Facing { Down = 0, Up = 1, Left = 2, Right = 3 }

    public Sprite[] idleSheet16;
    public Sprite[] walkSheet16;
    public Sprite[] attackSheet16;
    public Sprite[] deathSheet16;

    public float framesPerSecond = 8f;
    public Facing currentFacing = Facing.Up;

    private SpriteRenderer sr;
    private Sprite[] activeSheet;
    private bool loop = true;
    private int colIndex;
    private float timer;
    private Color baseColor;
    private Coroutine flashCo;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        baseColor = sr.color;
        PlayIdle();
    }

    void Update()
    {
        if (activeSheet == null || activeSheet.Length < 4) return;

        timer += Time.deltaTime;
        float step = 1f / Mathf.Max(1f, framesPerSecond);
        if (timer >= step)
        {
            timer -= step;
            colIndex++;
            if (colIndex >= 4)
                colIndex = loop ? 0 : 3;

            ApplyFrame();
        }
    }

    public void SetDirectionFromVelocity(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.001f) return;
        if (Mathf.Abs(dir.y) >= Mathf.Abs(dir.x))
            currentFacing = dir.y >= 0 ? Facing.Up : Facing.Down;
        else
            currentFacing = dir.x >= 0 ? Facing.Right : Facing.Left;
    }

    public void PlayIdle()   => SetSheet(idleSheet16, true, false);
    public void PlayWalk()   => SetSheet(walkSheet16, true, false);
    public void PlayAttack() => SetSheet(attackSheet16, false, true);
    public void PlayDeath()  => SetSheet(deathSheet16, false, true);

    public void FlashHit()
    {
        if (!gameObject.activeInHierarchy) return;
        if (flashCo != null) StopCoroutine(flashCo);
        flashCo = StartCoroutine(HitFlash());
    }

    private void SetSheet(Sprite[] sheet, bool shouldLoop, bool forceRestart)
    {
        if (sheet == null || sheet.Length < 4) return;
        if (!forceRestart && activeSheet == sheet && loop == shouldLoop) return;
        activeSheet = sheet;
        loop = shouldLoop;
        colIndex = 0;
        timer = 0f;
        ApplyFrame();
    }

    private void ApplyFrame()
    {
        if (sr == null || activeSheet == null || activeSheet.Length == 0) return;
        int row = (int)currentFacing;
        int idx = row * 4 + colIndex;
        if (idx >= activeSheet.Length) idx = colIndex % activeSheet.Length;
        sr.sprite = activeSheet[idx];
    }

    private IEnumerator HitFlash()
    {
        sr.color = new Color(1f, 0.45f, 0.45f, 1f);
        yield return new WaitForSeconds(0.1f);
        sr.color = baseColor;
        flashCo = null;
    }
}
