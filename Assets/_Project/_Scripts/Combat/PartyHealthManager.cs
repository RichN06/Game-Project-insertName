using System;
using UnityEngine;

public class PartyHealthManager : MonoBehaviour
{
    public const int PartySize = 4;

    [Header("References")]
    [SerializeField] private ProgressionMenuToggle progressionMenuToggle;
    [SerializeField] private CharacterSwapManager characterSwapManager; // [ADDED]

    [Header("Party Member Names (Optional)")]
    [SerializeField] private string[] memberNames = new string[PartySize]
    {
        "Member 1",
        "Member 2",
        "Member 3",
        "Member 4"
    };

    private readonly bool[] deadMembers = new bool[PartySize];
    private bool gameOverTriggered = false;

    public event Action<int> OnMemberDied;
    public event Action OnAllMembersDead;

    public bool IsGameOverTriggered => gameOverTriggered; // [ADDED]

    private void Awake()
    {
        if (progressionMenuToggle == null)
        {
            progressionMenuToggle = FindFirstObjectByType<ProgressionMenuToggle>();
        }

        if (characterSwapManager == null) // [ADDED]
        {
            characterSwapManager = FindFirstObjectByType<CharacterSwapManager>(); // [ADDED]
        }
    }

    public bool IsValidIndex(int index)
    {
        return index >= 0 && index < PartySize;
    }

    public bool IsMemberDead(int index)
    {
        if (!IsValidIndex(index)) return true;
        return deadMembers[index];
    }

    public bool CanSwitchToMember(int index)
    {
        return IsValidIndex(index) && !deadMembers[index] && !gameOverTriggered;
    }

    public int GetAliveCount()
    {
        int alive = 0;
        for (int i = 0; i < PartySize; i++)
        {
            if (!deadMembers[i]) alive++;
        }
        return alive;
    }

    public int FindNextAliveMember(int startIndex)
    {
        for (int offset = 1; offset <= PartySize; offset++)
        {
            int candidate = (startIndex + offset) % PartySize;
            if (!deadMembers[candidate])
            {
                return candidate;
            }
        }
        return -1;
    }

    /// <summary>
    /// Marks a party member as dead for the rest of the run.
    /// Auto-swaps if the active member died, or shows Game Over when all 4 are dead.
    /// </summary>
    public void KillMember(int index) // [UPDATED]
    {
        if (!IsValidIndex(index) || deadMembers[index]) return;

        deadMembers[index] = true;
        string label = (memberNames != null && index < memberNames.Length && !string.IsNullOrWhiteSpace(memberNames[index]))
            ? memberNames[index]
            : $"Slot {index + 1}";

        Debug.Log($"[PartyHealthManager] {label} is down for the rest of the run. Alive remaining: {GetAliveCount()}/{PartySize}");
        OnMemberDied?.Invoke(index);

        if (GetAliveCount() <= 0) // [UPDATED]
        {
            if (!gameOverTriggered)
            {
                gameOverTriggered = true;
                Debug.Log("[PartyHealthManager] All 4 party members are dead -> Showing Game Over.");
                OnAllMembersDead?.Invoke();

                if (progressionMenuToggle == null)
                {
                    progressionMenuToggle = FindFirstObjectByType<ProgressionMenuToggle>();
                }

                if (progressionMenuToggle != null)
                {
                    progressionMenuToggle.ShowGameOver();
                }
                else
                {
                    Debug.LogWarning("[PartyHealthManager] ProgressionMenuToggle reference is missing!");
                }
            }
            return; // [ADDED]
        }

        if (characterSwapManager == null) // [ADDED]
        {
            characterSwapManager = FindFirstObjectByType<CharacterSwapManager>(); // [ADDED]
        }

        if (characterSwapManager != null && characterSwapManager.ActiveIndex == index) // [ADDED]
        {
            int nextAlive = FindNextAliveMember(index); // [ADDED]
            if (nextAlive >= 0) // [ADDED]
            {
                characterSwapManager.ForceSwapToAliveMember(nextAlive); // [ADDED]
            }
        }
    }

    public void ResetRunPartyState()
    {
        for (int i = 0; i < PartySize; i++)
        {
            deadMembers[i] = false;
        }
        gameOverTriggered = false;
    }
}