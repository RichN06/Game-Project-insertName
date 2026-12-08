/*
 * Script: CurioGenerator.cs
 * Purpose: Handles procedural Curio creation, RNG stat rolling, rarity caps,
 *          and stat pool validation for Curio generation, Fusion, and Transmutation.
 * Dependencies: UnityEngine, CurioTypes.cs
 */

using System;
using System.Collections.Generic;
using UnityEngine;

public static class CurioGenerator
{
    private static readonly Dictionary<CurioSlot, CurioStatType[]> MainPools = new Dictionary<CurioSlot, CurioStatType[]>
    {
        { CurioSlot.Crescent, new[] { CurioStatType.HpFlat } },
        { CurioSlot.Collar, new[] { CurioStatType.AtkFlat } },
        {
            CurioSlot.PocketWatch, new[]
            {
                CurioStatType.AtkPercent, CurioStatType.HpPercent, CurioStatType.DefPercent,
                CurioStatType.EmFlat, CurioStatType.AdpPercent, CurioStatType.LifestealPercent,
                CurioStatType.ErgPotPercent, CurioStatType.ElemResPercent
            }
        },
        {
            CurioSlot.Bracelet, new[]
            {
                CurioStatType.AtkPercent, CurioStatType.HpPercent, CurioStatType.DefPercent,
                CurioStatType.EmFlat, CurioStatType.AdpPercent, CurioStatType.FeroPercent,
                CurioStatType.ElemDmgPercent
            }
        },
        {
            CurioSlot.Circlet, new[]
            {
                CurioStatType.AtkPercent, CurioStatType.HpPercent, CurioStatType.DefPercent,
                CurioStatType.EmFlat, CurioStatType.FeroPercent, CurioStatType.LifestealPercent,
                CurioStatType.CritDmgPercent, CurioStatType.CritRatePercent
            }
        }
    };

    private static readonly CurioStatType[] SubCandidates =
    {
        // Universal
        CurioStatType.AtkPercent, CurioStatType.HpPercent, CurioStatType.DefPercent,
        CurioStatType.EmFlat, CurioStatType.AdpPercent, CurioStatType.FeroPercent,
        CurioStatType.LifestealPercent, CurioStatType.CritDmgPercent, CurioStatType.CritRatePercent,
        CurioStatType.ErgPotPercent,

        // Sub-Only
        CurioStatType.AtkFlat, CurioStatType.HpFlat, CurioStatType.DefFlat,
        CurioStatType.ShieldPercent, CurioStatType.ShieldFlat,
        CurioStatType.AglPercent, CurioStatType.ErgEffPercent, CurioStatType.ErgOvrPercent,
        CurioStatType.StunabilityPercent, CurioStatType.StunDuraPercent, CurioStatType.StunVulnPercent,
        CurioStatType.DefShredPercent
    };

    private static readonly CurioStatType[] NegativeSubCandidates =
    {
        CurioStatType.AtkPercent, CurioStatType.AtkFlat,
        CurioStatType.CritDmgPercent, CurioStatType.CritRatePercent,
        CurioStatType.EmFlat,
        CurioStatType.FeroPercent,
        CurioStatType.HpPercent, CurioStatType.HpFlat,
        CurioStatType.ShieldPercent, CurioStatType.ShieldFlat,
        CurioStatType.DefPercent, CurioStatType.DefFlat,
        CurioStatType.ErgPotPercent,
        CurioStatType.ErgEffPercent,
        CurioStatType.StunabilityPercent,
        CurioStatType.StunDuraPercent,
        CurioStatType.StunVulnPercent
    };

    public static bool IsValidMainStatForSlot(CurioSlot slot, CurioStatType stat)
    {
        CurioStatType[] pool = MainPools[slot];
        return Array.IndexOf(pool, stat) >= 0;
    }

    public static bool IsValidSubStat(CurioStatType stat, bool isNegative)
    {
        CurioStatType[] pool = isNegative ? NegativeSubCandidates : SubCandidates;
        return Array.IndexOf(pool, stat) >= 0;
    }

    public static int GetMaxSubStats(CurioRarity rarity)
    {
        return (rarity == CurioRarity.Green || rarity == CurioRarity.Blue) ? 3 : 4;
    }

    public static int GetStartingSubStatCount(CurioRarity rarity)
    {
        switch (rarity)
        {
            case CurioRarity.Green:
                return UnityEngine.Random.Range(1, 3);
            case CurioRarity.Blue:
                return UnityEngine.Random.value < 0.75f ? UnityEngine.Random.Range(2, 4) : 1;
            case CurioRarity.Purple:
            case CurioRarity.Gold:
            case CurioRarity.Red:
            default:
                return UnityEngine.Random.value < 0.35f ? 4 : 3;
        }
    }

    public static CurioInstance RollCurio(CurioSlot slot, CurioRarity rarity, string setId = "DefaultSet", bool allowNegativeSub = true)
    {
        int maxSubs = GetMaxSubStats(rarity);
        int startCount = Mathf.Min(maxSubs, GetStartingSubStatCount(rarity));

        var curio = new CurioInstance
        {
            setId = setId,
            slot = slot,
            rarity = rarity,
            level = 0,
            maxSubStats = maxSubs,
            fusionCount = 0
        };

        var usedStats = new HashSet<CurioStatType>();

        // 1. Main Stat
        CurioStatType[] pool = MainPools[slot];
        CurioStatType chosenMain = pool[UnityEngine.Random.Range(0, pool.Length)];
        usedStats.Add(chosenMain);

        float baseMainVal = 10f + (int)rarity * 5f;
        curio.mainStat = new RolledStat
        {
            stat = chosenMain,
            baseValue = baseMainVal,
            value = baseMainVal,
            upgradeCount = 0,
            isNegative = false
        };

        // 2. Starting Substats
        bool includeNegative = allowNegativeSub && startCount >= 2;
        int positiveCount = includeNegative ? startCount - 1 : startCount;

        for (int i = 0; i < positiveCount; i++)
        {
            if (TryRollNewSubStat(usedStats, false, out RolledStat posSub))
            {
                usedStats.Add(posSub.stat);
                curio.subStats.Add(posSub);
            }
        }

        if (includeNegative && TryRollNewSubStat(usedStats, true, out RolledStat negSub))
        {
            usedStats.Add(negSub.stat);
            curio.subStats.Add(negSub);
        }

        return curio;
    }

    public static bool TryRollNewSubStat(HashSet<CurioStatType> disallowedStats, bool isNegative, out RolledStat rolled)
    {
        CurioStatType[] sourcePool = isNegative ? NegativeSubCandidates : SubCandidates;
        var available = new List<CurioStatType>();

        for (int i = 0; i < sourcePool.Length; i++)
        {
            if (!disallowedStats.Contains(sourcePool[i]))
            {
                available.Add(sourcePool[i]);
            }
        }

        if (available.Count == 0)
        {
            rolled = default;
            return false;
        }

        CurioStatType chosen = available[UnityEngine.Random.Range(0, available.Count)];
        float baseVal = isNegative ? UnityEngine.Random.Range(2f, 5f) : UnityEngine.Random.Range(2f, 6f);
        rolled = new RolledStat
        {
            stat = chosen,
            baseValue = baseVal,
            value = baseVal,
            upgradeCount = 0,
            isNegative = isNegative
        };
        return true;
    }
}