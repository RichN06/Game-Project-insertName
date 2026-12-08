/*
 * Script: CurioLoadout.cs
 * Purpose: Manages a character's 5 equipped Curio slots (Crescent, Collar,
 *          PocketWatch, Bracelet, Circlet), evaluates active 2-Piece and 4-Piece
 *          set bonuses, aggregates total flat/percentage stats for combat scripts,
 *          and tracks active 4-Piece passive effects and timed buffs.
 * Dependencies: System, System.Collections.Generic, UnityEngine, CurioTypes.cs, CurioSetDefinition.cs
 */

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CurioEquipmentLoadout
{
    [SerializeField] private CurioInstance crescent;
    [SerializeField] private CurioInstance collar;
    [SerializeField] private CurioInstance pocketWatch;
    [SerializeField] private CurioInstance bracelet;
    [SerializeField] private CurioInstance circlet;

    private readonly Dictionary<CurioStatType, float> _totalStats = new Dictionary<CurioStatType, float>();
    private readonly Dictionary<string, int> _equippedSetCounts = new Dictionary<string, int>();
    private readonly List<CurioSetDatabase.SetPreset> _activeTwoPieceSets = new List<CurioSetDatabase.SetPreset>();
    private readonly List<CurioSetDatabase.SetPreset> _activeFourPieceSets = new List<CurioSetDatabase.SetPreset>();

    public event Action OnLoadoutChanged;

    public IReadOnlyDictionary<CurioStatType, float> TotalStats => _totalStats;
    public IReadOnlyDictionary<string, int> EquippedSetCounts => _equippedSetCounts;
    public IReadOnlyList<CurioSetDatabase.SetPreset> ActiveTwoPieceSets => _activeTwoPieceSets;
    public IReadOnlyList<CurioSetDatabase.SetPreset> ActiveFourPieceSets => _activeFourPieceSets;

    public CurioInstance GetEquipped(CurioSlot slot)
    {
        switch (slot)
        {
            case CurioSlot.Crescent: return crescent;
            case CurioSlot.Collar: return collar;
            case CurioSlot.PocketWatch: return pocketWatch;
            case CurioSlot.Bracelet: return bracelet;
            case CurioSlot.Circlet: return circlet;
            default: return null;
        }
    }

    public CurioInstance Equip(CurioInstance curio)
    {
        if (curio == null) return null;

        CurioInstance previous = GetEquipped(curio.slot);
        SetSlotInternal(curio.slot, curio);
        Recalculate();
        return previous;
    }

    public CurioInstance Unequip(CurioSlot slot)
    {
        CurioInstance previous = GetEquipped(slot);
        SetSlotInternal(slot, null);
        Recalculate();
        return previous;
    }

    public float GetStatTotal(CurioStatType stat)
    {
        return _totalStats.TryGetValue(stat, out float val) ? val : 0f;
    }

    public bool HasFourPieceEffect(CurioFourPieceEffectId effectId)
    {
        for (int i = 0; i < _activeFourPieceSets.Count; i++)
        {
            if (_activeFourPieceSets[i].fourPieceEffect == effectId)
                return true;
        }
        return false;
    }

    public void Recalculate()
    {
        _totalStats.Clear();
        _equippedSetCounts.Clear();
        _activeTwoPieceSets.Clear();
        _activeFourPieceSets.Clear();

        CurioInstance[] allSlots = { crescent, collar, pocketWatch, bracelet, circlet };

        // 1. Sum Main + Substats and count equipped set pieces
        for (int i = 0; i < allSlots.Length; i++)
        {
            CurioInstance piece = allSlots[i];
            if (piece == null) continue;

            AddStat(piece.mainStat.stat, piece.mainStat.SignedValue);

            if (piece.subStats != null)
            {
                for (int s = 0; s < piece.subStats.Count; s++)
                {
                    AddStat(piece.subStats[s].stat, piece.subStats[s].SignedValue);
                }
            }

            if (!string.IsNullOrEmpty(piece.setId))
            {
                if (_equippedSetCounts.ContainsKey(piece.setId))
                    _equippedSetCounts[piece.setId]++;
                else
                    _equippedSetCounts[piece.setId] = 1;
            }
        }

        // 2. Evaluate 2-Piece and 4-Piece Set Bonuses
        foreach (var kvp in _equippedSetCounts)
        {
            string setId = kvp.Key;
            int count = kvp.Value;

            if (!CurioSetDatabase.TryGetSetInfo(setId, out CurioSetDatabase.SetPreset setInfo))
                continue;

            if (count >= 2)
            {
                _activeTwoPieceSets.Add(setInfo);
                AddStat(setInfo.twoPieceBonus.stat, setInfo.twoPieceBonus.value);
            }

            if (count >= 4)
            {
                _activeFourPieceSets.Add(setInfo);
            }
        }

        OnLoadoutChanged?.Invoke();
    }

    private void SetSlotInternal(CurioSlot slot, CurioInstance curio)
    {
        switch (slot)
        {
            case CurioSlot.Crescent: crescent = curio; break;
            case CurioSlot.Collar: collar = curio; break;
            case CurioSlot.PocketWatch: pocketWatch = curio; break;
            case CurioSlot.Bracelet: bracelet = curio; break;
            case CurioSlot.Circlet: circlet = curio; break;
        }
    }

    private void AddStat(CurioStatType stat, float amount)
    {
        if (_totalStats.ContainsKey(stat))
            _totalStats[stat] += amount;
        else
            _totalStats[stat] = amount;
    }
}

public class CurioLoadout : MonoBehaviour
{
    [Header("Optional ScriptableObject Overrides")]
    [SerializeField] private List<CurioSetDefinition> customSetAssets = new List<CurioSetDefinition>();

    [Header("Equipped Loadout")]
    [SerializeField] private CurioEquipmentLoadout loadout = new CurioEquipmentLoadout();

    public CurioEquipmentLoadout Loadout => loadout;

    private void Awake()
    {
        for (int i = 0; i < customSetAssets.Count; i++)
        {
            CurioSetDatabase.RegisterAsset(customSetAssets[i]);
        }
        loadout.Recalculate();
    }

    /// <summary>
    /// Helper for combat scripts to compute final HP, ATK, or DEF from character base stats + Curios + 2-Piece sets.
    /// </summary>
    public float ComputeFinalMaxHp(float baseHp)
    {
        float hpPct = loadout.GetStatTotal(CurioStatType.HpPercent);
        float hpFlat = loadout.GetStatTotal(CurioStatType.HpFlat);
        return baseHp * (1f + hpPct / 100f) + hpFlat;
    }

    public float ComputeFinalAtk(float baseAtk, float currentHpRatio = 1f, float finalMaxHp = 0f)
    {
        float atkPct = loadout.GetStatTotal(CurioStatType.AtkPercent);
        float atkFlat = loadout.GetStatTotal(CurioStatType.AtkFlat);

        // Example 4-Piece dynamic combat hook: <PH ATK 1>
        if (loadout.HasFourPieceEffect(CurioFourPieceEffectId.PhAtk1))
        {
            if (currentHpRatio > 0.70f)
            {
                atkPct += 20f;
            }
            else if (currentHpRatio < 0.50f && finalMaxHp > 0f)
            {
                atkFlat += finalMaxHp * 0.05f;
            }
        }

        return baseAtk * (1f + atkPct / 100f) + atkFlat;
    }

    public float ComputeFinalDef(float baseDef)
    {
        float defPct = loadout.GetStatTotal(CurioStatType.DefPercent);
        float defFlat = loadout.GetStatTotal(CurioStatType.DefFlat);
        return baseDef * (1f + defPct / 100f) + defFlat;
    }
}