
using UnityEngine;

public enum BallSpecial
{
    None,
    Knockback,
    Splash,
    RadioactiveAura
}

[CreateAssetMenu(
    fileName = "NewUnitTier",
    menuName = "Nucleus/Unit Tier Data"
)]
public class UnitTierData : ScriptableObject
{
    [Header("Identity")]
    public int tierID = 1;
    public string tierName = "Stable";

    [Header("Combat Stats")]
    public int maxHP = 10;
    public int damage = 2;
    public float attackCooldown = 1f;
    public float combatSpeed = 4f;
    public float sizeMultiplier = 1f;

    [Header("Visuals")]
    public Material material;

    [Header("Special Ability")]
    public BallSpecial special = BallSpecial.None;

    [Header("Knockback Settings")]
    public float knockbackForce = 1f;

    [Header("Splash Settings")]
    public float splashRadius = 1.5f;
    [Range(0f, 1f)]
    public float splashDamageMultiplier = 0.5f;

    [Header("Radioactive Settings")]
    public float auraRadius = 2.5f;
    public float auraDamagePerSecond = 1f;
    public float selfDecayPerSecond = 0.5f;
}
