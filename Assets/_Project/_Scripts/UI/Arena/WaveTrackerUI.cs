using TMPro;
using UnityEngine;

//WaveTrackerUI.cs
//top-left objective tracker: "WAVE 2 / 4" and "Enemies remaining: 7"
//plus a big center banner when a wave starts or the boss shows up
//arena code calls UIEvents.RaiseWaveStarted / RaiseEnemiesRemainingChanged / RaiseBossSpawned
public class WaveTrackerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text remainingText;

    [Header("Center banner")]
    [SerializeField] private CanvasGroup banner;
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private float bannerHoldSeconds = 1.5f;
    [SerializeField] private float bannerFadeSpeed = 2.5f;
    [SerializeField] private string finalWaveText = "FINAL WAVE";
    [SerializeField] private string bossText = "BOSS INCOMING";

    private float bannerTimer = 0f;

    private void OnEnable()
    {
        UIEvents.OnWaveStarted += HandleWave;
        UIEvents.OnEnemiesRemainingChanged += HandleRemaining;
        UIEvents.OnBossSpawned += HandleBoss;
    }

    private void OnDisable()
    {
        UIEvents.OnWaveStarted -= HandleWave;
        UIEvents.OnEnemiesRemainingChanged -= HandleRemaining;
        UIEvents.OnBossSpawned -= HandleBoss;
    }

    private void Start()
    {
        if (waveText != null) waveText.text = "";
        if (remainingText != null) remainingText.text = "";
        if (banner != null) banner.alpha = 0f;
    }

    private void Update()
    {
        if (banner == null || banner.alpha <= 0f) return;

        //hold the banner fully visible, then fade it out
        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.unscaledDeltaTime;
            return;
        }
        banner.alpha = Mathf.MoveTowards(banner.alpha, 0f, bannerFadeSpeed * Time.unscaledDeltaTime);
    }

    //---------- handlers ----------

    private void HandleWave(int wave, int totalWaves)
    {
        if (waveText != null) waveText.text = $"WAVE {wave} / {totalWaves}";
        ShowBanner(wave == totalWaves ? finalWaveText : $"WAVE {wave}");
    }

    private void HandleRemaining(int count)
    {
        if (remainingText != null) remainingText.text = $"Enemies remaining: {count}";
    }

    private void HandleBoss(string displayName, Transform boss)
    {
        if (waveText != null) waveText.text = "BOSS";
        if (remainingText != null) remainingText.text = $"Defeat {displayName}";
        ShowBanner(bossText);
    }

    private void ShowBanner(string text)
    {
        if (banner == null) return;
        if (bannerText != null) bannerText.text = text;
        banner.alpha = 1f;
        bannerTimer = bannerHoldSeconds;
    }
}
