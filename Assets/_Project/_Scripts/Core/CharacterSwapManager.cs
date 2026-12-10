using UnityEngine;
using Unity.Cinemachine;

public class CharacterSwapManager : MonoBehaviour
{
    [Header("Team Setup Grid")]
    [SerializeField] private GameObject[] teamCharacters;
    [SerializeField] private int startingCharacterIndex = 0;

    [Header("Party Permadeath Guard")] // [ADDED]
    [SerializeField] private PartyHealthManager partyHealthManager; // [ADDED]

    [Header("Camera Target Synchronization")]
    [SerializeField] private CinemachineCamera freeLookCamera;
    // added: optional explicit CameraTarget on PlayerRoot so camera tracking doesn't jump between character models
    [SerializeField] private Transform cameraTarget;

    private int activeIndex;
    public int ActiveIndex => activeIndex; // [ADDED]
    private PlayerInputBridge inputBridge;
    // added: reference to PhysicsMotor on PlayerRoot so the active model's Animator stays in sync after swaps
    private PhysicsMotor physicsMotor;

    void Start()
    {
        if (partyHealthManager == null) // [ADDED]
        {
            partyHealthManager = FindFirstObjectByType<PartyHealthManager>(); // [ADDED]
        }

        // added: safely guard against an empty or unassigned teamCharacters array
        if (teamCharacters == null || teamCharacters.Length == 0)
        {
            Debug.LogWarning("CharacterSwapManager: teamCharacters is empty or unassigned.");
            return;
        }

        // fixed: clamp startingCharacterIndex within valid array bounds
        activeIndex = Mathf.Clamp(startingCharacterIndex, 0, teamCharacters.Length - 1);

        // Initalize team visibility grids (turn everyone off except the designated starter)
        for (int i = 0; i < teamCharacters.Length; i++)
        {
            if (teamCharacters[i] != null)
            {
                teamCharacters[i].SetActive(i == activeIndex);
            }
        }

        // fixed: get PlayerInputBridge from PlayerRoot (this object), not from the child character model
        inputBridge = GetComponent<PlayerInputBridge>();
        if (inputBridge != null)
        {
            inputBridge.OnSwapCharacterTriggered += SwapToCharacter;
        }

        // added: cache PhysicsMotor on PlayerRoot and sync Animator for the starting character
        physicsMotor = GetComponent<PhysicsMotor>();
        if (physicsMotor != null)
        {
            physicsMotor.RefreshAnimator();
        }

        UpdateCameraTargets();
    }

    private void OnDisable()
    {
        // Unsub safely to secure clear garbage collection lanes
        if (inputBridge != null)
        {
            inputBridge.OnSwapCharacterTriggered -= SwapToCharacter;
        }
    }

    public void ForceSwapToAliveMember(int targetIndex) // [ADDED]
    {
        ExecuteSwap(targetIndex, allowSameIndex: false); // [ADDED]
    }

    private void SwapToCharacter(int targetIndex)
    {
        // Validate array sizes and ensure players aren't trying to swap to the person they already are
        if (teamCharacters == null || teamCharacters.Length == 0) return;
        if (targetIndex < 0 || targetIndex >= teamCharacters.Length) return;
        if (targetIndex == activeIndex || teamCharacters[targetIndex] == null) return;

        if (partyHealthManager != null && !partyHealthManager.CanSwitchToMember(targetIndex)) // [ADDED]
        {
            Debug.Log($"Cannot swap to party slot {targetIndex}: member is down for the rest of the run."); // [ADDED]
            return; // [ADDED]
        }

        ExecuteSwap(targetIndex, allowSameIndex: false); // [UPDATED]
    }

    private void ExecuteSwap(int targetIndex, bool allowSameIndex) // [ADDED]
    {
        if (teamCharacters == null || teamCharacters.Length == 0) return;
        if (targetIndex < 0 || targetIndex >= teamCharacters.Length) return;
        if ((!allowSameIndex && targetIndex == activeIndex) || teamCharacters[targetIndex] == null) return;

        Debug.Log($"Swapping from Character Index {activeIndex} to {targetIndex}!");

        GameObject currentCharacter = teamCharacters[activeIndex];
        GameObject targetCharacter = teamCharacters[targetIndex];

        // 1. Capture spatial position parameters from the old character model
        Vector3 position = currentCharacter != null ? currentCharacter.transform.localPosition : Vector3.zero;
        Quaternion rotation = currentCharacter != null ? currentCharacter.transform.localRotation : Quaternion.identity;

        // 2. Fetch tracking velocity calculations from old Rigidbody to hand off inertia parameters
        Rigidbody currentRb = GetComponent<Rigidbody>();
        Vector3 inheritedVelocity = currentRb != null ? currentRb.linearVelocity : Vector3.zero;

        // 3. Clean up subscription tracking links on old models
        if (inputBridge != null) inputBridge.OnSwapCharacterTriggered -= SwapToCharacter;

        // 4. Perform the mechanical GameObject flip swap states
        if (currentCharacter != null) currentCharacter.SetActive(false);

        targetCharacter.transform.localPosition = position;
        targetCharacter.transform.localRotation = rotation;
        targetCharacter.SetActive(true);

        // 5. Re-inject momentum physics parameters onto the incoming player character
        Rigidbody targetRb = GetComponent<Rigidbody>();
        if (targetRb != null)
        {
            targetRb.linearVelocity = inheritedVelocity;
        }

        // 6. Bind listener tracks onto the fresh active player character bridge instances
        inputBridge = GetComponent<PlayerInputBridge>();
        if (inputBridge != null)
        {
            inputBridge.OnSwapCharacterTriggered += SwapToCharacter;
        }

        // added: refresh PhysicsMotor's Animator reference for the newly enabled character rig
        if (physicsMotor == null) physicsMotor = GetComponent<PhysicsMotor>();
        if (physicsMotor != null)
        {
            physicsMotor.RefreshAnimator();
        }

        // 7. Track the active layout position indexing and point camera system profiles over
        activeIndex = targetIndex;
        UpdateCameraTargets();
    }

    private void UpdateCameraTargets()
    {
        if (freeLookCamera != null)
        {
            // added: prefer cameraTarget on PlayerRoot if assigned, otherwise fall back to active character
            if (cameraTarget != null)
            {
                freeLookCamera.Target.TrackingTarget = cameraTarget;
            }
            else if (teamCharacters != null && activeIndex >= 0 && activeIndex < teamCharacters.Length && teamCharacters[activeIndex] != null)
            {
                // Point the Cinemachine 3 target profiles toward our new entity transform references
                freeLookCamera.Target.TrackingTarget = teamCharacters[activeIndex].transform;
            }
        }
    }
}