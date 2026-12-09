using System.Collections.Generic;
using UnityEngine;

public class CurioWaveDropper : MonoBehaviour
{
    [Header("Backpack Target")]
    [SerializeField] private CurioBackpackUI curioBackpackUI;

    [Header("Drop Roll Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float dropChance = 0.35f;
    [SerializeField] private bool allowNegativeSubstats = true;
    [SerializeField] private CurioRarity[] rarityPool =
    {
        CurioRarity.Green,
        CurioRarity.Blue,
        CurioRarity.Purple,
        CurioRarity.Gold
    };

    private void Awake()
    {
        if (curioBackpackUI == null)
        {
            curioBackpackUI = FindFirstObjectByType<CurioBackpackUI>();
        }
    }

    /// <summary>
    /// Rolls for a Curio drop and sends it straight to the player's backpack.
    /// Returns true if a Curio was awarded.
    /// </summary>
    public bool TryRollWaveDrop(float? customChance = null)
    {
        float chance = customChance ?? dropChance;
        if (Random.value > chance) return false;

        if (curioBackpackUI == null)
        {
            curioBackpackUI = FindFirstObjectByType<CurioBackpackUI>();
            if (curioBackpackUI == null) return false;
        }

        string[] setIds = new List<string>(CurioSetDatabase.GetAllPresetIds()).ToArray();
        CurioSlot[] slots = (CurioSlot[])System.Enum.GetValues(typeof(CurioSlot));

        string setId = setIds.Length > 0 ? setIds[Random.Range(0, setIds.Length)] : "PH_ATK_1";
        CurioSlot slot = slots[Random.Range(0, slots.Length)];
        CurioRarity rarity = (rarityPool != null && rarityPool.Length > 0)
            ? rarityPool[Random.Range(0, rarityPool.Length)]
            : CurioRarity.Blue;

        CurioInstance dropped = CurioGenerator.RollCurio(slot, rarity, setId, allowNegativeSub: allowNegativeSubstats);
        curioBackpackUI.AddToBackpack(dropped);
        return true;
    }
}