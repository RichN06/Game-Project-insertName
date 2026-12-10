using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

//GameOverScreen.cs
//one screen for both win and loss (the demo video has to show both)
//listens for UIEvents.RaiseGameOver(true / false), does a short slow-mo so the last hit reads on video,
//then freezes the game and shows the panel. hook buttons to Retry and ToMainMenu
public class GameOverScreen : UIScreen
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private TMP_Text timeText;          //"Clear time: 03:42"
    [SerializeField] private GameObject rewardsPanel;    //only shown on a win (trinkets and charms)

    [Header("Win")]
    [SerializeField] private string winTitle = "ARENA CLEARED";
    [SerializeField] private string winSubtitle = "Trinkets and charms acquired";
    [SerializeField] private Color winColor = new Color(1f, 0.82f, 0.35f);

    [Header("Lose")]
    [SerializeField] private string loseTitle = "DEFEATED";
    [SerializeField] private string loseSubtitle = "Rebuild your team and try again";
    [SerializeField] private Color loseColor = new Color(1f, 0.3f, 0.35f);

    [Header("Flow")]
    [SerializeField] private float slowMoScale = 0.3f;
    [SerializeField] private float slowMoSeconds = 1.2f;    //real seconds, not game seconds
    [SerializeField] private string mainMenuScene = "MainMenu";

    
    private bool triggered = false;

    private void OnEnable() => UIEvents.OnGameOver += HandleGameOver;
    private void OnDisable() => UIEvents.OnGameOver -= HandleGameOver;

   

    public void TriggerLossImmediate()
    {
        if (triggered) return;
        triggered = true;

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (titleText != null)
        {
            titleText.text = loseTitle;
            titleText.color = loseColor;
        }
        if (subtitleText != null) subtitleText.text = loseSubtitle;
        if (rewardsPanel != null) rewardsPanel.SetActive(false);

        if (timeText != null)
        {
            float t = Time.timeSinceLevelLoad;
            int minutes = Mathf.FloorToInt(t / 60f);
            int seconds = Mathf.FloorToInt(t % 60f);
            timeText.text = $"Time survived: {minutes:00}:{seconds:00}";
        }

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Show();
    }
    
    public void TriggerWin()
    {
        if (triggered) return;

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        HandleGameOver(true);
    }

    private void HandleGameOver(bool playerWon)
    {
        if (triggered) return;      //only the first game over counts
        triggered = true;
        StartCoroutine(ShowRoutine(playerWon));
    }

    private IEnumerator ShowRoutine(bool playerWon)
    {
        Time.timeScale = slowMoScale;
        yield return new WaitForSecondsRealtime(slowMoSeconds);    //Realtime ignores timeScale
        Time.timeScale = 0f;

        if (titleText != null)
        {
            titleText.text = playerWon ? winTitle : loseTitle;
            titleText.color = playerWon ? winColor : loseColor;
        }
        if (subtitleText != null) subtitleText.text = playerWon ? winSubtitle : loseSubtitle;
        if (rewardsPanel != null) rewardsPanel.SetActive(playerWon);

        if (timeText != null)
        {
            float t = Time.timeSinceLevelLoad;
            int minutes = Mathf.FloorToInt(t / 60f);
            int seconds = Mathf.FloorToInt(t % 60f);
            timeText.text = $"{(playerWon ? "Clear time" : "Time survived")}: {minutes:00}:{seconds:00}";
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Show();
    }

    //---------- button hooks ----------

    public void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }
}
