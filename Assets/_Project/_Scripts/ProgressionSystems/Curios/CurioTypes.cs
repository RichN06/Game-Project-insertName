/*
 * Script: CurioTypes.cs
 * Purpose: Defines the core data structures, enums, and runtime progression logic
 *          for the 5-slot Curio equipment system (levels 0-30, set IDs, fusion
 *          counters, rarity-based substat caps/starting counts, main stat scaling,
 *          and substat unlock/upgrade tracking for Fusion and Transmutation).
 * Dependencies: UnityEngine
 */

using System;
using System.Collections.Generic;
using UnityEngine;

public enum CurioSlot
{
    Crescent,
    Collar,
    PocketWatch,
    Bracelet,
    Circlet
}

public enum CurioRarity
{
    Green,  // Uncommon: max 3 substats, starts with 1-2
    Blue,   // Rare: max 3 substats, usually starts with 2-3
    Purple, // Epic: max 4 substats, starts with 3-4
    Gold,   // Legendary: max 4 substats, starts with 3-4
    Red     // Mythic / Craftable: max 4 substats, starts with 3-4
}

public enum CurioStatType
{
    // Universal (Main & Sub)
    AtkPercent,
    HpPercent,
    DefPercent,
    EmFlat,
    AdpPercent,
    FeroPercent,
    LifestealPercent,
    CritDmgPercent,
    CritRatePercent,
    ErgPotPercent,

    // Main-Only
    ElemDmgPercent,
    ElemResPercent,

    // Sub-Only
    AtkFlat,
    HpFlat,
    DefFlat,
    ShieldPercent,
    ShieldFlat,
    AglPercent,
    ErgEffPercent,
    ErgOvrPercent,
    StunabilityPercent,
    StunDuraPercent,
    StunVulnPercent,
    DefShredPercent
}

[Serializable]
public struct RolledStat
{
    public CurioStatType stat;
    public float baseValue;
    public float value;
    public int upgradeCount;
    public bool isNegative;

    public float SignedValue => isNegative ? -Mathf.Abs(value) : Mathf.Abs(value);

    public RolledStat Clone()
    {
        return new RolledStat
        {
            stat = stat,
            baseValue = baseValue,
            value = value,
            upgradeCount = upgradeCount,
            isNegative = isNegative
        };
    }

    public override string ToString()
    {
        string prefix = isNegative ? "[-]" : "[+]";
        string upgTag = upgradeCount > 0 ? $" (+{upgradeCount})" : "";
        return $"{prefix} {stat}: {SignedValue:0.##}{upgTag}";
    }
}

[Serializable]
public class CurioInstance
{
    public const int MinLevel = 0;
    public const int MaxLevel = 30;
    public const int MaxFusions = 2;

    public string setId = "DefaultSet";
    public CurioSlot slot;
    public CurioRarity rarity;
    public int level = 0;
    public int maxSubStats = 4;
    public int fusionCount = 0;

    public RolledStat mainStat;
    public List<RolledStat> subStats = new List<RolledStat>();

    public bool IsMaxLevel => level >= MaxLevel;
    public bool CanFuse => fusionCount < MaxFusions;

    public void LevelUp(int levels = 1, HashSet<CurioStatType> blockedStats = null)
    {
        if (levels <= 0 || level >= MaxLevel) return;

        int targetLevel = Mathf.Min(MaxLevel, level + levels);
        for (int nextLv = level + 1; nextLv <= targetLevel; nextLv++)
        {
            level = nextLv;
            bool isMilestone = level > 0 && level % 5 == 0;

            // 1. Main stat growth: small increase every level, larger boost every 5 levels
            float mainDelta = isMilestone ? 8f : 1.5f; // placeholder tuning values
            mainStat.value = Mathf.Abs(mainStat.value) + mainDelta;

            // 2. Every 5 levels: unlock a new substat if below rarity cap, otherwise upgrade a random existing substat
            if (isMilestone)
            {
                if (subStats.Count < maxSubStats)
                {
                    HashSet<CurioStatType> used = GetUsedStats(blockedStats);
                    if (CurioGenerator.TryRollNewSubStat(used, false, out RolledStat newSub))
                    {
                        subStats.Add(newSub);
                    }
                }
                else if (subStats.Count > 0)
                {
                    int idx = UnityEngine.Random.Range(0, subStats.Count);
                    RolledStat upgraded = subStats[idx];
                    upgraded.upgradeCount++;
                    upgraded.value = Mathf.Abs(upgraded.value) + 2.5f; // placeholder tuning value
                    subStats[idx] = upgraded;
                }
            }
        }
    }

    /// <summary>
    /// Recalculates main stat from level 0 -> targetLevel and randomly redistributes
    /// milestone substat unlocks/upgrades for that level (used by Fusion).
    /// </summary>
    public void RebuildStatsForLevel(int newLevel, HashSet<CurioStatType> blockedStats = null)
    {
        level = Mathf.Clamp(newLevel, MinLevel, MaxLevel);

        // Rebuild main stat from its baseValue
        int milestones = level / 5;
        int regularLevels = level - milestones;
        mainStat.value = Mathf.Abs(mainStat.baseValue) + (regularLevels * 1.5f) + (milestones * 8f);

        // Reset substats back to their base values before redistributing milestone upgrades
        for (int i = 0; i < subStats.Count; i++)
        {
            RolledStat s = subStats[i];
            s.upgradeCount = 0;
            s.value = Mathf.Abs(s.baseValue);
            subStats[i] = s;
        }

        // Distribute each 5-level milestone: unlock up to maxSubStats, then upgrade randomly
        for (int m = 0; m < milestones; m++)
        {
            if (subStats.Count < maxSubStats)
            {
                HashSet<CurioStatType> used = GetUsedStats(blockedStats);
                if (CurioGenerator.TryRollNewSubStat(used, false, out RolledStat newSub))
                {
                    subStats.Add(newSub);
                }
            }
            else if (subStats.Count > 0)
            {
                int idx = UnityEngine.Random.Range(0, subStats.Count);
                RolledStat upgraded = subStats[idx];
                upgraded.upgradeCount++;
                upgraded.value = Mathf.Abs(upgraded.value) + 2.5f;
                subStats[idx] = upgraded;
            }
        }
    }

    public HashSet<CurioStatType> GetUsedStats(HashSet<CurioStatType> extraBlocked = null)
    {
        var used = new HashSet<CurioStatType> { mainStat.stat };
        for (int i = 0; i < subStats.Count; i++)
        {
            used.Add(subStats[i].stat);
        }

        if (extraBlocked != null)
        {
            foreach (var stat in extraBlocked)
            {
                used.Add(stat);
            }
        }

        return used;
    }
}