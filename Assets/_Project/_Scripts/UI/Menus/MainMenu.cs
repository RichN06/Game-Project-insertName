using UnityEngine;
using UnityEngine.SceneManagement;

//MainMenu.cs
//title screen buttons: Play, Keybinds, Quit
//both scenes need to be in File > Build Profiles > Scene List or LoadScene can't find them
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string arenaScene = "SampleScene";
    [SerializeField] private UIScreen keybindsPanel;

    private void Start()
    {
        //coming back from a game over leaves time frozen and the cursor locked, so reset both
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Play() => SceneManager.LoadScene(arenaScene);

    public void OpenKeybinds()
    {
        if (keybindsPanel != null) keybindsPanel.Show();
    }

    public void CloseKeybinds()
    {
        if (keybindsPanel != null) keybindsPanel.Hide();
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
