/*
 * Script: CurioTester.cs
 * Purpose: Inspector and Play-mode test harness for generating Curios across
 *          slots/rarities, stepping levels (0-30), testing Curio Fusion
 *          (sacrificing Curio A into Curio B), and testing Curio Transmutation
 *          (weighted upgrade redistribution at Lv. 30 with accept/reject preview).
 * Dependencies: System.Collections.Generic, System.Text, UnityEngine, CurioTypes.cs, CurioGenerator.cs, CurioModificationSystem.cs
 */

using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class CurioTester : MonoBehaviour
{
    [Header("Roll Settings")]
    [SerializeField] private string testSetId = "CrimsonEcho";
    [SerializeField] private CurioSlot testSlot = CurioSlot.Bracelet;
    [SerializeField] private CurioRarity testRarity = CurioRarity.Gold;
    [SerializeField] private bool allowNegativeSubstat = true;

    [Header("Primary Curio (Target B)")]
    [SerializeField] private CurioInstance currentCurio;

    [Header("Fusion Test (Sacrifice A -> Target B)")]
    [SerializeField] private CurioInstance sacrificeCurioA;
    [SerializeField] private bool fuseMainStat = false;
    [SerializeField] private int sourceSubIndexA = 0;
    [SerializeField] private int targetSubIndexB = 0;

    [Header("Transmutation Test (Max Level Only)")]
    [SerializeField] private List<int> focusedSubstatIndices = new List<int> { 0 };
    [SerializeField] private List<RolledStat> transmutationPreview = new List<RolledStat>();

    [ContextMenu("1. Roll Primary Curio (Target B)")]
    public void RollNewCurio()
    {
        currentCurio = CurioGenerator.RollCurio(testSlot, testRarity, testSetId, allowNegativeSubstat);
        LogCurio("Rolled Target B", currentCurio);
    }

    [ContextMenu("2. Level Up Target B (+5)")]
    public void LevelUpFive()
    {
        if (currentCurio == null) RollNewCurio();
        currentCurio.LevelUp(5);
        LogCurio("Target B +5 Levels", currentCurio);
    }

    [ContextMenu("3. Max Out Target B (Lv. 30)")]
    public void MaxOutLevel()
    {
        if (currentCurio == null) RollNewCurio();
        currentCurio.LevelUp(CurioInstance.MaxLevel);
        LogCurio("Target B at Lv. 30", currentCurio);
    }

    [ContextMenu("4. Roll Sacrifice Curio A (Matching Slot/Set/Rarity)")]
    public void RollSacrificeCurioA()
    {
        sacrificeCurioA = CurioGenerator.RollCurio(testSlot, testRarity, testSetId, false);
        LogCurio("Rolled Sacrifice A", sacrificeCurioA);
    }

    [ContextMenu("5. Fuse Sacrifice A into Target B")]
    public void FuseAToB()
    {
        if (currentCurio == null) RollNewCurio();
        if (sacrificeCurioA == null) RollSacrificeCurioA();

        StatSelection src = fuseMainStat ? StatSelection.Main() : StatSelection.Sub(sourceSubIndexA);
        StatSelection dst = fuseMainStat ? StatSelection.Main() : StatSelection.Sub(targetSubIndexB);

        if (CurioModify.TryFuseCurios(ref sacrificeCurioA, currentCurio, src, dst, out string msg))
        {
            Debug.Log($"[Fusion] {msg}");
            LogCurio("Fused Result C", currentCurio);
        }
        else
        {
            Debug.LogWarning($"[Fusion Blocked] {msg}");
        }
    }

    [ContextMenu("6. Roll Transmutation Preview (Requires Lv. 30)")]
    public void RollTransmutation()
    {
        if (currentCurio == null) RollNewCurio();

        if (CurioModify.TryRollTransmutationPreview(
            currentCurio, focusedSubstatIndices, out List<RolledStat> preview, out string reason))
        {
            transmutationPreview = preview;
            var sb = new StringBuilder();
            sb.AppendLine("[Transmutation Preview] Old vs New:");
            for (int i = 0; i < currentCurio.subStats.Count; i++)
            {
                sb.AppendLine($"  Slot {i}: OLD {currentCurio.subStats[i]}  --->  NEW {transmutationPreview[i]}");
            }
            Debug.Log(sb.ToString());
        }
        else
        {
            Debug.LogWarning($"[Transmutation Blocked] {reason}");
        }
    }

    [ContextMenu("7. Accept Transmutation Preview")]
    public void AcceptTransmutation()
    {
        if (currentCurio == null || transmutationPreview == null || transmutationPreview.Count == 0)
        {
            Debug.LogWarning("[Transmutation] No preview available to accept.");
            return;
        }

        CurioModify.ApplyTransmutation(currentCurio, transmutationPreview);
        transmutationPreview.Clear();
        LogCurio("Transmutation Accepted", currentCurio);
    }

    private void LogCurio(string label, CurioInstance curio)
    {
        if (curio == null) return;
        var sb = new StringBuilder();
        sb.AppendLine($"[{label}] [{curio.setId}] {curio.rarity} {curio.slot} | Lv.{curio.level}/{CurioInstance.MaxLevel} | Fusions: {curio.fusionCount}/{CurioInstance.MaxFusions} | Subs: {curio.subStats.Count}/{curio.maxSubStats}");
        sb.AppendLine($"  Main: {curio.mainStat}");
        for (int i = 0; i < curio.subStats.Count; i++)
        {
            sb.AppendLine($"  Sub {i}: {curio.subStats[i]}");
        }
        Debug.Log(sb.ToString());
    }
}