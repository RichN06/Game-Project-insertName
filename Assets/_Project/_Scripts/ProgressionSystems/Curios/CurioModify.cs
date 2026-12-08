/*
 * Script: CurioModificationSystem.cs
 * Purpose: Implements Curio Fusion (sacrificing Curio A to transfer 1 chosen main/substat
 *          onto Curio B of the same slot, set, and rarity up to 2 times, averaging levels
 *          and redistributing upgrades) and Curio Transmutation (rerolling milestone
 *          substat upgrades at Max Level 30 with weighted focus on 1-2 chosen substats
 *          and preview accept/reject support).
 * Dependencies: System, System.Collections.Generic, UnityEngine, CurioTypes.cs, CurioGenerator.cs
 */

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct StatSelection
{
    public bool isMainStat;
    public int subStatIndex; // Ignored when isMainStat == true

    public static StatSelection Main() => new StatSelection { isMainStat = true, subStatIndex = -1 };
    public static StatSelection Sub(int index) => new StatSelection { isMainStat = false, subStatIndex = index };
}

public static class CurioModify
{
    // =========================================================================
    // 1. CURIO FUSION
    // =========================================================================

    public static bool CanFuse(
        CurioInstance sacrificeA,
        CurioInstance targetB,
        StatSelection sourceFromA,
        StatSelection destinationOnB,
        out string failReason)
    {
        if (sacrificeA == null || targetB == null)
        {
            failReason = "Both Curios must exist.";
            return false;
        }

        if (ReferenceEquals(sacrificeA, targetB))
        {
            failReason = "Cannot fuse a Curio with itself.";
            return false;
        }

        if (sacrificeA.slot != targetB.slot)
        {
            failReason = $"Module mismatch: {sacrificeA.slot} vs {targetB.slot}.";
            return false;
        }

        if (sacrificeA.setId != targetB.setId)
        {
            failReason = $"Set mismatch: {sacrificeA.setId} vs {targetB.setId}.";
            return false;
        }

        if (sacrificeA.rarity != targetB.rarity)
        {
            failReason = $"Rarity mismatch: {sacrificeA.rarity} vs {targetB.rarity}.";
            return false;
        }

        if (!targetB.CanFuse)
        {
            failReason = $"Target Curio has reached max fusions ({CurioInstance.MaxFusions}).";
            return false;
        }

        if (!TryGetStat(sacrificeA, sourceFromA, out RolledStat incomingStat))
        {
            failReason = "Invalid source stat selection on sacrificed Curio.";
            return false;
        }

        if (!TryGetStat(targetB, destinationOnB, out RolledStat replacedStat))
        {
            failReason = "Invalid target stat selection on altered Curio.";
            return false;
        }

        // Ensure the incoming stat is legal for the target slot's main or sub pool
        if (destinationOnB.isMainStat)
        {
            if (!CurioGenerator.IsValidMainStatForSlot(targetB.slot, incomingStat.stat))
            {
                failReason = $"{incomingStat.stat} cannot roll as a Main Stat on {targetB.slot}.";
                return false;
            }
        }
        else
        {
            if (!CurioGenerator.IsValidSubStat(incomingStat.stat, incomingStat.isNegative))
            {
                failReason = $"{incomingStat.stat} cannot be placed into a Substat slot.";
                return false;
            }
        }

        // Prevent duplicate stats on targetB after replacement
        HashSet<CurioStatType> remainingStats = targetB.GetUsedStats();
        remainingStats.Remove(replacedStat.stat);
        if (remainingStats.Contains(incomingStat.stat))
        {
            failReason = $"Target Curio already has {incomingStat.stat}.";
            return false;
        }

        failReason = string.Empty;
        return true;
    }

    /// <summary>
    /// Fuses sacrificeA into targetB: transfers 1 stat, replaces 1 stat on targetB,
    /// increments fusionCount, sets level = (A + B) / 2, and redistributes upgrades if leveled.
    /// Caller should remove/destroy sacrificeA from inventory when this returns true.
    /// </summary>
    public static bool TryFuseCurios(
        ref CurioInstance sacrificeA,
        CurioInstance targetB,
        StatSelection sourceFromA,
        StatSelection destinationOnB,
        out string message)
    {
        if (!CanFuse(sacrificeA, targetB, sourceFromA, destinationOnB, out message))
        {
            return false;
        }

        TryGetStat(sacrificeA, sourceFromA, out RolledStat incomingStat);

        // Preserve target slot's base scale if swapping Main Stat, otherwise preserve incoming substat's baseValue
        if (destinationOnB.isMainStat)
        {
            RolledStat newMain = targetB.mainStat;
            newMain.stat = incomingStat.stat;
            newMain.isNegative = false;
            targetB.mainStat = newMain;
        }
        else
        {
            RolledStat transferredSub = incomingStat.Clone();
            transferredSub.upgradeCount = 0;
            transferredSub.value = Mathf.Abs(transferredSub.baseValue);
            targetB.subStats[destinationOnB.subStatIndex] = transferredSub;
        }

        // Average levels: (0+0)/2 = 0, (A+B)/2 = C, (30+30)/2 = 30
        int newLevel = (sacrificeA.level + targetB.level) / 2;
        targetB.fusionCount++;
        targetB.RebuildStatsForLevel(newLevel);

        // Destroy sacrificed curio reference
        sacrificeA = null;
        message = $"Fusion successful! Fusion count: {targetB.fusionCount}/{CurioInstance.MaxFusions}, New Level: {targetB.level}.";
        return true;
    }

    private static bool TryGetStat(CurioInstance curio, StatSelection selection, out RolledStat stat)
    {
        if (selection.isMainStat)
        {
            stat = curio.mainStat;
            return true;
        }

        if (selection.subStatIndex >= 0 && selection.subStatIndex < curio.subStats.Count)
        {
            stat = curio.subStats[selection.subStatIndex];
            return true;
        }

        stat = default;
        return false;
    }

    // =========================================================================
    // 2. CURIO TRANSMUTATION
    // =========================================================================

    /// <summary>
    /// Rolls a preview of redistributed substat upgrades for a MAX-level Curio.
    /// 1 focused substat: 70% weight vs 10% each on others (scaled to sub count).
    /// 2 focused substats: 35% weight each vs 10% each on others.
    /// </summary>
    public static bool TryRollTransmutationPreview(
        CurioInstance curio,
        List<int> focusedSubIndices,
        out List<RolledStat> previewSubStats,
        out string failReason)
    {
        previewSubStats = null;

        if (curio == null)
        {
            failReason = "Curio is null.";
            return false;
        }

        if (!curio.IsMaxLevel)
        {
            failReason = $"Curio must be Max Level ({CurioInstance.MaxLevel}) to transmute (currently Lv.{curio.level}).";
            return false;
        }

        if (curio.subStats == null || curio.subStats.Count == 0)
        {
            failReason = "Curio has no substats to transmute.";
            return false;
        }

        // Sanitize focused indices (must pick 1 or 2 valid distinct substat slots)
        var focusedSet = new HashSet<int>();
        if (focusedSubIndices != null)
        {
            for (int i = 0; i < focusedSubIndices.Count; i++)
            {
                int idx = focusedSubIndices[i];
                if (idx >= 0 && idx < curio.subStats.Count)
                {
                    focusedSet.Add(idx);
                }
            }
        }

        if (focusedSet.Count < 1 || focusedSet.Count > 2)
        {
            failReason = "Select 1 or 2 valid substats to focus for Transmutation.";
            return false;
        }

        // Count total existing substat upgrades to redistribute (fallback to milestone surplus if needed)
        int totalUpgradesToDistribute = 0;
        previewSubStats = new List<RolledStat>(curio.subStats.Count);

        for (int i = 0; i < curio.subStats.Count; i++)
        {
            RolledStat copy = curio.subStats[i].Clone();
            totalUpgradesToDistribute += copy.upgradeCount;
            copy.upgradeCount = 0;
            copy.value = Mathf.Abs(copy.baseValue);
            previewSubStats.Add(copy);
        }

        if (totalUpgradesToDistribute <= 0)
        {
            failReason = "This Curio has 0 substat upgrades to redistribute.";
            return false;
        }

        // Build weights: 1 selected -> 70 / 10 / 10 / 10; 2 selected -> 35 / 35 / 10 / 10
        int count = previewSubStats.Count;
        float[] weights = new float[count];
        float totalWeight = 0f;
        float focusedWeightPerSlot = 70f / focusedSet.Count;
        float unfocusedWeightPerSlot = 10f;

        for (int i = 0; i < count; i++)
        {
            weights[i] = focusedSet.Contains(i) ? focusedWeightPerSlot : unfocusedWeightPerSlot;
            totalWeight += weights[i];
        }

        // Distribute each upgrade roll according to the weighted odds
        for (int u = 0; u < totalUpgradesToDistribute; u++)
        {
            int picked = PickWeightedIndex(weights, totalWeight);
            RolledStat upgraded = previewSubStats[picked];
            upgraded.upgradeCount++;
            upgraded.value = Mathf.Abs(upgraded.value) + 2.5f; // placeholder tuning value
            previewSubStats[picked] = upgraded;
        }

        failReason = string.Empty;
        return true;
    }

    /// <summary>
    /// Applies the player's chosen Transmutation preview onto the Curio.
    /// </summary>
    public static void ApplyTransmutation(CurioInstance curio, List<RolledStat> acceptedSubStats)
    {
        if (curio == null || acceptedSubStats == null) return;
        curio.subStats = new List<RolledStat>(acceptedSubStats.Count);
        for (int i = 0; i < acceptedSubStats.Count; i++)
        {
            curio.subStats.Add(acceptedSubStats[i].Clone());
        }
    }

    private static int PickWeightedIndex(float[] weights, float totalWeight)
    {
        float roll = UnityEngine.Random.Range(0f, totalWeight);
        float cumulative = 0f;
        for (int i = 0; i < weights.Length; i++)
        {
            cumulative += weights[i];
            if (roll <= cumulative) return i;
        }
        return weights.Length - 1;
    }
}