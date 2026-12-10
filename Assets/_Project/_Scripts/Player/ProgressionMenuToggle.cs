using UnityEngine;
using UnityEngine.InputSystem;

public class ProgressionMenuToggle : MonoBehaviour
{
    [Header("Gameplay HUD")]
    [SerializeField] private GameObject hudPanel;

    [Header("Progression Panels")]
    [SerializeField] private CurioBackpackUI curioUI;
    [SerializeField] private GameObject curiosPanel;
    [SerializeField] private GameObject nexusTreePanel;

    [Header("Game Over")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameOverScreen gameOverScreen; // [ADDED] Assign GameOverScreen component (or auto-fetch below)

    [Header("Hotkeys")]
    [SerializeField] private Key curioKey = Key.C;
    [SerializeField] private Key nexusKey = Key.N;

    private bool lastAnyMenuOpenState;

    private void Start()
    {
        SetCuriosOpen(false);
        SetNexusOpen(false);
        SetGameOverOpen(false);
        RefreshState(force: true);
    }

    private void Update()
    {
        RefreshState(force: false);

        if (Keyboard.current == null || IsGameOverOpen()) return;

        if (Keyboard.current[curioKey].wasPressedThisFrame)
        {
            ToggleCurios();
        }
        else if (Keyboard.current[nexusKey].wasPressedThisFrame)
        {
            ToggleNexus();
        }
    }

    public void ToggleCurios()
    {
        if (IsGameOverOpen()) return;

        bool nextState = curiosPanel != null && !curiosPanel.activeSelf;
        if (nextState) SetNexusOpen(false);
        SetCuriosOpen(nextState);
        RefreshState(force: true);
    }

    public void ToggleNexus()
    {
        if (IsGameOverOpen()) return;

        bool nextState = nexusTreePanel != null && !nexusTreePanel.activeSelf;
        if (nextState) SetCuriosOpen(false);
        SetNexusOpen(nextState);
        RefreshState(force: true);
    }

    public void CloseProgressionMenus()
    {
        SetCuriosOpen(false);
        SetNexusOpen(false);
        RefreshState(force: true);
    }

    public void ShowGameOver()
    {
        SetCuriosOpen(false);
        SetNexusOpen(false);
        SetGameOverOpen(true);

        if (gameOverScreen == null && gameOverPanel != null) // [ADDED]
        {
            gameOverScreen = gameOverPanel.GetComponent<GameOverScreen>(); // [ADDED]
        }

        if (gameOverScreen != null)
        {
            gameOverScreen.TriggerLossImmediate();
        }

        RefreshState(force: true);
    }
    
    public void ShowVictory()
    {
        SetCuriosOpen(false);
        SetNexusOpen(false);
        SetGameOverOpen(true);

        if (gameOverScreen == null && gameOverPanel != null)
        {
            gameOverScreen = gameOverPanel.GetComponent<GameOverScreen>();
        }

        if (gameOverScreen != null)
        {
            gameOverScreen.TriggerWin();
        }

        RefreshState(force: true);
    }

    public void HideGameOver()
    {
        SetGameOverOpen(false);
        RefreshState(force: true);
    }

    private void SetCuriosOpen(bool open)
    {
        if (open)
        {
            if (curioUI != null) curioUI.OpenPanel();
            else if (curiosPanel != null) curiosPanel.SetActive(true);
        }
        else
        {
            if (curioUI != null) curioUI.ClosePanel();
            else if (curiosPanel != null) curiosPanel.SetActive(false);
        }
    }

    private void SetNexusOpen(bool open)
    {
        if (nexusTreePanel != null)
        {
            nexusTreePanel.SetActive(open);
        }
    }

    private void SetGameOverOpen(bool open)
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(open);
        }
    }

    private bool IsProgressionMenuOpen()
    {
        bool curiosOpen = curiosPanel != null && curiosPanel.activeSelf;
        bool nexusOpen = nexusTreePanel != null && nexusTreePanel.activeSelf;
        return curiosOpen || nexusOpen;
    }

    private bool IsGameOverOpen()
    {
        return gameOverPanel != null && gameOverPanel.activeSelf;
    }

    public bool IsAnyMenuOpen()
    {
        return IsProgressionMenuOpen() || IsGameOverOpen();
    }

    private void RefreshState(bool force)
    {
        bool anyMenuOpen = IsAnyMenuOpen();

        if (!force && anyMenuOpen == lastAnyMenuOpenState) return;
        lastAnyMenuOpenState = anyMenuOpen;

        if (hudPanel != null)
        {
            foreach (Transform child in hudPanel.transform)
            {
                // Do not disable menu objects
                if (child.gameObject == gameOverPanel ||
                    child.gameObject == curiosPanel ||
                    child.gameObject == nexusTreePanel ||
                    child.GetComponent<PauseMenu>() != null)
                {
                    continue;
                }

                // Hide gameplay UI when a menu is open
                child.gameObject.SetActive(!anyMenuOpen);
            }
        }

        Cursor.lockState = anyMenuOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = anyMenuOpen;
    }
}