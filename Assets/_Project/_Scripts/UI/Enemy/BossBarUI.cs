using TMPro;
using UnityEngine;
using UnityEngine.UI;

//BossBarUI.cs
//big boss bar at the top-center of the screen (Screen Space canvas, not on the boss)
//fades in when gameplay calls UIEvents.RaiseBossSpawned("Name", boss.transform)
//reads HP straight from the boss's HealthSystem and fades out when it dies
public class BossBarUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private UIBar healthBar;
    [SerializeField] private UIBar stunBar;
    [SerializeField] private GameObject stunnedLabel;
    [SerializeField] private Image tellFlash;

    [Header("Colors")]
    [SerializeField] private Color stunBuildColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color stunnedColor = new Color(1f, 0.5f, 0.1f);
    [SerializeField] private Color yellowTell = new Color(1f, 0.82f, 0.25f);
    [SerializeField] private Color redTell = new Color(1f, 0.18f, 0.3f);
    [SerializeField] private Color blueTell = new Color(0.25f, 0.65f, 1f);

    [Header("Timing")]
    [SerializeField] private float fadeSpeed = 3f;
    [SerializeField] private float flashDuration = 0.6f;

    private Transform boss;
    private HealthSystem bossHealth;
    private float targetAlpha = 0f;
    private float flashTimer = 0f;

    private void OnEnable()
    {
        UIEvents.OnBossSpawned += HandleBossSpawned;
        UIEvents.OnStunChanged += HandleStun;
        UIEvents.OnStunBreak += HandleStunBreak;
        UIEvents.OnAttackTell += HandleTell;
    }

    private void OnDisable()
    {
        UIEvents.OnBossSpawned -= HandleBossSpawned;
        UIEvents.OnStunChanged -= HandleStun;
        UIEvents.OnStunBreak -= HandleStunBreak;
        UIEvents.OnAttackTell -= HandleTell;
        Unbind();
    }

    private void Start()
    {
        if (group != null) group.alpha = 0f;
        if (stunnedLabel != null) stunnedLabel.SetActive(false);
        if (tellFlash != null) tellFlash.color = Color.clear;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, fadeSpeed * dt);

        if (flashTimer > 0f && tellFlash != null)
        {
            flashTimer -= dt;
            Color c = tellFlash.color;
            c.a = Mathf.Clamp01(flashTimer / flashDuration) * Mathf.Abs(Mathf.Sin(flashTimer * 15f));
            tellFlash.color = c;
        }
    }

    //---------- handlers ----------

    private void HandleBossSpawned(string displayName, Transform newBoss)
    {
        Unbind();
        boss = newBoss;
        bossHealth = newBoss != null ? newBoss.GetComponent<HealthSystem>() : null;

        if (nameText != null) nameText.text = displayName;
        if (healthBar != null) healthBar.SetInstant(1f, 1f);
        if (stunBar != null)
        {
            stunBar.SetColor(stunBuildColor);
            stunBar.SetInstant(0f, 1f);
        }
        if (stunnedLabel != null) stunnedLabel.SetActive(false);

        if (bossHealth != null)
        {
            bossHealth.OnHealthChanged += HandleHealth;
            bossHealth.OnDeath += HandleDeath;
        }
        targetAlpha = 1f;
    }

    private void HandleHealth(float current, float max)
    {
        if (healthBar != null) healthBar.Set(current, max);
    }

    private void HandleDeath()
    {
        targetAlpha = 0f;
        Unbind();
    }

    private void HandleStun(Transform enemy, float current, float max)
    {
        if (enemy == null || enemy != boss) return;
        if (stunBar != null) stunBar.Set(current, max);
        if (current <= 0f) SetStunned(false);
    }

    private void HandleStunBreak(Transform enemy)
    {
        if (enemy == null || enemy != boss) return;
        SetStunned(true);
    }

    private void HandleTell(Transform enemy, AttackTell tell)
    {
        if (enemy == null || enemy != boss || tellFlash == null) return;
        tellFlash.color = tell == AttackTell.Red ? redTell : tell == AttackTell.Blue ? blueTell : yellowTell;
        flashTimer = flashDuration;
    }

    //---------- helpers ----------

    private void SetStunned(bool stunned)
    {
        if (stunBar != null) stunBar.SetColor(stunned ? stunnedColor : stunBuildColor);
        if (stunnedLabel != null) stunnedLabel.SetActive(stunned);
    }

    private void Unbind()
    {
        if (bossHealth != null)
        {
            bossHealth.OnHealthChanged -= HandleHealth;
            bossHealth.OnDeath -= HandleDeath;
        }
        bossHealth = null;
        boss = null;
    }
}
