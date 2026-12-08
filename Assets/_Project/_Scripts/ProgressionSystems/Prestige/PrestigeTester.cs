/*
 * Script: PrestigeTester.cs
 * Purpose: Inspector and Play-mode test harness for testing Character and Weapon
 *          leveling (0-90 standard phase and 91-100 overlimit phase), Prestige
 *          gates (20/40/50/60/70/80/90), distinct material lists, and combined
 *          Character + Weapon Base ATK calculations.
 * Dependencies: System.Text, UnityEngine, PrestigeProgression.cs
 */

using System.Text;
using UnityEngine;

public class PrestigeTester : MonoBehaviour
{
    [Header("Test Mode")]
    [SerializeField] private PrestigeEntityType activeTestTarget = PrestigeEntityType.Character;
    [SerializeField] private bool allowLevels91To100 = true;

    [Header("Profiles")]
    [SerializeField] private PrestigeProgressionProfile characterProfile = new PrestigeProgressionProfile { displayName = "Vanguard Unit" };
    [SerializeField] private PrestigeProgressionProfile weaponProfile = new PrestigeProgressionProfile { displayName = "Chrono Blade" };

    private PrestigeProgressionProfile ActiveProfile =>
        activeTestTarget == PrestigeEntityType.Character ? characterProfile : weaponProfile;

    private void Awake()
    {
        if (characterProfile.prestigeGates == null || characterProfile.prestigeGates.Count == 0)
            characterProfile.ApplyDefaultSetup(PrestigeEntityType.Character);

        if (weaponProfile.prestigeGates == null || weaponProfile.prestigeGates.Count == 0)
            weaponProfile.ApplyDefaultSetup(PrestigeEntityType.Weapon);
    }

    [ContextMenu("1. Reset Both (Lv.0, Prestige 0)")]
    public void ResetBoth()
    {
        characterProfile.level = 0;
        characterProfile.prestigeRank = 0;
        characterProfile.unlockedPassives.Clear();
        characterProfile.ApplyDefaultSetup(PrestigeEntityType.Character);

        weaponProfile.level = 0;
        weaponProfile.prestigeRank = 0;
        weaponProfile.unlockedPassives.Clear();
        weaponProfile.ApplyDefaultSetup(PrestigeEntityType.Weapon);

        LogActiveState("Reset Both");
    }

    [ContextMenu("2. Level Active Target to Current Gate")]
    public void LevelToGate()
    {
        PrestigeProgressionProfile p = ActiveProfile;
        if (p.prestigeGates == null || p.prestigeGates.Count == 0)
            p.ApplyDefaultSetup(activeTestTarget);

        int needed = p.CurrentLevelCap - p.level;
        if (p.TryLevelUp(needed, allowLevels91To100, out string msg))
            Debug.Log($"[Level] {msg}");
        else
            Debug.LogWarning($"[Level Blocked] {msg}");

        LogActiveState("After Leveling");
    }

    [ContextMenu("3. Prestige Active Target")]
    public void PrestigeActiveTarget()
    {
        PrestigeProgressionProfile p = ActiveProfile;
        if (p.prestigeGates == null || p.prestigeGates.Count == 0)
            p.ApplyDefaultSetup(activeTestTarget);

        // Log the materials that would be consumed at this gate
        if (p.CanPrestige)
        {
            PrestigeGateData gate = p.prestigeGates[p.prestigeRank];
            var matList = new StringBuilder();
            foreach (var mat in gate.requiredMaterials)
            {
                matList.Append($"{mat.materialId} x{mat.amount}, ");
            }
            Debug.Log($"[Materials Consumed] Currency: {gate.currencyCost} | Items: {matList}");
        }

        if (p.TryPrestige(out string msg))
            Debug.Log($"[Prestige] {msg}");
        else
            Debug.LogWarning($"[Prestige Blocked] {msg}");

        LogActiveState("After Prestige");
    }

    private void LogActiveState(string label)
    {
        PrestigeProgressionProfile p = ActiveProfile;
        var sb = new StringBuilder();
        sb.AppendLine($"[{label}] {p.displayName} ({p.entityType}) | Lv.{p.level}/{p.CurrentLevelCap} | Prestige: {p.prestigeRank}/{p.MaxPrestigeRank}");

        if (p.entityType == PrestigeEntityType.Character)
        {
            sb.AppendLine($"  Character Base -> HP: {p.GetTotalBaseHp():0.#} | ATK: {p.GetTotalBaseAtk():0.#} | DEF: {p.GetTotalBaseDef():0.#} | {p.secondaryStatType}: +{p.GetTotalSecondaryStat():0.#}%");
        }
        else
        {
            sb.AppendLine($"  Weapon Base -> ATK: {p.GetTotalBaseAtk():0.#} | Substat ({p.secondaryStatType}): +{p.GetTotalSecondaryStat():0.#}%");
        }

        float combinedBaseAtk = characterProfile.GetTotalBaseAtk() + weaponProfile.GetTotalBaseAtk();
        sb.AppendLine($"  Combined Character + Weapon Base ATK (for Curio ATK% scaling): {combinedBaseAtk:0.#}");

        string passives = p.unlockedPassives.Count > 0 ? string.Join(", ", p.unlockedPassives) : "None";
        sb.AppendLine($"  Unlocked Passives: {passives}");

        Debug.Log(sb.ToString());
    }
}