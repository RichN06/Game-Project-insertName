/*
 * Script: CurioSetTester.cs
 * Purpose: Inspector and Play-mode test harness for equipping 5-slot Curio
 *          loadouts, verifying 2-Piece and 4-Piece set activation across all
 *          10 Curio sets, and previewing aggregated combat stats.
 * Dependencies: System.Text, UnityEngine, CurioTypes.cs, CurioGenerator.cs, CurioSetDefinition.cs, CurioLoadout.cs
 */

using System.Text;
using UnityEngine;

public class CurioSetTester : MonoBehaviour
{
    [Header("Set Test Configuration")]
    [Tooltip("Preset IDs: PH_Reaction_1, PH_Reaction_2, PH_Stun_1, PH_Stun_2, PH_ATK_1, PH_ATK_2, PH_ENRG_1, PH_ENRG_2, PH_DEF_1, PH_DEF_2")]
    [SerializeField] private string primarySetId = "PH_ATK_1";
    [SerializeField] private string secondarySetId = "PH_ATK_2";
    [SerializeField] private CurioRarity testRarity = CurioRarity.Gold;
    [SerializeField] private int equipLevel = 30;

    [Header("Sample Character Base Stats")]
    [SerializeField] private float sampleBaseHp = 10000f;
    [SerializeField] private float sampleBaseAtk = 850f;
    [SerializeField] private float sampleBaseDef = 600f;

    [Header("Active Loadout Preview")]
    [SerializeField] private CurioEquipmentLoadout testLoadout = new CurioEquipmentLoadout();

    [ContextMenu("1. Equip 4-Piece Primary Set (+1 Flex)")]
    public void EquipFourPieceSet()
    {
        EquipSlotRolled(CurioSlot.Crescent, primarySetId);
        EquipSlotRolled(CurioSlot.Collar, primarySetId);
        EquipSlotRolled(CurioSlot.PocketWatch, primarySetId);
        EquipSlotRolled(CurioSlot.Bracelet, primarySetId);
        EquipSlotRolled(CurioSlot.Circlet, secondarySetId); // 5th slot flex piece

        LogLoadoutSummary($"4-Piece [{primarySetId}] + 1 Flex [{secondarySetId}]");
    }

    [ContextMenu("2. Equip 2-Piece + 2-Piece Hybrid")]
    public void EquipTwoPlusTwoSet()
    {
        EquipSlotRolled(CurioSlot.Crescent, primarySetId);
        EquipSlotRolled(CurioSlot.Collar, primarySetId);
        EquipSlotRolled(CurioSlot.PocketWatch, secondarySetId);
        EquipSlotRolled(CurioSlot.Bracelet, secondarySetId);
        EquipSlotRolled(CurioSlot.Circlet, "FlexSet");

        LogLoadoutSummary($"2-Piece [{primarySetId}] + 2-Piece [{secondarySetId}]");
    }

    private void EquipSlotRolled(CurioSlot slot, string setId)
    {
        CurioInstance piece = CurioGenerator.RollCurio(slot, testRarity, setId, true);
        if (equipLevel > 0) piece.LevelUp(equipLevel);
        testLoadout.Equip(piece);
    }

    private void LogLoadoutSummary(string header)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== {header} ===");

        sb.AppendLine("Active 2-Piece Bonuses:");
        foreach (var set in testLoadout.ActiveTwoPieceSets)
        {
            sb.AppendLine($"  • {set.displayName}: {set.twoPieceBonus}");
        }

        sb.AppendLine("Active 4-Piece Effects:");
        if (testLoadout.ActiveFourPieceSets.Count == 0)
        {
            sb.AppendLine("  • None");
        }
        else
        {
            foreach (var set in testLoadout.ActiveFourPieceSets)
            {
                sb.AppendLine($"  • {set.displayName}: {set.fourPieceDescription}");
            }
        }

        float finalHp = sampleBaseHp * (1f + testLoadout.GetStatTotal(CurioStatType.HpPercent) / 100f) + testLoadout.GetStatTotal(CurioStatType.HpFlat);
        float finalAtk = sampleBaseAtk * (1f + testLoadout.GetStatTotal(CurioStatType.AtkPercent) / 100f) + testLoadout.GetStatTotal(CurioStatType.AtkFlat);
        float finalDef = sampleBaseDef * (1f + testLoadout.GetStatTotal(CurioStatType.DefPercent) / 100f) + testLoadout.GetStatTotal(CurioStatType.DefFlat);

        sb.AppendLine($"Sample Combat Totals -> Final HP: {finalHp:0.#} | Final ATK: {finalAtk:0.#} | Final DEF: {finalDef:0.#}");
        sb.AppendLine("Aggregated Curio + Set Stats:");
        foreach (var kvp in testLoadout.TotalStats)
        {
            sb.AppendLine($"  {kvp.Key}: {kvp.Value:+0.##;-0.##;0}");
        }

        Debug.Log(sb.ToString());
    }
}