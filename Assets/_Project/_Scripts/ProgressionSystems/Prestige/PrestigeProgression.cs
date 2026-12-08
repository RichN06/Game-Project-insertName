/*
 * Script: PrestigeProgression.cs
 * Purpose: Unified leveling (0-100) and Prestige (Ascension) system shared by
 *          both Characters and Weapons across the 20/40/50/60/70/80/90 gates,
 *          supporting distinct material requirements, 0->90 vs 91->100 phase
 *          checks, large base stat jumps, and passive unlock tracking.
 * Dependencies: System, System.Collections.Generic, UnityEngine, CurioTypes.cs
 */

using System;
using System.Collections.Generic;
using UnityEngine;

public enum PrestigeEntityType
{
    Character,
    Weapon
}

public enum LevelingPhase
{
    StandardExpAndMaterials, // Levels 0 -> 90
    SpecialLimitBreakTba     // Levels 91 -> 100 (WIP)
}

[Serializable]
public struct MaterialRequirement
{
    public string materialId;
    public int amount;
}

[Serializable]
public struct PrestigeGateData
{
    [Tooltip("Prestige rank unlocked by this ascension (1 through 7).")]
    public int prestigeRank;

    [Tooltip("Level cap reached to trigger this gate (20, 40, 50, 60, 70, 80, 90).")]
    public int gateLevel;

    [Tooltip("New max level unlocked after ascending past this gate (40, 50, 60, 70, 80, 90, 100).")]
    public int nextMaxLevel;

    [Header("Required Materials (Entity-Specific)")]
    public int currencyCost;
    public List<MaterialRequirement> requiredMaterials;

    [Header("Large Base Stat Jumps on Prestige")]
    public float bonusBaseHp;
    public float bonusBaseAtk;
    public float bonusBaseDef;

    [Header("Secondary / Substat Jump (Weapons or Character Ascension Stat)")]
    public CurioStatType bonusStatType;
    public float bonusStatValue;

    [Header("Passive Unlock (WIP)")]
    public string unlockedPassiveId;
}

[Serializable]
public class PrestigeProgressionProfile
{
    public const int MinLevel = 0;
    public const int StandardPhaseMaxLevel = 90;
    public const int AbsoluteMaxLevel = 100;

    public string entityId = "Entity_01";
    public string displayName = "Test Entity";
    public PrestigeEntityType entityType = PrestigeEntityType.Character;

    [Header("Current Progression State")]
    public int level = 0;
    public int currentExp = 0;
    public int prestigeRank = 0;

    [Header("Level 0 Starting Base Stats")]
    public float startingBaseHp = 1000f;
    public float startingBaseAtk = 100f;
    public float startingBaseDef = 60f;
    public CurioStatType secondaryStatType = CurioStatType.CritRatePercent;
    public float startingSecondaryStat = 0f;

    [Header("Per-Level Base Stat Growth")]
    public float hpPerLevel = 45f;
    public float atkPerLevel = 4.5f;
    public float defPerLevel = 3f;
    public float secondaryStatPerLevel = 0f;

    [Header("Prestige Gates (20 / 40 / 50 / 60 / 70 / 80 / 90)")]
    public List<PrestigeGateData> prestigeGates = new List<PrestigeGateData>();

    [Header("Unlocked Passives")]
    public List<string> unlockedPassives = new List<string>();

    public int MaxPrestigeRank => prestigeGates != null ? prestigeGates.Count : 0;

    public int CurrentLevelCap
    {
        get
        {
            if (prestigeGates == null || prestigeGates.Count == 0) return 20;
            if (prestigeRank <= 0) return prestigeGates[0].gateLevel; // 20
            int idx = Mathf.Clamp(prestigeRank - 1, 0, prestigeGates.Count - 1);
            return prestigeGates[idx].nextMaxLevel;
        }
    }

    public bool IsAtLevelCap => level >= CurrentLevelCap;
    public bool CanPrestige => IsAtLevelCap && prestigeRank < MaxPrestigeRank;
    public bool IsInOverlimitPhase => level >= StandardPhaseMaxLevel;

    public LevelingPhase GetPhaseForNextLevel()
    {
        return (level + 1) > StandardPhaseMaxLevel
            ? LevelingPhase.SpecialLimitBreakTba
            : LevelingPhase.StandardExpAndMaterials;
    }

    /// <summary>
    /// Populates the 7 Prestige gates (20/40/50/60/70/80/90 -> Max 100) with distinct
    /// placeholder material IDs and stat curves for Characters vs. Weapons.
    /// </summary>
    public void ApplyDefaultSetup(PrestigeEntityType type)
    {
        entityType = type;
        prestigeGates = new List<PrestigeGateData>();

        int[] gates = { 20, 40, 50, 60, 70, 80, 90 };
        int[] nextCaps = { 40, 50, 60, 70, 80, 90, 100 };

        if (type == PrestigeEntityType.Character)
        {
            startingBaseHp = 1000f;
            startingBaseAtk = 100f;
            startingBaseDef = 60f;
            hpPerLevel = 45f;
            atkPerLevel = 4.5f;
            defPerLevel = 3f;
            secondaryStatType = CurioStatType.CritRatePercent;
            startingSecondaryStat = 5f;
            secondaryStatPerLevel = 0f;

            for (int i = 0; i < gates.Length; i++)
            {
                int rank = i + 1;
                prestigeGates.Add(new PrestigeGateData
                {
                    prestigeRank = rank,
                    gateLevel = gates[i],
                    nextMaxLevel = nextCaps[i],
                    currencyCost = 10000 * rank,
                    requiredMaterials = new List<MaterialRequirement>
                    {
                        new MaterialRequirement { materialId = $"Mat_Char_Essence_T{Mathf.Min(3, (rank + 1) / 2)}", amount = 3 * rank },
                        new MaterialRequirement { materialId = "Mat_Char_BossCore", amount = rank }
                    },
                    bonusBaseHp = 300f + (i * 100f),
                    bonusBaseAtk = 30f + (i * 10f),
                    bonusBaseDef = 20f + (i * 6f),
                    bonusStatType = CurioStatType.CritRatePercent,
                    bonusStatValue = (rank >= 2) ? 3.8f : 0f,
                    unlockedPassiveId = rank == 1 ? "Char_Passive_1" : (rank == 3 ? "Char_Passive_2" : string.Empty)
                });
            }
        }
        else // Weapon
        {
            startingBaseHp = 0f;
            startingBaseAtk = 42f;
            startingBaseDef = 0f;
            hpPerLevel = 0f;
            atkPerLevel = 5.2f;
            defPerLevel = 0f;
            secondaryStatType = CurioStatType.CritDmgPercent;
            startingSecondaryStat = 12f;
            secondaryStatPerLevel = 0.45f;

            for (int i = 0; i < gates.Length; i++)
            {
                int rank = i + 1;
                prestigeGates.Add(new PrestigeGateData
                {
                    prestigeRank = rank,
                    gateLevel = gates[i],
                    nextMaxLevel = nextCaps[i],
                    currencyCost = 7500 * rank,
                    requiredMaterials = new List<MaterialRequirement>
                    {
                        new MaterialRequirement { materialId = $"Mat_Weapon_Alloy_T{Mathf.Min(3, (rank + 1) / 2)}", amount = 4 * rank },
                        new MaterialRequirement { materialId = "Mat_Weapon_BlueprintShard", amount = rank }
                    },
                    bonusBaseHp = 0f,
                    bonusBaseAtk = 28f + (i * 9f),
                    bonusBaseDef = 0f,
                    bonusStatType = CurioStatType.CritDmgPercent,
                    bonusStatValue = 4.5f,
                    unlockedPassiveId = rank == 1 ? "Weapon_Passive_Base" : string.Empty
                });
            }
        }
    }

    /// <summary>
    /// Levels up the Character or Weapon up to the current Prestige cap.
    /// Flags levels 91-100 as SpecialLimitBreakTba so custom late-game rules can be enforced.
    /// </summary>
    public bool TryLevelUp(int levelsToAdd, bool allowOverlimitPhase, out string message)
    {
        if (levelsToAdd <= 0)
        {
            message = "Levels to add must be greater than 0.";
            return false;
        }

        int cap = CurrentLevelCap;
        if (level >= cap)
        {
            message = CanPrestige
                ? $"{displayName} ({entityType}) reached gate Lv.{cap}. Prestige required!"
                : $"{displayName} ({entityType}) is at Max Level ({cap}).";
            return false;
        }

        if (GetPhaseForNextLevel() == LevelingPhase.SpecialLimitBreakTba && !allowOverlimitPhase)
        {
            message = $"{displayName} is at Lv.{level}. Levels 91-100 require Special Limit Break materials (TBA).";
            return false;
        }

        int oldLevel = level;
        int maxAllowed = allowOverlimitPhase ? cap : Mathf.Min(cap, StandardPhaseMaxLevel);
        level = Mathf.Min(maxAllowed, level + levelsToAdd);

        string phaseTag = level > StandardPhaseMaxLevel ? " [91-100 Overlimit Phase]" : " [0-90 EXP + Materials Phase]";
        message = $"{displayName} ({entityType}) leveled up: Lv.{oldLevel} -> Lv.{level} (Cap: {cap}){phaseTag}";
        return true;
    }

    /// <summary>
    /// Advances Prestige rank when at a gate level (20/40/50/60/70/80/90).
    /// Pass an optional material/currency validator callback from your inventory system.
    /// </summary>
    public bool TryPrestige(out string message, Func<PrestigeGateData, bool> tryConsumeMaterials = null)
    {
        if (prestigeRank >= MaxPrestigeRank)
        {
            message = $"{displayName} is already at Max Prestige ({MaxPrestigeRank}).";
            return false;
        }

        if (!IsAtLevelCap)
        {
            message = $"{displayName} must reach Lv.{CurrentLevelCap} before Prestiging (currently Lv.{level}).";
            return false;
        }

        PrestigeGateData gate = prestigeGates[prestigeRank];

        if (tryConsumeMaterials != null && !tryConsumeMaterials(gate))
        {
            message = $"{displayName} lacks required {entityType} Prestige materials for Rank {gate.prestigeRank}.";
            return false;
        }

        prestigeRank = gate.prestigeRank;

        if (!string.IsNullOrEmpty(gate.unlockedPassiveId) && !unlockedPassives.Contains(gate.unlockedPassiveId))
        {
            unlockedPassives.Add(gate.unlockedPassiveId);
        }

        string passiveNote = string.IsNullOrEmpty(gate.unlockedPassiveId)
            ? ""
            : $" | Unlocked Passive: {gate.unlockedPassiveId}";

        message = $"{displayName} ({entityType}) ascended to Prestige {prestigeRank}! New Cap: Lv.{CurrentLevelCap}{passiveNote}";
        return true;
    }

    public bool HasUnlockedPassive(string passiveId)
    {
        return !string.IsNullOrEmpty(passiveId) && unlockedPassives.Contains(passiveId);
    }

    // =========================================================================
    // BASE STAT QUERIES (Feed directly into CurioLoadout + Combat Stats)
    // =========================================================================

    public float GetTotalBaseHp()
    {
        float total = startingBaseHp + (Mathf.Max(0, level) * hpPerLevel);
        for (int i = 0; i < prestigeRank && i < prestigeGates.Count; i++)
            total += prestigeGates[i].bonusBaseHp;
        return total;
    }

    public float GetTotalBaseAtk()
    {
        float total = startingBaseAtk + (Mathf.Max(0, level) * atkPerLevel);
        for (int i = 0; i < prestigeRank && i < prestigeGates.Count; i++)
            total += prestigeGates[i].bonusBaseAtk;
        return total;
    }

    public float GetTotalBaseDef()
    {
        float total = startingBaseDef + (Mathf.Max(0, level) * defPerLevel);
        for (int i = 0; i < prestigeRank && i < prestigeGates.Count; i++)
            total += prestigeGates[i].bonusBaseDef;
        return total;
    }

    public float GetTotalSecondaryStat()
    {
        float total = startingSecondaryStat + (Mathf.Max(0, level) * secondaryStatPerLevel);
        for (int i = 0; i < prestigeRank && i < prestigeGates.Count; i++)
        {
            if (prestigeGates[i].bonusStatType == secondaryStatType)
                total += prestigeGates[i].bonusStatValue;
        }
        return total;
    }
}