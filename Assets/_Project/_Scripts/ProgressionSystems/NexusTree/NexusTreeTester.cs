/*
 * Script: NexusTreeTester.cs
 * Purpose: Inspector and Play-mode test harness for unlocking Nexus Tree node
 *          tiers, toggling nodes ON/OFF, testing free refunds, and inspecting
 *          active team-wide QoL and combat values.
 * Dependencies: System.Text, UnityEngine, NexusTreeTypes.cs, NexusTreeManager.cs
 */

using System.Text;
using UnityEngine;

public class NexusTreeTester : MonoBehaviour
{
    [Header("Test Target")]
    [SerializeField] private NexusNodeId targetNode = NexusNodeId.TagTeam;
    [SerializeField] private int pointsToGrant = 5;

    [Header("Live Nexus Profile")]
    [SerializeField] private NexusTreeProfile testProfile = new NexusTreeProfile();

    private void Awake()
    {
        testProfile.Initialize();
    }

    [ContextMenu("1. Grant Points")]
    public void GrantPoints()
    {
        testProfile.GrantPoints(pointsToGrant);
        Debug.Log($"[Nexus] Granted {pointsToGrant} {testProfile.CurrencyName}. Total: {testProfile.AvailablePoints}");
    }

    [ContextMenu("2. Upgrade Target Node (+1 Tier)")]
    public void UpgradeTargetNode()
    {
        if (testProfile.TryUpgradeNode(targetNode, out string msg))
            Debug.Log($"[Nexus] {msg} | Active Value: {testProfile.GetActiveValue(targetNode)}");
        else
            Debug.LogWarning($"[Nexus] {msg}");
    }

    [ContextMenu("3. Toggle Target Node ON / OFF")]
    public void ToggleTargetNode()
    {
        NexusNodeState state = testProfile.GetState(targetNode);
        bool nextState = state == null || !state.isEnabled;
        if (testProfile.TrySetNodeEnabled(targetNode, nextState, out string msg))
            Debug.Log($"[Nexus] {msg} | Active Value: {testProfile.GetActiveValue(targetNode)}");
        else
            Debug.LogWarning($"[Nexus] {msg}");
    }

    [ContextMenu("4. Refund Target Node (Free)")]
    public void RefundTargetNode()
    {
        if (testProfile.TryRefundNode(targetNode, out int refunded))
            Debug.Log($"[Nexus] Refunded {refunded} {testProfile.CurrencyName} from {targetNode}. Available: {testProfile.AvailablePoints}");
        else
            Debug.LogWarning($"[Nexus] Nothing to refund on {targetNode}.");
    }

    [ContextMenu("5. Refund Entire Tree (Free)")]
    public void RefundEntireTree()
    {
        int total = testProfile.RefundAll();
        Debug.Log($"[Nexus] Full tree refund complete (+{total} {testProfile.CurrencyName}). Available: {testProfile.AvailablePoints}");
    }

    [ContextMenu("6. Log All Active Nodes")]
    public void LogAllActiveNodes()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== Active Nexus Tree Perks ({testProfile.CurrencyName}: {testProfile.AvailablePoints}) ===");
        foreach (var state in testProfile.NodeStates)
        {
            if (!state.IsUnlocked) continue;
            NexusTreeDatabase.TryGetDefinition(state.nodeId, out NexusNodeDefinition def);
            string status = state.isEnabled ? "ON" : "OFF";
            sb.AppendLine($"  [{status}] [{def.branch}] {def.displayName} (Tier {state.unlockedTier}/{def.MaxTier}) -> Active Value: {testProfile.GetActiveValue(state.nodeId)}");
        }
        Debug.Log(sb.ToString());
    }
}