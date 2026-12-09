using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NexusTreeUI : MonoBehaviour
{
    public enum NexusBranch
    {
        PioneersTrail,
        TacticalEdge,
        FortifyAndFortitude
    }

    [Serializable]
    public class NexusNodeEntry
    {
        public string nodeId = "NODE_01";
        public string displayName = "Swift Step";
        public NexusBranch branch = NexusBranch.PioneersTrail;
        [TextArea(2, 3)]
        public string description = "Increases sprint and dash responsiveness.";
        public int currentTier = 0;
        public int maxTier = 5;
        public int fragmentCostPerTier = 1;
        public bool isEnabled = true;

        public int InvestedFragments => Mathf.Max(0, currentTier) * Mathf.Max(1, fragmentCostPerTier);
        public bool IsMaxTier => currentTier >= maxTier;
        public bool CanUpgrade(int availableFragments) => !IsMaxTier && availableFragments >= Mathf.Max(1, fragmentCostPerTier);
    }

    [Header("Panel & Header")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI fragmentsText;
    [SerializeField] private Button closeButton;

    [Header("Branch Filter Tabs (Optional)")]
    [SerializeField] private Button allBranchesButton;
    [SerializeField] private Button pioneersTrailButton;
    [SerializeField] private Button tacticalEdgeButton;
    [SerializeField] private Button fortifyFortitudeButton;

    [Header("Node List (Reuses Row Prefab)")]
    [SerializeField] private Transform nodeListContent;
    [SerializeField] private Button nodeRowPrefab;

    [Header("Selected Node Inspector & Actions")]
    [SerializeField] private TextMeshProUGUI selectedTitleText;
    [SerializeField] private TextMeshProUGUI selectedDetailsText;
    [SerializeField] private Button upgradeNodeButton;
    [SerializeField] private TextMeshProUGUI upgradeNodeLabel;
    [SerializeField] private Button toggleNodeStateButton;
    [SerializeField] private TextMeshProUGUI toggleNodeStateLabel;
    [SerializeField] private Button refundAllButton;
    [SerializeField] private TextMeshProUGUI refundAllLabel;

    [Header("Nexus Fragments & Nodes")]
    [SerializeField] private int nexusFragments = 10;
    [SerializeField] private List<NexusNodeEntry> nodes = new List<NexusNodeEntry>();

    private readonly List<GameObject> spawnedRows = new List<GameObject>();
    private NexusNodeEntry selectedNode;
    private NexusBranch? activeBranchFilter = null; // null = All branches

    public int NexusFragments => nexusFragments;
    public IReadOnlyList<NexusNodeEntry> Nodes => nodes;

    public event Action OnNexusChanged;

    private void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;

        if (nodes.Count == 0)
        {
            PopulateDefaultNodes();
        }

        BindButtons();

        if (nodes.Count > 0)
        {
            selectedNode = nodes[0];
        }
    }

    private void OnEnable()
    {
        RefreshAllUI();
    }

    private void BindButtons()
    {
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);

        if (allBranchesButton != null) allBranchesButton.onClick.AddListener(() => SetBranchFilter(null));
        if (pioneersTrailButton != null) pioneersTrailButton.onClick.AddListener(() => SetBranchFilter(NexusBranch.PioneersTrail));
        if (tacticalEdgeButton != null) tacticalEdgeButton.onClick.AddListener(() => SetBranchFilter(NexusBranch.TacticalEdge));
        if (fortifyFortitudeButton != null) fortifyFortitudeButton.onClick.AddListener(() => SetBranchFilter(NexusBranch.FortifyAndFortitude));

        if (upgradeNodeButton != null) upgradeNodeButton.onClick.AddListener(OnUpgradeSelectedNode);
        if (toggleNodeStateButton != null) toggleNodeStateButton.onClick.AddListener(OnToggleSelectedNodeEnabled);
        if (refundAllButton != null) refundAllButton.onClick.AddListener(OnRefundAllFragments);
    }

    private void PopulateDefaultNodes()
    {
        nodes.Clear();

        // ==========================================
        // 1. PIONEER'S TRAIL (General QoL)
        // ==========================================
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "PT_01",
            displayName = "Enduring Vigor",
            branch = NexusBranch.PioneersTrail,
            description = "Increase total Stamina Pool by x/y%.",
            currentTier = 0,
            maxTier = 2,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "PT_02",
            displayName = "Pathfinder's Stride",
            branch = NexusBranch.PioneersTrail,
            description = "Reduce Stamina Consumption when sprinting or climbing by -x/y%.",
            currentTier = 0,
            maxTier = 2,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "PT_03",
            displayName = "Second Wind",
            branch = NexusBranch.PioneersTrail,
            description = "Increase Stamina Recovery Rate by x%.",
            currentTier = 0,
            maxTier = 1,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "PT_04",
            displayName = "Fleeting Footwork",
            branch = NexusBranch.PioneersTrail,
            description = "Increased movement speed out-of-combat by x/y/z%.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "PT_05",
            displayName = "Magnetic Aura",
            branch = NexusBranch.PioneersTrail,
            description = "Expand pickup radius by x/y/z%.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "PT_06",
            displayName = "Bountiful Yield",
            branch = NexusBranch.PioneersTrail,
            description = "Increase currency & natural material yield by x/y/z%.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "PT_07",
            displayName = "Big Time Merchant",
            branch = NexusBranch.PioneersTrail,
            description = "Reduce the cost of crafting, fusing, and transmuting by x/y%.",
            currentTier = 0,
            maxTier = 2,
            fragmentCostPerTier = 2,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "PT_08",
            displayName = "Salvager's Eye",
            branch = NexusBranch.PioneersTrail,
            description = "When crafting, there's a 1/2/3% chance to refund 1 random crafting material when crafting or salvaging Curios.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 2,
            isEnabled = true
        });

        // ==========================================
        // 2. TACTICAL EDGE (Combat QoL)
        // ==========================================
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "TE_01",
            displayName = "Tag Team",
            branch = NexusBranch.TacticalEdge,
            description = "Reduced character swap cooldown by 10/20%.",
            currentTier = 0,
            maxTier = 2,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "TE_02",
            displayName = "Tether from Aether",
            branch = NexusBranch.TacticalEdge,
            description = "Increase natural energy regeneration by 5%.",
            currentTier = 0,
            maxTier = 1,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "TE_03",
            displayName = "Iron Will",
            branch = NexusBranch.TacticalEdge,
            description = "Reduce stun/CC effects taken by 10/20/30%.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "TE_04",
            displayName = "Overflow Resonance",
            branch = NexusBranch.TacticalEdge,
            description = "When an active character casts an ultimate with excess energy, refund x/y/z% of the consumed energy.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 2,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "TE_05",
            displayName = "Master Reflexes",
            branch = NexusBranch.TacticalEdge,
            description = "Increase the Invulnerability window when dashing by 0.1 seconds.",
            currentTier = 0,
            maxTier = 1,
            fragmentCostPerTier = 2,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "TE_06",
            displayName = "Kinetic Catch",
            branch = NexusBranch.TacticalEdge,
            description = "Executing a Perfect Dodge restores a small amount of Stamina by x/y/z% (5s cooldown).",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "TE_07",
            displayName = "Grand Entry",
            branch = NexusBranch.TacticalEdge,
            description = "Swapping to a new character will grant them Interruption RES for 0.5/1/1.5 seconds.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 1,
            isEnabled = true
        });

        // ==========================================
        // 3. FORTIFY & FORTITUDE (Team Fluidity & QoL)
        // ==========================================
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "FF_01",
            displayName = "Vitality",
            branch = NexusBranch.FortifyAndFortitude,
            description = "Grants +3/4/5% Max HP to all party members.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "FF_02",
            displayName = "Bulwark",
            branch = NexusBranch.FortifyAndFortitude,
            description = "Grants +3/4/5% DEF to all party members.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "FF_03",
            displayName = "Shield Gate",
            branch = NexusBranch.FortifyAndFortitude,
            description = "When an active party member's shields completely deplete, they become invulnerable for 0.5/1/2 seconds.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 2,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "FF_04",
            displayName = "Catalytic Spark",
            branch = NexusBranch.FortifyAndFortitude,
            description = "Increase base Reaction DMG by +1/2/3%.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "FF_05",
            displayName = "Field Medic",
            branch = NexusBranch.FortifyAndFortitude,
            description = "After being out-of-combat for 5 seconds, slowly restore 1% HP per second up to 50% max HP for the whole team.",
            currentTier = 0,
            maxTier = 1,
            fragmentCostPerTier = 2,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "FF_06",
            displayName = "Perceptive Mind",
            branch = NexusBranch.FortifyAndFortitude,
            description = "Decrease environmental DMG taken by -x/y%.",
            currentTier = 0,
            maxTier = 2,
            fragmentCostPerTier = 1,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "FF_07",
            displayName = "Berserker's Rage",
            branch = NexusBranch.FortifyAndFortitude,
            description = "When a character's HP falls below 50% of their Max HP, they deal +x/y/z% increased DMG.",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 2,
            isEnabled = true
        });
        nodes.Add(new NexusNodeEntry
        {
            nodeId = "FF_08",
            displayName = "Last Stand",
            branch = NexusBranch.FortifyAndFortitude,
            description = "When a character takes a fatal hit, they drop to 1 HP and become invulnerable for 1/1.5/2 seconds, deal +x/y/z% more DMG and gain +x/y/z% DEF for x/y/z seconds (300 second cooldown).",
            currentTier = 0,
            maxTier = 3,
            fragmentCostPerTier = 3,
            isEnabled = true
        });
    }

    public void AddNexusFragments(int amount)
    {
        if (amount <= 0) return;
        nexusFragments += amount;
        RefreshAllUI();
        OnNexusChanged?.Invoke();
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

    public void SetBranchFilter(NexusBranch? branch)
    {
        activeBranchFilter = branch;
        RefreshNodeList();
    }

    private void SelectNode(NexusNodeEntry node)
    {
        selectedNode = node;
        RefreshSelectedInspector();
    }

    private void OnUpgradeSelectedNode()
    {
        if (selectedNode == null) return;

        int cost = Mathf.Max(1, selectedNode.fragmentCostPerTier);
        if (!selectedNode.CanUpgrade(nexusFragments)) return;

        nexusFragments -= cost;
        selectedNode.currentTier++;
        selectedNode.isEnabled = true;

        RefreshAllUI();
        OnNexusChanged?.Invoke();
    }

    private void OnToggleSelectedNodeEnabled()
    {
        if (selectedNode == null || selectedNode.currentTier <= 0) return;

        selectedNode.isEnabled = !selectedNode.isEnabled;
        RefreshAllUI();
        OnNexusChanged?.Invoke();
    }

    private void OnRefundAllFragments()
    {
        int totalRefund = 0;

        for (int i = 0; i < nodes.Count; i++)
        {
            NexusNodeEntry node = nodes[i];
            if (node == null) continue;

            totalRefund += node.InvestedFragments;
            node.currentTier = 0;
            node.isEnabled = true;
        }

        if (totalRefund > 0)
        {
            nexusFragments += totalRefund;
            RefreshAllUI();
            OnNexusChanged?.Invoke();
        }
        else
        {
            RefreshSelectedInspector();
        }
    }

    public void RefreshAllUI()
    {
        RefreshFragmentsHeader();
        RefreshNodeList();
        RefreshSelectedInspector();
    }

    private void RefreshFragmentsHeader()
    {
        if (fragmentsText != null)
        {
            fragmentsText.text = $"Nexus Fragments: <b>{nexusFragments}</b>";
        }
    }

    private void RefreshNodeList()
    {
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null) Destroy(spawnedRows[i]);
        }
        spawnedRows.Clear();

        if (nodeListContent == null || nodeRowPrefab == null) return;

        for (int i = 0; i < nodes.Count; i++)
        {
            NexusNodeEntry node = nodes[i];
            if (node == null) continue;

            if (activeBranchFilter.HasValue && node.branch != activeBranchFilter.Value)
            {
                continue;
            }

            Button rowBtn = Instantiate(nodeRowPrefab, nodeListContent);
            spawnedRows.Add(rowBtn.gameObject);

            TextMeshProUGUI rowLabel = rowBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (rowLabel != null)
            {
                string statusTag = node.currentTier > 0
                    ? (node.isEnabled ? "<color=#7CFF9B>[ON]</color>" : "<color=#FFB347>[OFF]</color>")
                    : "<color=#9AA0A6>[Locked]</color>";

                rowLabel.text = $"{GetBranchShortLabel(node.branch)} | {node.displayName} — Tier {node.currentTier}/{node.maxTier} {statusTag}";
            }

            NexusNodeEntry captured = node;
            rowBtn.onClick.AddListener(() => SelectNode(captured));
        }
    }

    private void RefreshSelectedInspector()
    {
        if (selectedTitleText == null || selectedDetailsText == null) return;

        if (selectedNode == null)
        {
            selectedTitleText.text = "No Node Selected";
            selectedDetailsText.text = "Select a Nexus node from the list to inspect its branch, tier, and effect.";
        }
        else
        {
            int cost = Mathf.Max(1, selectedNode.fragmentCostPerTier);
            string stateText = selectedNode.currentTier <= 0
                ? "Unallocated"
                : (selectedNode.isEnabled ? "Active (ON)" : "Disabled (OFF)");

            selectedTitleText.text = $"{selectedNode.displayName} — Tier {selectedNode.currentTier}/{selectedNode.maxTier}";

            var sb = new StringBuilder();
            sb.AppendLine($"<b>Branch:</b> {GetBranchDisplayName(selectedNode.branch)}");
            sb.AppendLine($"<b>Status:</b> {stateText}");
            sb.AppendLine($"<b>Upgrade Cost:</b> {(selectedNode.IsMaxTier ? "MAX" : $"{cost} Fragment(s)")}");
            sb.AppendLine($"<b>Invested:</b> {selectedNode.InvestedFragments} Fragment(s)");
            sb.AppendLine();
            sb.AppendLine(selectedNode.description);
            selectedDetailsText.text = sb.ToString();
        }

        if (upgradeNodeButton != null)
        {
            bool canUpgrade = selectedNode != null && selectedNode.CanUpgrade(nexusFragments);
            upgradeNodeButton.interactable = canUpgrade;

            if (upgradeNodeLabel != null)
            {
                if (selectedNode == null) upgradeNodeLabel.text = "Upgrade";
                else if (selectedNode.IsMaxTier) upgradeNodeLabel.text = "Max Tier";
                else upgradeNodeLabel.text = $"Upgrade ({Mathf.Max(1, selectedNode.fragmentCostPerTier)} Frag)";
            }
        }

        if (toggleNodeStateButton != null)
        {
            bool canToggle = selectedNode != null && selectedNode.currentTier > 0;
            toggleNodeStateButton.interactable = canToggle;

            if (toggleNodeStateLabel != null)
            {
                if (selectedNode == null || selectedNode.currentTier <= 0) toggleNodeStateLabel.text = "Toggle ON/OFF";
                else toggleNodeStateLabel.text = selectedNode.isEnabled ? "Turn OFF" : "Turn ON";
            }
        }

        if (refundAllButton != null)
        {
            int totalInvested = GetTotalInvestedFragments();
            refundAllButton.interactable = totalInvested > 0;

            if (refundAllLabel != null)
            {
                refundAllLabel.text = totalInvested > 0 ? $"Refund All (+{totalInvested})" : "Refund All";
            }
        }
    }

    public int GetTotalInvestedFragments()
    {
        int total = 0;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i] != null) total += nodes[i].InvestedFragments;
        }
        return total;
    }

    private string GetBranchDisplayName(NexusBranch branch)
    {
        switch (branch)
        {
            case NexusBranch.PioneersTrail: return "Pioneer's Trail";
            case NexusBranch.TacticalEdge: return "Tactical Edge";
            case NexusBranch.FortifyAndFortitude: return "Fortify & Fortitude";
            default: return branch.ToString();
        }
    }

    private string GetBranchShortLabel(NexusBranch branch)
    {
        switch (branch)
        {
            case NexusBranch.PioneersTrail: return "[Pioneer]";
            case NexusBranch.TacticalEdge: return "[Tactical]";
            case NexusBranch.FortifyAndFortitude: return "[Fortify]";
            default: return "[Nexus]";
        }
    }
}