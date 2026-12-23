using UnityEngine;

[CreateAssetMenu(fileName = "NewCard", menuName = "RuneFort/Card Data")]
public class CardData : ScriptableObject
{
    public string cardId;
    public string displayName;
    public Sprite cardSprite;
    public CardKind kind = CardKind.Unit;
    [Range(1, 10)] public int energyCost = 3;
    public GameObject unitPrefab;
    [Min(1)] public int spawnCount = 1;
    public MovementLayer movementLayer = MovementLayer.Ground;
    public TargetMask allowedTargets = TargetMask.GroundAndBuildings;
    public float maxHp = 450f;
    public float damage = 65f;
    public float attackRange = 1.1f;
    public float detectRange = 3.2f;
    public float attackCooldown = 1.1f;
    public float moveSpeed = 1.5f;
    public bool isHealSpell = false;
    public float spellRadius = 2.0f;
    public float spellPower = 240f;
    public GameObject spellVfxPrefab;
}
