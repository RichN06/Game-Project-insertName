using UnityEngine;
using TMPro;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class WaveStarter : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public WaveManager waveManager;
    public ProgressionMenuToggle progressionMenuToggle; // [ADDED]
    public TMP_Text interactionText;

    [Header("Interaction Settings")]
    public float interactionDistance = 3f;

    private void Start()
    {
        if (progressionMenuToggle == null) // [ADDED]
        {
            progressionMenuToggle = FindFirstObjectByType<ProgressionMenuToggle>(); // [ADDED]
        }

        if (interactionText != null) // [UPDATED]
        {
            interactionText.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (progressionMenuToggle != null && progressionMenuToggle.IsAnyMenuOpen()) // [ADDED]
        {
            if (interactionText != null) // [ADDED]
            {
                interactionText.gameObject.SetActive(false); // [ADDED]
            }
            return; // [ADDED]
        }

        if (player == null || waveManager == null) // [ADDED]
        {
            return; // [ADDED]
        }

        // Calculate distance between player and Wave Starter
        float distance = Vector3.Distance(
            player.position,
            transform.position
        );

        if (distance <= interactionDistance)
        {
            if (interactionText != null) // [UPDATED]
            {
                interactionText.gameObject.SetActive(true);
                interactionText.text = "Press F to start wave";
            }

            if (InteractPressed())
            {
                if (interactionText != null) // [UPDATED]
                {
                    interactionText.gameObject.SetActive(false);
                }

                waveManager.StartWave();
            }
        }
        else if (interactionText != null) // [UPDATED]
        {
            interactionText.gameObject.SetActive(false);
        }
    }

    private bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null &&
               Keyboard.current.fKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F);
#endif
    }

    private void OnDisable()
    {
        if (interactionText != null)
        {
            interactionText.gameObject.SetActive(false);
        }
    }
}