/*
 * Script: EnemyStunMeter.cs
 * Purpose: Manages an enemy's Stun Meter buildup, post-hit decay delay and
 *          decay rate, Stun Break immobilization via EnemyStatusEffects,
 *          Stunned Vulnerability damage amplification, and UIEvents reporting.
 * Dependencies: UnityEngine, Element.cs, ElementalStatusController.cs,
 *               EnemyStatusEffects.cs, UIEvents.cs
 */

using System;
using UnityEngine;

public enum EnemyStunTier
{
    Standard,
    Elite,
    Boss
}

[RequireComponent(typeof(HealthSystem))]
public class EnemyStunMeter : MonoBehaviour
{
    [Header("Meter & Tier Setup")]
    [Tooltip("Uncheck for the ~1% of enemies that do not have a stun meter.")]
    [SerializeField] private bool hasStunMeter = true;
    [SerializeField] private EnemyStunTier enemyTier = EnemyStunTier.Standard;
    [SerializeField] private float maxStun = 100f;

    [Header("Tier Multipliers (Tune in Inspector)")]
    [SerializeField] private float eliteMaxStunMultiplier = 2.0f;
    [SerializeField] private float bossMaxStunMultiplier = 3.5f;
    [Tooltip("Higher = resists stun buildup more (e.g., 1.5 means 1/1.5x buildup).")]
    [SerializeField] private float standardInterruptionRes = 1.0f;
    [SerializeField] private float eliteInterruptionRes = 1.5f;
    [SerializeField] private float bossInterruptionRes = 2.2f;

    [Header("Stun Break & Vulnerability (Tune in Inspector)")]
    [SerializeField] private float baseStunDuration = 2.0f;
    [Tooltip("Optional bonus/penalty percentage to stun duration (e.g., 25 = +25% duration).")]
    [SerializeField] private float stunDurationBonusPercent = 0f;
    [Tooltip("Base extra damage taken while Stunned (e.g., 0.25 = +25% DMG).")]
    [SerializeField] private float baseStunnedVulnerability = 0.25f;
    [Tooltip("Optional bonus damage taken while meter is above 50% (e.g., 0f by default).")]
    [SerializeField] private float aboveHalfMeterBonusVulnerability = 0f;

    [Header("Decay (When Not Attacked)")]
    [SerializeField] private bool enableDecay = true;
    [SerializeField] private float decayDelaySeconds = 3.0f;
    [SerializeField] private float decayPerSecond = 12f;

    [Header("Elemental Bridge")]
    [Tooltip("Automatically pulls pending stun buildup from ElementalStatusController each frame.")]
    [SerializeField] private bool pullElementalBuildup = true;

    private HealthSystem health;
    private ElementalStatusController elementalStatus;
    private EnemyStatusEffects statusEffects;

    private float currentStun;
    private float timeSinceLastHit;
    private float stunTimerRemaining;
    private float activeVulnerabilityBonus;
    private bool isStunned;
    private bool isDead;

    public bool HasStunMeter => hasStunMeter && !isDead;
    public bool IsStunned => isStunned;
    public float CurrentStun => currentStun;
    public float EffectiveMaxStun => Mathf.Max(1f, maxStun * GetTierMaxMultiplier());
    public float StunNormalized => EffectiveMaxStun > 0f ? Mathf.Clamp01(currentStun / EffectiveMaxStun) : 0f;

    public event Action<Transform> OnStunBroken;
    public event Action<Transform> OnStunRecovered;

    private void Awake()
    {
        health = GetComponent<HealthSystem>();
        elementalStatus = GetComponent<ElementalStatusController>();
        statusEffects = EnemyStatusEffects.For(health) ?? GetComponent<EnemyStatusEffects>();
    }

    private void OnEnable()
    {
        if (health != null) health.OnDeath += HandleDeath;
    }

    private void OnDisable()
    {
        if (health != null) health.OnDeath -= HandleDeath;
    }

    private void Start()
    {
        currentStun = 0f;
        timeSinceLastHit = decayDelaySeconds;

        if (hasStunMeter)
        {
            UIEvents.RaiseStunChanged(transform, 0f, EffectiveMaxStun);
        }
    }

    private void Update()
    {
        if (!hasStunMeter || isDead) return;

        float dt = Time.deltaTime;

        if (pullElementalBuildup && elementalStatus != null && !isStunned)
        {
            float elemStun = elementalStatus.ConsumePendingStunBuildup();
            if (elemStun > 0f)
            {
                ApplyStunBuildup(elemStun, stunabilityBonusPercent: 0f, resetDecayTimer: false);
            }
        }

        if (isStunned)
        {
            stunTimerRemaining -= dt;
            float ratio = stunTimerRemaining > 0f ? Mathf.Clamp01(stunTimerRemaining / Mathf.Max(0.01f, GetEffectiveStunDuration())) : 0f;
            currentStun = EffectiveMaxStun * ratio;
            UIEvents.RaiseStunChanged(transform, currentStun, EffectiveMaxStun);

            if (stunTimerRemaining <= 0f)
            {
                EndStunBreak();
            }
            return;
        }

        timeSinceLastHit += dt;

        if (enableDecay && currentStun > 0f && timeSinceLastHit >= decayDelaySeconds)
        {
            float nextStun = Mathf.Max(0f, currentStun - decayPerSecond * dt);
            if (!Mathf.Approximately(nextStun, currentStun))
            {
                currentStun = nextStun;
                UIEvents.RaiseStunChanged(transform, currentStun, EffectiveMaxStun);
            }
        }
    }

    /// <summary>
    /// Adds stun buildup from attacks, skills, or reactions.
    /// </summary>
    public void ApplyStunBuildup(
        float rawStunValue,
        float stunabilityBonusPercent = 0f,
        bool resetDecayTimer = true)
    {
        if (!hasStunMeter || isDead || isStunned || rawStunValue <= 0f) return;

        float elementalStunability = elementalStatus != null ? elementalStatus.GetBonusStunabilityPercent() : 0f;
        float totalStunabilityMult = Mathf.Max(0f, 1f + (stunabilityBonusPercent + elementalStunability) / 100f);

        float interruptionRes = Mathf.Max(0.1f, GetInterruptionResistance());
        float finalBuildup = (rawStunValue * totalStunabilityMult) / interruptionRes;

        currentStun = Mathf.Min(EffectiveMaxStun, currentStun + finalBuildup);

        if (resetDecayTimer)
        {
            timeSinceLastHit = 0f;
        }

        UIEvents.RaiseStunChanged(transform, currentStun, EffectiveMaxStun);

        if (currentStun >= EffectiveMaxStun)
        {
            TriggerStunBreak();
        }
    }

    /// <summary>
    /// Scales incoming damage when the enemy is Stunned (or above 50% meter if configured).
    /// </summary>
    public float ModifyIncomingDamage(float incomingDamage, float extraStunVulnPercent = 0f)
    {
        if (!hasStunMeter || incomingDamage <= 0f) return incomingDamage;

        float totalBonusPercent = 0f;

        if (isStunned)
        {
            float elementalVuln = elementalStatus != null ? elementalStatus.GetBonusStunVulnPercent() : 0f;
            totalBonusPercent += (baseStunnedVulnerability * 100f) + activeVulnerabilityBonus + extraStunVulnPercent + elementalVuln;
        }
        else if (aboveHalfMeterBonusVulnerability > 0f && StunNormalized > 0.5f)
        {
            totalBonusPercent += aboveHalfMeterBonusVulnerability * 100f;
        }

        if (totalBonusPercent <= 0f) return incomingDamage;
        return incomingDamage * (1f + totalBonusPercent / 100f);
    }

    /// <summary>
    /// Allows external buffs/sets to add extra Stunned Vulnerability while stunned.
    /// </summary>
    public void AddStunnedVulnerabilityPercent(float bonusPercent)
    {
        activeVulnerabilityBonus += bonusPercent;
    }

    private void TriggerStunBreak()
    {
        if (isStunned) return;

        isStunned = true;
        currentStun = EffectiveMaxStun;
        float duration = GetEffectiveStunDuration();
        stunTimerRemaining = duration;

        if (statusEffects != null)
        {
            statusEffects.Stagger(duration);
        }

        UIEvents.RaiseStunChanged(transform, currentStun, EffectiveMaxStun);
        UIEvents.RaiseStunBreak(transform);
        OnStunBroken?.Invoke(transform);
    }

    private void EndStunBreak()
    {
        isStunned = false;
        stunTimerRemaining = 0f;
        activeVulnerabilityBonus = 0f;
        currentStun = 0f;
        timeSinceLastHit = decayDelaySeconds;

        UIEvents.RaiseStunChanged(transform, 0f, EffectiveMaxStun);
        OnStunRecovered?.Invoke(transform);
    }

    private float GetEffectiveStunDuration()
    {
        float mult = Mathf.Max(0.2f, 1f + stunDurationBonusPercent / 100f);
        return Mathf.Max(0.25f, baseStunDuration * mult);
    }

    /// <summary>
    /// Overload for passing a direct duration modifier percentage (e.g., +25f for +25% stun duration).
    /// </summary>
    public void ApplyStunBuildupWithDurationMod(
        float rawStunValue,
        float stunabilityBonusPercent,
        float extraStunDurationPercent,
        float extraStunVulnPercent = 0f)
    {
        if (extraStunVulnPercent != 0f)
        {
            AddStunnedVulnerabilityPercent(extraStunVulnPercent);
        }

        float previousBase = baseStunDuration;
        baseStunDuration = Mathf.Max(0.25f, baseStunDuration * Mathf.Max(0.2f, 1f + extraStunDurationPercent / 100f));
        ApplyStunBuildup(rawStunValue, stunabilityBonusPercent, resetDecayTimer: true);
        baseStunDuration = previousBase;
    }

    private float GetTierMaxMultiplier()
    {
        switch (enemyTier)
        {
            case EnemyStunTier.Elite: return eliteMaxStunMultiplier;
            case EnemyStunTier.Boss: return bossMaxStunMultiplier;
            default: return 1.0f;
        }
    }

    private float GetInterruptionResistance()
    {
        switch (enemyTier)
        {
            case EnemyStunTier.Elite: return eliteInterruptionRes;
            case EnemyStunTier.Boss: return bossInterruptionRes;
            default: return standardInterruptionRes;
        }
    }

    private void HandleDeath()
    {
        isDead = true;
        isStunned = false;
        stunTimerRemaining = 0f;
        activeVulnerabilityBonus = 0f;
    }
}