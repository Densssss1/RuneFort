using UnityEngine;

public class CardDeployController : MonoBehaviour
{
    public SpriteRenderer spawnZoneLeft;
    public SpriteRenderer spawnZoneRight;

    public int SelectedSlot { get; private set; } = -1;

    private Camera mainCam;

    void Start()
    {
        mainCam = Camera.main;
        UpdateSpawnZoneHighlights(0f);
    }

    void Update()
    {
        MatchManager mm = MatchManager.Instance;
        if (mm == null || !mm.IsMatchRunning)
        {
            if (SelectedSlot != -1) ClearSelection();
            return;
        }

        if (RuneFortInput.WasPauseKeyPressedThisFrame())
        {
            mm.TogglePause();
            return;
        }

        if (RuneFortInput.WasEscapePressedThisFrame())
        {
            if (mm.IsPaused)
                mm.TogglePause();
            else if (SelectedSlot >= 0)
                ClearSelection();
            else
                mm.TogglePause();
            return;
        }

        if (mm.IsPaused)
        {
            if (SelectedSlot != -1) ClearSelection();
            return;
        }

        int keySlot = RuneFortInput.GetHotbarKeyIndex();
        if (keySlot >= 0)
            ToggleSelectSlot(keySlot);

        if (RuneFortInput.WasRightMousePressedThisFrame())
            ClearSelection();

        if (SelectedSlot >= 0)
        {
            UpdateSpawnZoneHighlights(Time.time);

            if (RuneFortInput.WasLeftMousePressedThisFrame())
            {
                if (RuneFortInput.IsPointerOverUI()) return;

                if (mainCam == null) mainCam = Camera.main;
                if (mainCam == null) return;

                Vector2 screenPos = RuneFortInput.GetMouseScreenPosition();
                Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCam.transform.position.z));
                worldPos.z = 0f;

                if (mm.TryPlayPlayerCard(SelectedSlot, worldPos))
                    ClearSelection();
            }
        }
    }

    public void ToggleSelectSlot(int slotIndex)
    {
        MatchManager mm = MatchManager.Instance;
        if (mm == null || !mm.IsMatchRunning || mm.IsPaused) return;

        if (SelectedSlot == slotIndex)
        {
            ClearSelection();
            return;
        }

        CardData card = mm.playerDeck.GetCardAt(slotIndex);
        if (card == null) return;

        SelectedSlot = slotIndex;
        UpdateSpawnZoneHighlights(Time.time);
    }

    public void ClearSelection()
    {
        SelectedSlot = -1;
        UpdateSpawnZoneHighlights(0f);
    }

    private void UpdateSpawnZoneHighlights(float t)
    {
        MatchManager mm = MatchManager.Instance;
        CardData selected = (mm != null && SelectedSlot >= 0) ? mm.playerDeck.GetCardAt(SelectedSlot) : null;
        bool highlightUnitZones = selected != null && selected.kind == CardKind.Unit;

        float alpha = highlightUnitZones ? (0.70f + 0.25f * Mathf.Sin(t * 5f)) : 0.28f;
        SetAlpha(spawnZoneLeft, alpha);
        SetAlpha(spawnZoneRight, alpha);
    }

    private static void SetAlpha(SpriteRenderer sr, float alpha)
    {
        if (sr == null) return;
        Color c = sr.color;
        c.a = alpha;
        sr.color = c;
    }
}
