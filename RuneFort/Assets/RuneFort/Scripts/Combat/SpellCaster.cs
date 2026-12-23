using System.Collections.Generic;
using UnityEngine;

public static class SpellCaster
{
    public static void Cast(CardData card, Team casterTeam, Vector3 worldPos)
    {
        if (card == null || card.kind != CardKind.Spell) return;

        worldPos.z = 0f;

        if (card.spellVfxPrefab != null)
        {
            GameObject vfx = Object.Instantiate(card.spellVfxPrefab, worldPos, Quaternion.identity);
            float visualScale = Mathf.Max(0.45f, card.spellRadius * 0.38f);
            vfx.transform.localScale = Vector3.one * visualScale;
        }

        List<CombatEntity> snapshot = new List<CombatEntity>(CombatEntity.ActiveEntities);

        if (card.isHealSpell)
        {
            for (int i = 0; i < snapshot.Count; i++)
            {
                CombatEntity e = snapshot[i];
                if (e == null || !e.IsAlive || e.isBuilding || e.team != casterTeam) continue;
                if (Vector2.Distance(worldPos, e.transform.position) <= card.spellRadius)
                    e.Heal(card.spellPower);
            }
            SoundFXManager.Instance?.PlayHeal();
        }
        else
        {
            for (int i = 0; i < snapshot.Count; i++)
            {
                CombatEntity e = snapshot[i];
                if (e == null || !e.IsAlive || e.team == casterTeam) continue;
                if (Vector2.Distance(worldPos, e.transform.position) <= card.spellRadius + (e.isBuilding ? 0.6f : 0f))
                {
                    float dmg = e.isBuilding ? card.spellPower * 0.4f : card.spellPower;
                    e.TakeDamage(dmg);
                }
            }
            SoundFXManager.Instance?.PlayFireball();
        }
    }
}
