/*
 * Script: CurioSetDefinition.cs
 * Purpose: Defines Curio Sets (2-Piece passive stat bonus and 4-Piece unique
 *          combat effect metadata) as ScriptableObjects, along with a runtime
 *          preset database containing all 10 WIP sets for immediate testing
 *          and combat integration.
 * Dependencies: System, System.Collections.Generic, UnityEngine, CurioTypes.cs
 */

using System;
using System.Collections.Generic;
using UnityEngine;

public enum CurioFourPieceEffectId
{
    None,
    PhReaction1, // +25% Reaction DMG; elemental reactions shred involved Elem RES by 20% for 8s
    PhReaction2, // +30% Swirl amp DMG; Swirl grants party +12% Elem DMG for involved elements for 10s
    PhStun1,     // +20% DMG vs enemies >50% Stun Meter; stunning grants party +15% ATK & +10% Stun Vuln for 10s
    PhStun2,     // +15% CRIT Rate vs Stunned; CRIT on Stunned shreds DEF by 20% for Stun duration
    PhAtk1,      // >70% HP: +20% ATK; <50% HP: convert 5% Max HP into flat ATK
    PhAtk2,      // After Ferocity attack: +24% CRIT DMG for 6s (max 2 stacks)
    PhEnrg1,     // Casting Ultimate restores 6 energy to off-field party & +20% Ultimate DMG for 12s
    PhEnrg2,     // Consuming excess energy refunds 15% Ultimate cost & +20% Elem DMG for 8s
    PhDef1,      // While Shield active: +15% DEF Shred on attacks & +8% Lifesteal
    PhDef2       // Using Skill grants party +20% ATK for 12s (0.5s cooldown)
}

[Serializable]
public struct SetStatBonus
{
    public CurioStatType stat;
    public float value;
    public string note; // e.g., "Gale DMG" for elemental sub-tagging later

    public override string ToString() => $"+{value:0.##} {stat}{(string.IsNullOrEmpty(note) ? "" : $" ({note})")}";
}

[CreateAssetMenu(fileName = "NewCurioSet", menuName = "Curios/Curio Set Definition")]
public class CurioSetDefinition : ScriptableObject
{
    [Header("Identity")]
    public string setId = "PH_Reaction_1";
    public string displayName = "<PH Reaction 1>";

    [Header("2-Piece Bonus")]
    public SetStatBonus twoPieceBonus;

    [Header("4-Piece Bonus")]
    public CurioFourPieceEffectId fourPieceEffectId = CurioFourPieceEffectId.PhReaction1;
    [TextArea(2, 4)]
    public string fourPieceDescription;
}

/// <summary>
/// Runtime lookup containing all 10 WIP sets from your design doc so you can
/// test sets right away or override them with ScriptableObject assets in the Inspector.
/// </summary>
public static class CurioSetDatabase
{
    [Serializable]
    public class SetPreset
    {
        public string setId;
        public string displayName;
        public SetStatBonus twoPieceBonus;
        public CurioFourPieceEffectId fourPieceEffect;
        public string fourPieceDescription;
    }

    private static readonly Dictionary<string, SetPreset> Presets = new Dictionary<string, SetPreset>
    {
        {
            "PH_Reaction_1", new SetPreset
            {
                setId = "PH_Reaction_1",
                displayName = "<PH Reaction 1>",
                twoPieceBonus = new SetStatBonus { stat = CurioStatType.EmFlat, value = 80f },
                fourPieceEffect = CurioFourPieceEffectId.PhReaction1,
                fourPieceDescription = "Increase reaction DMG by 25%. Triggering any elemental reaction reduces enemy Elemental RES for involved elements by 20% for 8s."
            }
        },
        {
            "PH_Reaction_2", new SetPreset
            {
                setId = "PH_Reaction_2",
                displayName = "<PH Reaction 2>",
                twoPieceBonus = new SetStatBonus { stat = CurioStatType.ElemDmgPercent, value = 15f, note = "Gale DMG" },
                fourPieceEffect = CurioFourPieceEffectId.PhReaction2,
                fourPieceDescription = "Swirl amplification DMG +30%. Triggering Swirl grants all party members +12% Elemental DMG for involved elements for 10s."
            }
        },
        {
            "PH_Stun_1", new SetPreset
            {
                setId = "PH_Stun_1",
                displayName = "<PH Stun 1>",
                twoPieceBonus = new SetStatBonus { stat = CurioStatType.StunabilityPercent, value = 20f },
                fourPieceEffect = CurioFourPieceEffectId.PhStun1,
                fourPieceDescription = "+20% DMG vs enemies with Stun Meter > 50%. Stunning an enemy grants all party members +15% ATK and +10% Stunned Vulnerability for 10s."
            }
        },
        {
            "PH_Stun_2", new SetPreset
            {
                setId = "PH_Stun_2",
                displayName = "<PH Stun 2>",
                twoPieceBonus = new SetStatBonus { stat = CurioStatType.StunVulnPercent, value = 15f },
                fourPieceEffect = CurioFourPieceEffectId.PhStun2,
                fourPieceDescription = "+15% CRIT Rate vs Stunned enemies. Dealing CRIT DMG to a Stunned enemy reduces their DEF by 20% for the Stun duration."
            }
        },
        {
            "PH_ATK_1", new SetPreset
            {
                setId = "PH_ATK_1",
                displayName = "<PH ATK 1>",
                twoPieceBonus = new SetStatBonus { stat = CurioStatType.AtkPercent, value = 18f },
                fourPieceEffect = CurioFourPieceEffectId.PhAtk1,
                fourPieceDescription = "When HP > 70%, +20% ATK. When HP < 50%, convert 5% of Max HP into flat ATK."
            }
        },
        {
            "PH_ATK_2", new SetPreset
            {
                setId = "PH_ATK_2",
                displayName = "<PH ATK 2>",
                twoPieceBonus = new SetStatBonus { stat = CurioStatType.FeroPercent, value = 15f },
                fourPieceEffect = CurioFourPieceEffectId.PhAtk2,
                fourPieceDescription = "After dealing a Ferocity attack, +24% CRIT DMG for 6s (stacks up to 2 times)."
            }
        },
        {
            "PH_ENRG_1", new SetPreset
            {
                setId = "PH_ENRG_1",
                displayName = "<PH ENRG 1>",
                twoPieceBonus = new SetStatBonus { stat = CurioStatType.ErgEffPercent, value = 20f },
                fourPieceEffect = CurioFourPieceEffectId.PhEnrg1,
                fourPieceDescription = "Casting an Ultimate restores 6 energy to all off-field party members and increases their Ultimate DMG by 20% for 12s."
            }
        },
        {
            "PH_ENRG_2", new SetPreset
            {
                setId = "PH_ENRG_2",
                displayName = "<PH ENRG 2>",
                twoPieceBonus = new SetStatBonus { stat = CurioStatType.ErgPotPercent, value = 15f },
                fourPieceEffect = CurioFourPieceEffectId.PhEnrg2,
                fourPieceDescription = "Consuming excess energy refunds 15% of total Ultimate energy cost and grants +20% Elemental DMG for 8s."
            }
        },
        {
            "PH_DEF_1", new SetPreset
            {
                setId = "PH_DEF_1",
                displayName = "<PH DEF 1>",
                twoPieceBonus = new SetStatBonus { stat = CurioStatType.ShieldPercent, value = 20f },
                fourPieceEffect = CurioFourPieceEffectId.PhDef1,
                fourPieceDescription = "While Shield is active, active character gains +15% DEF Shred on attacks and +8% Lifesteal."
            }
        },
        {
            "PH_DEF_2", new SetPreset
            {
                setId = "PH_DEF_2",
                displayName = "<PH DEF 2>",
                twoPieceBonus = new SetStatBonus { stat = CurioStatType.DefPercent, value = 15f },
                fourPieceEffect = CurioFourPieceEffectId.PhDef2,
                fourPieceDescription = "When using a Skill, increase all party members' ATK by 20% for 12s (0.5s cooldown)."
            }
        }
    };

    private static readonly Dictionary<string, CurioSetDefinition> RegisteredAssets = new Dictionary<string, CurioSetDefinition>();

    public static void RegisterAsset(CurioSetDefinition def)
    {
        if (def != null && !string.IsNullOrEmpty(def.setId))
        {
            RegisteredAssets[def.setId] = def;
        }
    }

    public static bool TryGetSetInfo(string setId, out SetPreset info)
    {
        if (string.IsNullOrEmpty(setId))
        {
            info = null;
            return false;
        }

        if (RegisteredAssets.TryGetValue(setId, out CurioSetDefinition asset))
        {
            info = new SetPreset
            {
                setId = asset.setId,
                displayName = asset.displayName,
                twoPieceBonus = asset.twoPieceBonus,
                fourPieceEffect = asset.fourPieceEffectId,
                fourPieceDescription = asset.fourPieceDescription
            };
            return true;
        }

        return Presets.TryGetValue(setId, out info);
    }

    public static IEnumerable<string> GetAllPresetIds() => Presets.Keys;
}