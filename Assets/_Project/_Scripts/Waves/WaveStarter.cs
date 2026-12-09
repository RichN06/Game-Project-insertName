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
    public TMP_Text interactionText;

    [Header("Interaction Settings")]
    public float interactionDistance = 3f;

    private void Start()
    {
        interactionText.gameObject.SetActive(false);
    }

    private void Update()
    {
        // Calculate distance between player and Wave Starter
        float distance = Vector3.Distance(
            player.position,
            transform.position
        );

        if (distance <= interactionDistance)
        {
            interactionText.gameObject.SetActive(true);

            interactionText.text = "Press F to start wave";

            if (InteractPressed())
            {
                interactionText.gameObject.SetActive(false);

                waveManager.StartWave();
            }
        }
        else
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