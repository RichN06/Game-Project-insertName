/*
 * Script: NexusTreeTypes.cs
 * Purpose: Defines the branches, node IDs, tiered value definitions, runtime
 *          unlock/toggle state, and default preset database for the universal
 *          team-wide Nexus Tree progression system.
 * Dependencies: System, System.Collections.Generic, UnityEngine
 */

using System;
using System.Collections.Generic;
using UnityEngine;

public enum NexusBranch
{
    PioneersTrail,       // General QoL
    TacticalEdge,        // Combat QoL
    FortifyAndFortitude  // Team Fluidity & QoL
}

public enum NexusNodeId
{
    // --- Branch 1: Pioneer's Trail (General QoL) ---
    EnduringVigor,       // +x/y% Stamina Pool
    PathfindersStride,   // -x/y% Sprint/Climb Stamina Cost
    SecondWind,          // +x% Stamina Recovery Rate
    FleetingFootwork,    // +x/y/z% Out-of-Combat Move Speed
    MagneticAura,        // +x/y/z% Pickup Radius
    BountifulYield,      // +x/y/z% Currency & Natural Material Yield
    BigTimeMerchant,     // -x/y% Crafting, Fusing & Transmuting Cost
    SalvagersEye,        // 1/2/3% chance to refund 1 random material on craft/salvage

    // --- Branch 2: Tactical Edge (Combat QoL) ---
    TagTeam,             // -10/20% Character Swap Cooldown
    TetherFromAether,    // +5% Natural Energy Regeneration
    IronWill,            // -10/20/30% Stun/CC Duration/Effect Taken
    OverflowResonance,   // Refund x/y/z% of excess energy on Ultimate cast
    MasterReflexes,      // +0.1s Dash Invulnerability window
    KineticCatch,        // Perfect Dodge restores x/y/z% Stamina (5s CD)
    GrandEntry,          // Swap grants 0.5/1/1.5s Interruption RES

    // --- Branch 3: Fortify & Fortitude (Team Fluidity & QoL) ---
    Vitality,            // +3/4/5% Max HP to all party members
    Bulwark,             // +3/4/5% DEF to all party members
    ShieldGate,          // Shield break grants 0.5/1/2s Invulnerability
    CatalyticSpark,      // +1/2/3% Base Reaction DMG
    FieldMedic,          // Out-of-combat 5s -> heal 1% HP/s up to 50% Max HP
    PerceptiveMind,      // -x/y% Environmental DMG taken
    BerserkersRage,      // Below 50% HP -> +x/y/z% DMG dealt
    LastStand            // Fatal hit -> survive at 1 HP, invuln 1/1.5/2s, +DMG & +DEF (300s CD)
}

[Serializable]
public class NexusNodeDefinition
{
    public NexusNodeId nodeId;
    public NexusBranch branch;
    public string displayName;
    [TextArea(1, 3)]
    public string description;

    [Tooltip("Primary effect value per tier (index 0 = Tier 1, index 1 = Tier 2, etc.).")]
    public float[] primaryTierValues;

    [Tooltip("Optional secondary values (e.g., Last Stand bonus DMG%, DEF%, or buff duration).")]
    public float[] secondaryTierValues;
    public float[] tertiaryTierValues;
    public float cooldownSeconds;

    public int MaxTier => primaryTierValues != null ? primaryTierValues.Length : 1;

    public float GetPrimaryValue(int tier)
    {
        if (tier <= 0 || primaryTierValues == null || primaryTierValues.Length == 0) return 0f;
        return primaryTierValues[Mathf.Clamp(tier - 1, 0, primaryTierValues.Length - 1)];
    }

    public float GetSecondaryValue(int tier)
    {
        if (tier <= 0 || secondaryTierValues == null || secondaryTierValues.Length == 0) return 0f;
        return secondaryTierValues[Mathf.Clamp(tier - 1, 0, secondaryTierValues.Length - 1)];
    }

    public float GetTertiaryValue(int tier)
    {
        if (tier <= 0 || tertiaryTierValues == null || tertiaryTierValues.Length == 0) return 0f;
        return tertiaryTierValues[Mathf.Clamp(tier - 1, 0, tertiaryTierValues.Length - 1)];
    }
}

[Serializable]
public class NexusNodeState
{
    public NexusNodeId nodeId;
    public int unlockedTier = 0; // 0 = locked, 1..MaxTier = unlocked
    public bool isEnabled = true;

    public bool IsUnlocked => unlockedTier > 0;
    public bool IsActive => unlockedTier > 0 && isEnabled;
}

public static class NexusTreeDatabase
{
    private static readonly Dictionary<NexusNodeId, NexusNodeDefinition> Definitions = new Dictionary<NexusNodeId, NexusNodeDefinition>
    {
        // ==================== PIONEER'S TRAIL (General QoL) ====================
        {
            NexusNodeId.EnduringVigor, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.EnduringVigor,
                branch = NexusBranch.PioneersTrail,
                displayName = "Enduring Vigor",
                description = "Increase total Stamina Pool by 10% / 20%.",
                primaryTierValues = new[] { 10f, 20f } // WIP x/y%
            }
        },
        {
            NexusNodeId.PathfindersStride, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.PathfindersStride,
                branch = NexusBranch.PioneersTrail,
                displayName = "Pathfinder's Stride",
                description = "Reduce Stamina Consumption when sprinting or climbing by 10% / 20%.",
                primaryTierValues = new[] { 10f, 20f } // WIP -x/y%
            }
        },
        {
            NexusNodeId.SecondWind, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.SecondWind,
                branch = NexusBranch.PioneersTrail,
                displayName = "Second Wind",
                description = "Increase Stamina Recovery Rate by 15%.",
                primaryTierValues = new[] { 15f } // WIP x%
            }
        },
        {
            NexusNodeId.FleetingFootwork, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.FleetingFootwork,
                branch = NexusBranch.PioneersTrail,
                displayName = "Fleeting Footwork",
                description = "Increase movement speed out-of-combat by 5% / 10% / 15%.",
                primaryTierValues = new[] { 5f, 10f, 15f } // WIP x/y/z%
            }
        },
        {
            NexusNodeId.MagneticAura, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.MagneticAura,
                branch = NexusBranch.PioneersTrail,
                displayName = "Magnetic Aura",
                description = "Expand pickup radius by 15% / 30% / 50%.",
                primaryTierValues = new[] { 15f, 30f, 50f } // WIP x/y/z%
            }
        },
        {
            NexusNodeId.BountifulYield, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.BountifulYield,
                branch = NexusBranch.PioneersTrail,
                displayName = "Bountiful Yield",
                description = "Increase currency & natural material yield by 5% / 10% / 15%.",
                primaryTierValues = new[] { 5f, 10f, 15f } // WIP x/y/z%
            }
        },
        {
            NexusNodeId.BigTimeMerchant, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.BigTimeMerchant,
                branch = NexusBranch.PioneersTrail,
                displayName = "Big Time Merchant",
                description = "Reduce the cost of crafting, fusing, and transmuting by 10% / 20%.",
                primaryTierValues = new[] { 10f, 20f } // WIP x/y%
            }
        },
        {
            NexusNodeId.SalvagersEye, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.SalvagersEye,
                branch = NexusBranch.PioneersTrail,
                displayName = "Salvager's Eye",
                description = "1% / 2% / 3% chance to refund 1 random crafting material when crafting or salvaging Curios.",
                primaryTierValues = new[] { 1f, 2f, 3f }
            }
        },

        // ==================== TACTICAL EDGE (Combat QoL) ====================
        {
            NexusNodeId.TagTeam, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.TagTeam,
                branch = NexusBranch.TacticalEdge,
                displayName = "Tag Team",
                description = "Reduce character swap cooldown by 10% / 20%.",
                primaryTierValues = new[] { 10f, 20f }
            }
        },
        {
            NexusNodeId.TetherFromAether, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.TetherFromAether,
                branch = NexusBranch.TacticalEdge,
                displayName = "Tether from Aether",
                description = "Increase natural energy regeneration by 5%.",
                primaryTierValues = new[] { 5f }
            }
        },
        {
            NexusNodeId.IronWill, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.IronWill,
                branch = NexusBranch.TacticalEdge,
                displayName = "Iron Will",
                description = "Reduce stun/CC effects taken by 10% / 20% / 30%.",
                primaryTierValues = new[] { 10f, 20f, 30f }
            }
        },
        {
            NexusNodeId.OverflowResonance, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.OverflowResonance,
                branch = NexusBranch.TacticalEdge,
                displayName = "Overflow Resonance",
                description = "When casting an Ultimate with excess energy, refund 10% / 15% / 20% of the consumed energy.",
                primaryTierValues = new[] { 10f, 15f, 20f } // WIP x/y/z%
            }
        },
        {
            NexusNodeId.MasterReflexes, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.MasterReflexes,
                branch = NexusBranch.TacticalEdge,
                displayName = "Master Reflexes",
                description = "Increase the Invulnerability window when dashing by 0.1 seconds.",
                primaryTierValues = new[] { 0.1f }
            }
        },
        {
            NexusNodeId.KineticCatch, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.KineticCatch,
                branch = NexusBranch.TacticalEdge,
                displayName = "Kinetic Catch",
                description = "Executing a Perfect Dodge restores 10% / 15% / 20% Stamina (5s cooldown).",
                primaryTierValues = new[] { 10f, 15f, 20f }, // WIP x/y/z%
                cooldownSeconds = 5f
            }
        },
        {
            NexusNodeId.GrandEntry, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.GrandEntry,
                branch = NexusBranch.TacticalEdge,
                displayName = "Grand Entry",
                description = "Swapping to a new character grants Interruption RES for 0.5 / 1.0 / 1.5 seconds.",
                primaryTierValues = new[] { 0.5f, 1.0f, 1.5f }
            }
        },

        // ==================== FORTIFY & FORTITUDE (Team Fluidity & QoL) ====================
        {
            NexusNodeId.Vitality, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.Vitality,
                branch = NexusBranch.FortifyAndFortitude,
                displayName = "Vitality",
                description = "Grants +3% / +4% / +5% Max HP to all party members.",
                primaryTierValues = new[] { 3f, 4f, 5f }
            }
        },
        {
            NexusNodeId.Bulwark, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.Bulwark,
                branch = NexusBranch.FortifyAndFortitude,
                displayName = "Bulwark",
                description = "Grants +3% / +4% / +5% DEF to all party members.",
                primaryTierValues = new[] { 3f, 4f, 5f }
            }
        },
        {
            NexusNodeId.ShieldGate, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.ShieldGate,
                branch = NexusBranch.FortifyAndFortitude,
                displayName = "Shield Gate",
                description = "When an active party member's shields completely deplete, become invulnerable for 0.5 / 1.0 / 2.0 seconds.",
                primaryTierValues = new[] { 0.5f, 1.0f, 2.0f }
            }
        },
        {
            NexusNodeId.CatalyticSpark, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.CatalyticSpark,
                branch = NexusBranch.FortifyAndFortitude,
                displayName = "Catalytic Spark",
                description = "Increase base Reaction DMG by +1% / +2% / +3%.",
                primaryTierValues = new[] { 1f, 2f, 3f }
            }
        },
        {
            NexusNodeId.FieldMedic, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.FieldMedic,
                branch = NexusBranch.FortifyAndFortitude,
                displayName = "Field Medic",
                description = "After being out-of-combat for 5s, restore 1% HP/s up to 50% Max HP for the whole team.",
                primaryTierValues = new[] { 1f },     // 1% HP/s
                secondaryTierValues = new[] { 50f },  // up to 50% Max HP
                cooldownSeconds = 5f                  // 5s out-of-combat delay
            }
        },
        {
            NexusNodeId.PerceptiveMind, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.PerceptiveMind,
                branch = NexusBranch.FortifyAndFortitude,
                displayName = "Perceptive Mind",
                description = "Decrease environmental DMG taken by 15% / 30%.",
                primaryTierValues = new[] { 15f, 30f } // WIP -x/y%
            }
        },
        {
            NexusNodeId.BerserkersRage, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.BerserkersRage,
                branch = NexusBranch.FortifyAndFortitude,
                displayName = "Berserker's Rage",
                description = "When a character's HP falls below 50% of Max HP, deal +8% / +12% / +16% increased DMG.",
                primaryTierValues = new[] { 8f, 12f, 16f } // WIP x/y/z%
            }
        },
        {
            NexusNodeId.LastStand, new NexusNodeDefinition
            {
                nodeId = NexusNodeId.LastStand,
                branch = NexusBranch.FortifyAndFortitude,
                displayName = "Last Stand",
                description = "On fatal hit, survive at 1 HP with 1 / 1.5 / 2s invulnerability, +15/20/25% DMG, and +15/20/25% DEF for 6/8/10s (300s cooldown).",
                primaryTierValues = new[] { 1f, 1.5f, 2f },     // Invuln duration (s)
                secondaryTierValues = new[] { 15f, 20f, 25f }, // +DMG% and +DEF% (WIP)
                tertiaryTierValues = new[] { 6f, 8f, 10f },    // Buff duration in seconds (WIP)
                cooldownSeconds = 300f
            }
        }
    };

    public static bool TryGetDefinition(NexusNodeId id, out NexusNodeDefinition def)
    {
        return Definitions.TryGetValue(id, out def);
    }

    public static IEnumerable<NexusNodeDefinition> GetAllDefinitions() => Definitions.Values;
}