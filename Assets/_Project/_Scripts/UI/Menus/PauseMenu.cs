using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

//PauseMenu.cs
//Esc pauses and resumes; hook the buttons' OnClick to Resume, Restart, OpenKeybinds, QuitToMenu, QuitGame
//uses the new Input System directly (Keyboard.current) since the project has the old Input class turned off
public class PauseMenu : UIScreen
{
    [SerializeField] private string mainMenuScene = "MainMenu";
    [SerializeField] private UIScreen keybindsPanel;    //optional panel opened from the pause menu

    //other scripts can check this, e.g. to ignore attack input while paused
    public static bool IsPaused { get; private set; }

    private float timeScaleBeforePause = 1f;
    private bool locked = false;    //can't pause on top of the game over screen

    private void OnEnable() => UIEvents.OnGameOver += HandleGameOver;
    private void OnDisable() => UIEvents.OnGameOver -= HandleGameOver;

    protected override void Awake()
    {
        base.Awake();
        IsPaused = false;
    }

    protected override void Update()
    {
        base.Update();     //keeps UIScreen's fade running
        if (locked) return;

        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

        //Esc backs out of keybinds first, then unpauses
        if (keybindsPanel != null && keybindsPanel.IsVisible) keybindsPanel.Hide();
        else if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        IsPaused = true;
        //remember the speed so pausing during Foresight slow-mo goes back to slow-mo
        timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Show();
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = timeScaleBeforePause;
        //same cursor lock PlayerInputBridge sets at the start of the game
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (keybindsPanel != null) keybindsPanel.Hide();
        Hide();
    }

    public void OpenKeybinds()
    {
        if (keybindsPanel != null) keybindsPanel.Show();
    }

    public void Restart()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitToMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void HandleGameOver(bool playerWon)
    {
        locked = true;
        if (IsPaused) Hide();
        IsPaused = false;
    }
}
