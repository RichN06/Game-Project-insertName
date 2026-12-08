/*
 * Script: NexusTreeManager.cs
 * Purpose: Manages player Nexus Tree progression including currency spending,
 *          multi-tier node unlocking, per-node ON/OFF toggling, free single-node
 *          and full-tree refunds, and clean query helpers for movement, crafting,
 *          party swapping, and combat systems.
 * Dependencies: System, System.Collections.Generic, UnityEngine, NexusTreeTypes.cs
 */

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class NexusTreeProfile
{
    [SerializeField] private string currencyName = "Nexus Shards"; // Placeholder until named
    [SerializeField] private int availablePoints = 10;
    [SerializeField] private List<NexusNodeState> nodeStates = new List<NexusNodeState>();

    private Dictionary<NexusNodeId, NexusNodeState> _lookup;

    public event Action OnTreeUpdated;

    public string CurrencyName => currencyName;
    public int AvailablePoints => availablePoints;
    public IReadOnlyList<NexusNodeState> NodeStates => nodeStates;

    public void Initialize()
    {
        _lookup = new Dictionary<NexusNodeId, NexusNodeState>();

        for (int i = 0; i < nodeStates.Count; i++)
        {
            _lookup[nodeStates[i].nodeId] = nodeStates[i];
        }

        // Ensure every defined node exists in the profile
        foreach (var def in NexusTreeDatabase.GetAllDefinitions())
        {
            if (!_lookup.ContainsKey(def.nodeId))
            {
                var state = new NexusNodeState
                {
                    nodeId = def.nodeId,
                    unlockedTier = 0,
                    isEnabled = true
                };
                nodeStates.Add(state);
                _lookup[def.nodeId] = state;
            }
        }
    }

    private void EnsureLookup()
    {
        if (_lookup == null || _lookup.Count == 0)
        {
            Initialize();
        }
    }

    public void GrantPoints(int amount)
    {
        if (amount <= 0) return;
        availablePoints += amount;
        OnTreeUpdated?.Invoke();
    }

    public NexusNodeState GetState(NexusNodeId id)
    {
        EnsureLookup();
        return _lookup.TryGetValue(id, out NexusNodeState state) ? state : null;
    }

    /// <summary>
    /// Unlocks Tier 1 or upgrades an unlocked node by +1 tier (1 currency per tier).
    /// </summary>
    public bool TryUpgradeNode(NexusNodeId id, out string message)
    {
        EnsureLookup();

        if (!NexusTreeDatabase.TryGetDefinition(id, out NexusNodeDefinition def))
        {
            message = $"Unknown node: {id}";
            return false;
        }

        NexusNodeState state = GetState(id);
        if (state.unlockedTier >= def.MaxTier)
        {
            message = $"{def.displayName} is already at Max Tier ({def.MaxTier}).";
            return false;
        }

        if (availablePoints < 1)
        {
            message = $"Not enough {currencyName} (need 1, have {availablePoints}).";
            return false;
        }

        availablePoints -= 1;
        state.unlockedTier += 1;
        state.isEnabled = true;

        OnTreeUpdated?.Invoke();
        message = $"Upgraded {def.displayName} to Tier {state.unlockedTier}/{def.MaxTier}. Remaining {currencyName}: {availablePoints}.";
        return true;
    }

    /// <summary>
    /// Toggles an unlocked node ON or OFF without refunding its tier.
    /// </summary>
    public bool TrySetNodeEnabled(NexusNodeId id, bool enabled, out string message)
    {
        EnsureLookup();

        if (!NexusTreeDatabase.TryGetDefinition(id, out NexusNodeDefinition def))
        {
            message = $"Unknown node: {id}";
            return false;
        }

        NexusNodeState state = GetState(id);
        if (!state.IsUnlocked)
        {
            message = $"{def.displayName} must be unlocked before toggling.";
            return false;
        }

        state.isEnabled = enabled;
        OnTreeUpdated?.Invoke();
        message = $"{def.displayName} (Tier {state.unlockedTier}) is now {(enabled ? "ENABLED" : "DISABLED")}.";
        return true;
    }

    /// <summary>
    /// Refunds all tiers invested in a single node for free.
    /// </summary>
    public bool TryRefundNode(NexusNodeId id, out int refundedPoints)
    {
        EnsureLookup();
        refundedPoints = 0;

        NexusNodeState state = GetState(id);
        if (state == null || state.unlockedTier <= 0) return false;

        refundedPoints = state.unlockedTier;
        state.unlockedTier = 0;
        state.isEnabled = true;
        availablePoints += refundedPoints;

        OnTreeUpdated?.Invoke();
        return true;
    }

    /// <summary>
    /// Refunds all points invested across the entire Nexus Tree for free.
    /// </summary>
    public int RefundAll()
    {
        EnsureLookup();
        int totalRefunded = 0;

        for (int i = 0; i < nodeStates.Count; i++)
        {
            if (nodeStates[i].unlockedTier > 0)
            {
                totalRefunded += nodeStates[i].unlockedTier;
                nodeStates[i].unlockedTier = 0;
                nodeStates[i].isEnabled = true;
            }
        }

        availablePoints += totalRefunded;
        if (totalRefunded > 0)
        {
            OnTreeUpdated?.Invoke();
        }
        return totalRefunded;
    }

    // =========================================================================
    // CLEAN QUERY API FOR OTHER SYSTEMS (Combat, Movement, Crafting, Curios)
    // =========================================================================

    /// <summary>
    /// Returns the active primary value for a node (returns 0 if locked or toggled OFF).
    /// </summary>
    public float GetActiveValue(NexusNodeId id)
    {
        EnsureLookup();
        NexusNodeState state = GetState(id);
        if (state == null || !state.IsActive) return 0f;

        return NexusTreeDatabase.TryGetDefinition(id, out NexusNodeDefinition def)
            ? def.GetPrimaryValue(state.unlockedTier)
            : 0f;
    }

    public float GetActiveSecondaryValue(NexusNodeId id)
    {
        EnsureLookup();
        NexusNodeState state = GetState(id);
        if (state == null || !state.IsActive) return 0f;

        return NexusTreeDatabase.TryGetDefinition(id, out NexusNodeDefinition def)
            ? def.GetSecondaryValue(state.unlockedTier)
            : 0f;
    }

    public float GetActiveTertiaryValue(NexusNodeId id)
    {
        EnsureLookup();
        NexusNodeState state = GetState(id);
        if (state == null || !state.IsActive) return 0f;

        return NexusTreeDatabase.TryGetDefinition(id, out NexusNodeDefinition def)
            ? def.GetTertiaryValue(state.unlockedTier)
            : 0f;
    }

    public bool IsNodeActive(NexusNodeId id)
    {
        EnsureLookup();
        NexusNodeState state = GetState(id);
        return state != null && state.IsActive;
    }

    /// <summary>
    /// Helper for Big Time Merchant: applies cost discount to crafting, fusing, and transmuting.
    /// </summary>
    public int GetDiscountedCost(int baseCost)
    {
        float discountPct = GetActiveValue(NexusNodeId.BigTimeMerchant);
        return Mathf.Max(0, Mathf.RoundToInt(baseCost * (1f - discountPct / 100f)));
    }

    /// <summary>
    /// Helper for Salvager's Eye: rolls 1/2/3% chance to refund 1 random crafting material.
    /// </summary>
    public bool TryRollSalvagersEyeRefund()
    {
        float chancePct = GetActiveValue(NexusNodeId.SalvagersEye);
        if (chancePct <= 0f) return false;
        return UnityEngine.Random.Range(0f, 100f) < chancePct;
    }
}

public class NexusTreeManager : MonoBehaviour
{
    public static NexusTreeManager Instance { get; private set; }

    [SerializeField] private NexusTreeProfile profile = new NexusTreeProfile();

    public NexusTreeProfile Profile => profile;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        profile.Initialize();
    }
}