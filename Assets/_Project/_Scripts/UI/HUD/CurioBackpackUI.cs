using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CurioBackpackUI : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private CurioLoadout targetLoadout;
    [SerializeField] private HealthSystem targetHealthSystem;
    [SerializeField] private CharacterStatsBridge targetStatsBridge;
    [SerializeField] private GameObject panelRoot;

    [Header("5 Equipped Slot Buttons (Crescent, Collar, PocketWatch, Bracelet, Circlet)")]
    [SerializeField] private Button crescentButton;
    [SerializeField] private TextMeshProUGUI crescentLabel;

    [SerializeField] private Button collarButton;
    [SerializeField] private TextMeshProUGUI collarLabel;

    [SerializeField] private Button pocketWatchButton;
    [SerializeField] private TextMeshProUGUI pocketWatchLabel;

    [SerializeField] private Button braceletButton;
    [SerializeField] private TextMeshProUGUI braceletLabel;

    [SerializeField] private Button circletButton;
    [SerializeField] private TextMeshProUGUI circletLabel;

    [Header("Backpack List")]
    [SerializeField] private Transform backpackContent;
    [SerializeField] private Button backpackItemPrefab;

    [Header("Selected Curio Inspector & Actions")]
    [SerializeField] private TextMeshProUGUI selectedTitleText;
    [SerializeField] private TextMeshProUGUI selectedDetailsText;
    [SerializeField] private Button equipOrUnequipButton;
    [SerializeField] private TextMeshProUGUI equipOrUnequipLabel;
    [SerializeField] private Button upgradeButton;
    [SerializeField] private TextMeshProUGUI upgradeButtonLabel;
    [SerializeField] private int levelsPerUpgrade = 1;

    [Header("Set Bonuses, Total Stats & Close")]
    [SerializeField] private TextMeshProUGUI activeSetsText;
    [SerializeField] private TextMeshProUGUI totalStatsText;
    [SerializeField] private Button closeButton;

    [Header("Optional Starter Test Items")]
    [SerializeField] private bool populateStarterTestCurios = true;
    [SerializeField] private int starterCurioCount = 6;

    // Unequipped Curios in the player's backpack
    private readonly List<CurioInstance> backpackItems = new List<CurioInstance>();
    private readonly List<GameObject> spawnedRows = new List<GameObject>();

    private CurioInstance selectedCurio;
    private bool selectedIsEquipped;
    private CurioSlot inspectedSlot = CurioSlot.Crescent;

    public IReadOnlyList<CurioInstance> BackpackItems => backpackItems;

    private void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;

        ResolvePlayerReferences();
        BindButtons();

        if (populateStarterTestCurios && backpackItems.Count == 0)
        {
            string[] setIds = new List<string>(CurioSetDatabase.GetAllPresetIds()).ToArray();
            CurioSlot[] slots = (CurioSlot[])System.Enum.GetValues(typeof(CurioSlot));
            CurioRarity[] rarities = { CurioRarity.Green, CurioRarity.Blue, CurioRarity.Purple, CurioRarity.Gold };

            for (int i = 0; i < starterCurioCount; i++)
            {
                string setId = setIds.Length > 0 ? setIds[i % setIds.Length] : "PH_ATK_1";
                CurioSlot slot = slots[i % slots.Length];
                CurioRarity rarity = rarities[Mathf.Min(rarities.Length - 1, i / 2)];
                backpackItems.Add(CurioGenerator.RollCurio(slot, rarity, setId, allowNegativeSub: true));
            }
        }

        if (backpackItems.Count > 0)
        {
            SelectBackpackCurio(backpackItems[0]);
        }
        else
        {
            SelectEquippedSlot(CurioSlot.Crescent);
        }
    }

    private void OnEnable()
    {
        ResolvePlayerReferences();

        if (targetLoadout != null && targetLoadout.Loadout != null)
        {
            targetLoadout.Loadout.OnLoadoutChanged += HandleLoadoutChanged;
        }

        RefreshAllUI();
    }

    private void OnDisable()
    {
        if (targetLoadout != null && targetLoadout.Loadout != null)
        {
            targetLoadout.Loadout.OnLoadoutChanged -= HandleLoadoutChanged;
        }
    }

    private void ResolvePlayerReferences()
    {
        if (targetLoadout == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                targetLoadout = player.GetComponentInChildren<CurioLoadout>();
                if (targetHealthSystem == null) targetHealthSystem = player.GetComponentInChildren<HealthSystem>();
                if (targetStatsBridge == null) targetStatsBridge = player.GetComponentInChildren<CharacterStatsBridge>();
            }
        }
        else
        {
            if (targetHealthSystem == null) targetHealthSystem = targetLoadout.GetComponent<HealthSystem>();
            if (targetStatsBridge == null) targetStatsBridge = targetLoadout.GetComponent<CharacterStatsBridge>();
        }
    }

    private void BindButtons()
    {
        if (crescentButton != null) crescentButton.onClick.AddListener(() => SelectEquippedSlot(CurioSlot.Crescent));
        if (collarButton != null) collarButton.onClick.AddListener(() => SelectEquippedSlot(CurioSlot.Collar));
        if (pocketWatchButton != null) pocketWatchButton.onClick.AddListener(() => SelectEquippedSlot(CurioSlot.PocketWatch));
        if (braceletButton != null) braceletButton.onClick.AddListener(() => SelectEquippedSlot(CurioSlot.Bracelet));
        if (circletButton != null) circletButton.onClick.AddListener(() => SelectEquippedSlot(CurioSlot.Circlet));

        if (equipOrUnequipButton != null) equipOrUnequipButton.onClick.AddListener(OnEquipOrUnequipClicked);
        if (upgradeButton != null) upgradeButton.onClick.AddListener(OnUpgradeClicked);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
    }

    // Call this from wave drop / auto-pickup logic to add dropped Curios to the backpack
    public void AddToBackpack(CurioInstance curio)
    {
        if (curio == null) return;
        backpackItems.Add(curio);

        if (panelRoot != null && panelRoot.activeInHierarchy)
        {
            RefreshBackpackList();
        }
    }

    public void OpenPanel()
    {
        if (panelRoot != null) panelRoot.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        RefreshAllUI();
    }

    public void ClosePanel()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void HandleLoadoutChanged()
    {
        if (targetHealthSystem != null)
        {
            targetHealthSystem.RefreshMaxHealth(fillToFull: false);
        }

        RefreshAllUI();
    }

    private void SelectEquippedSlot(CurioSlot slot)
    {
        inspectedSlot = slot;
        selectedIsEquipped = true;
        selectedCurio = targetLoadout != null && targetLoadout.Loadout != null
            ? targetLoadout.Loadout.GetEquipped(slot)
            : null;

        RefreshSelectedInspector();
    }

    private void SelectBackpackCurio(CurioInstance curio)
    {
        selectedCurio = curio;
        selectedIsEquipped = false;
        if (curio != null) inspectedSlot = curio.slot;

        RefreshSelectedInspector();
    }

    private void OnEquipOrUnequipClicked()
    {
        if (targetLoadout == null || targetLoadout.Loadout == null) return;

        if (selectedIsEquipped)
        {
            CurioInstance unequipped = targetLoadout.Loadout.Unequip(inspectedSlot);
            if (unequipped != null)
            {
                backpackItems.Add(unequipped);
                selectedCurio = null;
            }
        }
        else if (selectedCurio != null)
        {
            backpackItems.Remove(selectedCurio);
            CurioInstance previousEquipped = targetLoadout.Loadout.Equip(selectedCurio);
            if (previousEquipped != null)
            {
                backpackItems.Add(previousEquipped);
            }

            selectedIsEquipped = true;
            inspectedSlot = selectedCurio.slot;
            selectedCurio = targetLoadout.Loadout.GetEquipped(inspectedSlot);
        }

        RefreshAllUI();
    }

    private void OnUpgradeClicked()
    {
        if (selectedCurio == null || selectedCurio.IsMaxLevel) return;

        selectedCurio.LevelUp(Mathf.Max(1, levelsPerUpgrade));

        if (selectedIsEquipped && targetLoadout != null && targetLoadout.Loadout != null)
        {
            targetLoadout.Loadout.Recalculate();
        }

        RefreshAllUI();
    }

    public void RefreshAllUI()
    {
        RefreshSlotButtons();
        RefreshBackpackList();
        RefreshSelectedInspector();
        RefreshSetsAndStatsPanel();
    }

    private void RefreshSlotButtons()
    {
        SetSlotButtonText(CurioSlot.Crescent, crescentLabel);
        SetSlotButtonText(CurioSlot.Collar, collarLabel);
        SetSlotButtonText(CurioSlot.PocketWatch, pocketWatchLabel);
        SetSlotButtonText(CurioSlot.Bracelet, braceletLabel);
        SetSlotButtonText(CurioSlot.Circlet, circletLabel);
    }

    private void SetSlotButtonText(CurioSlot slot, TextMeshProUGUI label)
    {
        if (label == null) return;

        CurioInstance equipped = targetLoadout != null && targetLoadout.Loadout != null
            ? targetLoadout.Loadout.GetEquipped(slot)
            : null;

        if (equipped == null)
        {
            label.text = $"{slot}: <color=#9AA0A6>Empty</color>";
        }
        else
        {
            string setName = GetSetDisplayName(equipped.setId);
            label.text = $"{slot}: [{equipped.rarity}] {setName} (Lv.{equipped.level}/{CurioInstance.MaxLevel})";
        }
    }

    private void RefreshBackpackList()
    {
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null) Destroy(spawnedRows[i]);
        }
        spawnedRows.Clear();

        if (backpackContent == null || backpackItemPrefab == null) return;

        for (int i = 0; i < backpackItems.Count; i++)
        {
            CurioInstance item = backpackItems[i];
            if (item == null) continue;

            Button rowBtn = Instantiate(backpackItemPrefab, backpackContent);
            spawnedRows.Add(rowBtn.gameObject);

            TextMeshProUGUI rowText = rowBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (rowText != null)
            {
                string setName = GetSetDisplayName(item.setId);
                rowText.text = $"[{item.rarity}] {setName} — {item.slot} (Lv.{item.level}/{CurioInstance.MaxLevel})";
            }

            CurioInstance capturedItem = item;
            rowBtn.onClick.AddListener(() => SelectBackpackCurio(capturedItem));
        }
    }

    private void RefreshSelectedInspector()
    {
        if (selectedTitleText == null || selectedDetailsText == null) return;

        if (selectedCurio == null)
        {
            selectedTitleText.text = selectedIsEquipped ? $"{inspectedSlot} — Empty" : "No Curio Selected";
            selectedDetailsText.text = "Select an equipped slot on the left or a Curio from your backpack to inspect its stats and set info.";

            if (equipOrUnequipButton != null)
            {
                equipOrUnequipButton.interactable = false;
                if (equipOrUnequipLabel != null) equipOrUnequipLabel.text = "Equip";
            }

            if (upgradeButton != null)
            {
                upgradeButton.interactable = false;
                if (upgradeButtonLabel != null) upgradeButtonLabel.text = "Upgrade";
            }
            return;
        }

        string setName = GetSetDisplayName(selectedCurio.setId);
        CurioSetDatabase.TryGetSetInfo(selectedCurio.setId, out CurioSetDatabase.SetPreset setInfo);

        selectedTitleText.text = $"{setName} ({selectedCurio.slot}) — {selectedCurio.rarity} | Lv.{selectedCurio.level}/{CurioInstance.MaxLevel}";

        var sb = new StringBuilder();
        sb.AppendLine($"<b>Main Stat:</b> {selectedCurio.mainStat}");

        if (selectedCurio.subStats != null && selectedCurio.subStats.Count > 0)
        {
            sb.AppendLine("<b>Substats:</b>");
            for (int i = 0; i < selectedCurio.subStats.Count; i++)
            {
                sb.AppendLine($"  • {selectedCurio.subStats[i]}");
            }
        }

        if (setInfo != null)
        {
            sb.AppendLine();
            sb.AppendLine($"<b>2-Piece:</b> {setInfo.twoPieceBonus}");
            sb.AppendLine($"<b>4-Piece:</b> {setInfo.fourPieceDescription}");
        }

        selectedDetailsText.text = sb.ToString();

        if (equipOrUnequipButton != null)
        {
            equipOrUnequipButton.interactable = true;
            if (equipOrUnequipLabel != null)
            {
                equipOrUnequipLabel.text = selectedIsEquipped ? "Unequip" : "Equip";
            }
        }

        if (upgradeButton != null)
        {
            upgradeButton.interactable = !selectedCurio.IsMaxLevel;
            if (upgradeButtonLabel != null)
            {
                upgradeButtonLabel.text = selectedCurio.IsMaxLevel
                    ? "Max Level"
                    : $"Upgrade (+{Mathf.Max(1, levelsPerUpgrade)} Lv)";
            }
        }
    }

    private void RefreshSetsAndStatsPanel()
    {
        if (targetLoadout == null || targetLoadout.Loadout == null) return;

        CurioEquipmentLoadout loadout = targetLoadout.Loadout;

        if (activeSetsText != null)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<b>Active 2-Piece Sets:</b>");
            if (loadout.ActiveTwoPieceSets.Count == 0)
            {
                sb.AppendLine("  None");
            }
            else
            {
                for (int i = 0; i < loadout.ActiveTwoPieceSets.Count; i++)
                {
                    var set = loadout.ActiveTwoPieceSets[i];
                    sb.AppendLine($"  • {set.displayName}: {set.twoPieceBonus}");
                }
            }

            sb.AppendLine();
            sb.AppendLine("<b>Active 4-Piece Sets:</b>");
            if (loadout.ActiveFourPieceSets.Count == 0)
            {
                sb.AppendLine("  None");
            }
            else
            {
                for (int i = 0; i < loadout.ActiveFourPieceSets.Count; i++)
                {
                    var set = loadout.ActiveFourPieceSets[i];
                    sb.AppendLine($"  • {set.displayName}: {set.fourPieceDescription}");
                }
            }

            activeSetsText.text = sb.ToString();
        }

        if (totalStatsText != null)
        {
            var sb = new StringBuilder();

            if (targetStatsBridge != null)
            {
                sb.AppendLine($"<b>Final Max HP:</b> {targetStatsBridge.GetFinalMaxHp():0.#}");
                sb.AppendLine($"<b>Final ATK:</b> {targetStatsBridge.GetFinalAtk():0.#}");
                sb.AppendLine();
            }

            sb.AppendLine("<b>Curio + Set Stat Totals:</b>");
            if (loadout.TotalStats.Count == 0)
            {
                sb.AppendLine("  No active stats");
            }
            else
            {
                foreach (var kvp in loadout.TotalStats)
                {
                    sb.AppendLine($"  {kvp.Key}: {kvp.Value:+0.##;-0.##;0}");
                }
            }

            totalStatsText.text = sb.ToString();
        }
    }

    private string GetSetDisplayName(string setId)
    {
        if (!string.IsNullOrEmpty(setId) && CurioSetDatabase.TryGetSetInfo(setId, out CurioSetDatabase.SetPreset preset))
        {
            return preset.displayName;
        }
        return string.IsNullOrEmpty(setId) ? "Unknown Set" : setId;
    }
}