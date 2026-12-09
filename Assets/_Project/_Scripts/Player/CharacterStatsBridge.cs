using System;
using UnityEngine;

public class CharacterStatsBridge : MonoBehaviour
{
    [Header("Base Character Stats")]
    [SerializeField] private float baseMaxHp = 100f;
    [SerializeField] private float baseAtk = 20f;
    [SerializeField] private float baseDef = 10f;
    [SerializeField] private float baseCritRatePercent = 15f;
    [SerializeField] private float baseCritDmgPercent = 150f;
    [SerializeField] private float baseReactionMultiplier = 1.5f;

    [Header("Cooldowns & Timers")]
    [SerializeField] private float baseSwapCooldown = 1.5f;
    [SerializeField] private float lastStandCooldownSeconds = 300f;
    [SerializeField] private float fieldMedicOutOfCombatDelay = 5f;

    private CurioLoadout curioLoadout;
    private HealthSystem healthSystem;

    private float lastCombatTime = -999f;
    private float fieldMedicHealBuffer = 0f;
    private float nextLastStandReadyTime = 0f;
    private float lastStandBuffEndTime = 0f;
    private float lastStandBonusDmgPct = 0f;
    private float lastStandBonusDefPct = 0f;

    public float BaseMaxHp => baseMaxHp;
    public float BaseAtk => baseAtk;
    public float BaseDef => baseDef;
    public float BaseSwapCooldown => baseSwapCooldown;

    private void Awake()
    {
        curioLoadout = GetComponent<CurioLoadout>();
        if (curioLoadout == null && transform.parent != null)
        {
            curioLoadout = transform.parent.GetComponent<CurioLoadout>();
        }

        healthSystem = GetComponent<HealthSystem>();
    }

    private void OnEnable()
    {
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged += HandleHealthChanged;
        }
    }

    private void OnDisable()
    {
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged -= HandleHealthChanged;
        }
    }

    private void HandleHealthChanged(float current, float max)
    {
        lastCombatTime = Time.time;
    }

    public void NotifyCombatAction()
    {
        lastCombatTime = Time.time;
    }

    private NexusTreeProfile GetProfile()
    {
        return NexusTreeManager.Instance != null ? NexusTreeManager.Instance.Profile : null;
    }

    private float GetNexusValue(NexusNodeId id)
    {
        NexusTreeProfile profile = GetProfile();
        return profile != null ? profile.GetActiveValue(id) : 0f;
    }

    private float GetNexusSecondary(NexusNodeId id)
    {
        NexusTreeProfile profile = GetProfile();
        return profile != null ? profile.GetActiveSecondaryValue(id) : 0f;
    }

    private float GetNexusTertiary(NexusNodeId id)
    {
        NexusTreeProfile profile = GetProfile();
        return profile != null ? profile.GetActiveTertiaryValue(id) : 0f;
    }

    private float GetCurioStat(CurioStatType stat)
    {
        if (curioLoadout == null || curioLoadout.Loadout == null) return 0f;
        return curioLoadout.Loadout.GetStatTotal(stat);
    }

    private bool HasCurioFourPiece(CurioFourPieceEffectId effectId)
    {
        if (curioLoadout == null || curioLoadout.Loadout == null) return false;
        return curioLoadout.Loadout.HasFourPieceEffect(effectId);
    }

    public float GetFinalMaxHp()
    {
        float hpPct = GetCurioStat(CurioStatType.HpPercent) + GetNexusValue(NexusNodeId.Vitality);
        float hpFlat = GetCurioStat(CurioStatType.HpFlat);
        return Mathf.Max(1f, baseMaxHp * (1f + hpPct / 100f) + hpFlat);
    }

    public float GetFinalAtk(float currentHp = -1f, float maxHp = -1f)
    {
        float atkPct = GetCurioStat(CurioStatType.AtkPercent);
        float atkFlat = GetCurioStat(CurioStatType.AtkFlat);

        if (maxHp <= 0f) maxHp = GetFinalMaxHp();
        if (currentHp >= 0f && maxHp > 0f)
        {
            float hpRatio = currentHp / maxHp;

            if (HasCurioFourPiece(CurioFourPieceEffectId.PhAtk1))
            {
                if (hpRatio > 0.70f) atkPct += 20f;
                else if (hpRatio < 0.50f) atkFlat += maxHp * 0.05f;
            }

            if (hpRatio < 0.50f)
            {
                atkPct += GetNexusValue(NexusNodeId.BerserkersRage);
            }
        }

        if (Time.time < lastStandBuffEndTime)
        {
            atkPct += lastStandBonusDmgPct;
        }

        return Mathf.Max(1f, baseAtk * (1f + atkPct / 100f) + atkFlat);
    }

    public float GetOutgoingDamageMultiplier(float currentHp = -1f, float maxHp = -1f)
    {
        float finalAtk = GetFinalAtk(currentHp, maxHp);
        float statScale = baseAtk > 0.001f ? finalAtk / baseAtk : 1f;
        float elemPct = Mathf.Max(0f, GetCurioStat(CurioStatType.ElemDmgPercent));
        return Mathf.Max(0.1f, statScale * (1f + elemPct / 100f));
    }

    public float GetCritChance01()
    {
        float totalCritRate = baseCritRatePercent + GetCurioStat(CurioStatType.CritRatePercent);
        return Mathf.Clamp01(totalCritRate / 100f);
    }

    public float GetCritDamageMultiplier()
    {
        float totalCritDmg = baseCritDmgPercent + GetCurioStat(CurioStatType.CritDmgPercent);
        return Mathf.Max(1f, totalCritDmg / 100f);
    }

    public float GetReactionMultiplier()
    {
        float sparkBonusPct = GetNexusValue(NexusNodeId.CatalyticSpark);
        float reactionBonusPct = HasCurioFourPiece(CurioFourPieceEffectId.PhReaction1) ? 25f : 0f;
        return baseReactionMultiplier * (1f + (sparkBonusPct + reactionBonusPct) / 100f);
    }

    public float GetStunDamageMultiplier()
    {
        float stunAbilityPct = GetCurioStat(CurioStatType.StunabilityPercent);
        return Mathf.Max(0.1f, 1f + stunAbilityPct / 100f);
    }

    public float GetSwapCooldownDuration()
    {
        float reductionPct = Mathf.Clamp(GetNexusValue(NexusNodeId.TagTeam), 0f, 80f);
        return Mathf.Max(0.1f, baseSwapCooldown * (1f - reductionPct / 100f));
    }

    public float GetExtraDodgeWindowSeconds()
    {
        return Mathf.Max(0f, GetNexusValue(NexusNodeId.MasterReflexes));
    }

    public float GetGrandEntryDuration()
    {
        return Mathf.Max(0f, GetNexusValue(NexusNodeId.GrandEntry));
    }

    public float GetOverflowRefundRatio()
    {
        float refundPct = Mathf.Clamp(GetNexusValue(NexusNodeId.OverflowResonance), 0f, 100f);
        return refundPct / 100f;
    }

    public float GetLifestealRatio()
    {
        float lifestealPct = GetCurioStat(CurioStatType.LifestealPercent);
        if (HasCurioFourPiece(CurioFourPieceEffectId.PhDef1))
        {
            lifestealPct += 8f;
        }
        return Mathf.Clamp01(lifestealPct / 100f);
    }

    public bool TryTriggerLastStand(out float invulnDuration)
    {
        invulnDuration = 0f;
        if (!GetNexusValue(NexusNodeId.LastStand).Equals(0f) && Time.time >= nextLastStandReadyTime)
        {
            invulnDuration = GetNexusValue(NexusNodeId.LastStand);
            float bonusPct = GetNexusSecondary(NexusNodeId.LastStand);
            float buffDuration = GetNexusTertiary(NexusNodeId.LastStand);
            float cd = NexusTreeDatabase.TryGetDefinition(NexusNodeId.LastStand, out NexusNodeDefinition def) && def.cooldownSeconds > 0f
                ? def.cooldownSeconds
                : lastStandCooldownSeconds;

            nextLastStandReadyTime = Time.time + cd;
            lastStandBuffEndTime = Time.time + buffDuration;
            lastStandBonusDmgPct = bonusPct;
            lastStandBonusDefPct = bonusPct;
            return true;
        }
        return false;
    }

    public float TickFieldMedicHealing(float deltaTime, float currentHp, float maxHp)
    {
        if (currentHp <= 0f || maxHp <= 0f) return 0f;

        float healPerSecPct = GetNexusValue(NexusNodeId.FieldMedic);
        if (healPerSecPct <= 0f) return 0f;

        float delay = NexusTreeDatabase.TryGetDefinition(NexusNodeId.FieldMedic, out NexusNodeDefinition def) && def.cooldownSeconds > 0f
            ? def.cooldownSeconds
            : fieldMedicOutOfCombatDelay;

        if (Time.time - lastCombatTime < delay) return 0f;

        float capPct = GetNexusSecondary(NexusNodeId.FieldMedic);
        if (capPct <= 0f) capPct = 50f;

        float maxHealCap = maxHp * (capPct / 100f);
        if (fieldMedicHealBuffer >= maxHealCap || currentHp >= maxHp) return 0f;

        float desiredHeal = maxHp * (healPerSecPct / 100f) * deltaTime;
        float allowedByCap = Mathf.Max(0f, maxHealCap - fieldMedicHealBuffer);
        float allowedByMaxHp = Mathf.Max(0f, maxHp - currentHp);
        float actualHeal = Mathf.Min(desiredHeal, Mathf.Min(allowedByCap, allowedByMaxHp));

        fieldMedicHealBuffer += actualHeal;
        return actualHeal;
    }
}