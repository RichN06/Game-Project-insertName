using TMPro;
using UnityEngine;
using UnityEngine.UI;

//EnemyStatusUI.cs
//floating bar above a normal enemy: HP, Stun Meter underneath, applied element icon, attack tell flash
//this is an upgraded version of Combat/HealthBarUI.cs: same setup (World Space canvas as a child
//of the enemy prefab, reads the parent's HealthSystem), plus everything from the design doc
//
//enemy events in UIEvents pass a Transform; this bar only reacts when that transform is ITS enemy
//(the object that has HealthSystem on it)
public class EnemyStatusUI : MonoBehaviour
{
    [SerializeField] private ElementVisuals elementVisuals;

    [Header("Bars")]
    [SerializeField] private UIBar healthBar;
    [SerializeField] private UIBar stunBar;
    [SerializeField] private TMP_Text nameText;                 //optional, e.g. "Crook" or "Elite"
    [SerializeField] private string displayName = "";

    [Header("Stun")]
    [SerializeField] private bool hasStunMeter = true;          //false for the 1% with no stun meter
    [SerializeField] private Color stunBuildColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color stunnedColor = new Color(1f, 0.5f, 0.1f);
    [SerializeField] private GameObject stunnedLabel;           //"STUNNED" text, hidden by default
    [SerializeField] private float stunnedDisplaySeconds = 4f;  //fallback if gameplay never reports the meter emptying

    [Header("Element")]
    [SerializeField] private Image elementIcon;                 //hidden when no element is applied

    [Header("Attack tell flash")]
    [SerializeField] private Image tellFlash;                   //Image behind/around the bars
    [SerializeField] private Color yellowTell = new Color(1f, 0.82f, 0.25f);
    [SerializeField] private Color redTell = new Color(1f, 0.18f, 0.3f);
    [SerializeField] private Color blueTell = new Color(0.25f, 0.65f, 1f);
    [SerializeField] private float flashDuration = 0.6f;

    [Header("Visibility")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private bool hideUntilDamaged = true;      //keeps big waves from covering the screen

    [Header("Damage numbers")]
    //turn ON while combat code doesn't call UIEvents.RaiseDamageDealt yet:
    //this bar will spawn plain white numbers whenever its enemy loses HP
    //turn OFF once real elemental damage events exist, or every hit shows two numbers
    [SerializeField] private bool spawnDamageNumbersFromHealth = true;

    private HealthSystem health;
    private Transform owner;
    private Transform cameraTransform;
    private float lastHealth = -1f;
    private float flashTimer = 0f;
    private float stunnedTimer = 0f;
    private bool shown;

    private void Awake()
    {
        health = GetComponentInParent<HealthSystem>();
        owner = health != null ? health.transform : transform.root;
    }

    private void OnEnable()
    {
        if (health != null) health.OnHealthChanged += HandleHealth;
        UIEvents.OnStunChanged += HandleStun;
        UIEvents.OnStunBreak += HandleStunBreak;
        UIEvents.OnEnemyElementChanged += HandleElement;
        UIEvents.OnAttackTell += HandleTell;
    }

    private void OnDisable()
    {
        if (health != null) health.OnHealthChanged -= HandleHealth;
        UIEvents.OnStunChanged -= HandleStun;
        UIEvents.OnStunBreak -= HandleStunBreak;
        UIEvents.OnEnemyElementChanged -= HandleElement;
        UIEvents.OnAttackTell -= HandleTell;
    }

    private void Start()
    {
        if (Camera.main != null) cameraTransform = Camera.main.transform;

        if (nameText != null) nameText.text = displayName;
        if (healthBar != null) healthBar.SetInstant(1f, 1f);
        if (stunBar != null)
        {
            stunBar.gameObject.SetActive(hasStunMeter);
            stunBar.SetColor(stunBuildColor);
            stunBar.SetInstant(0f, 1f);
        }
        if (stunnedLabel != null) stunnedLabel.SetActive(false);
        if (elementIcon != null) elementIcon.enabled = false;
        if (tellFlash != null) tellFlash.color = Color.clear;

        shown = !hideUntilDamaged;
        if (group != null) group.alpha = shown ? 1f : 0f;
    }

    private void LateUpdate()
    {
        //billboard: always face the camera (same trick as HealthBarUI)
        if (cameraTransform != null) transform.LookAt(transform.position + cameraTransform.forward);

        float dt = Time.unscaledDeltaTime;

        if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, shown ? 1f : 0f, 6f * dt);

        //attack tell: 3 quick blinks that fade out
        if (flashTimer > 0f && tellFlash != null)
        {
            flashTimer -= dt;
            Color c = tellFlash.color;
            c.a = Mathf.Clamp01(flashTimer / flashDuration) * Mathf.Abs(Mathf.Sin(flashTimer * 15f));
            tellFlash.color = c;
        }

        //stun ends on its own after the display time if gameplay never says the meter emptied
        if (stunnedTimer > 0f)
        {
            stunnedTimer -= Time.deltaTime;
            if (stunnedTimer <= 0f) EndStunned();
        }
    }

    //---------- handlers ----------

    private void HandleHealth(float current, float max)
    {
        shown = true;
        if (healthBar != null) healthBar.Set(current, max);

        //temporary damage numbers until combat raises real ones
        if (spawnDamageNumbersFromHealth && lastHealth >= 0f && current < lastHealth)
        {
            UIEvents.RaiseDamageDealt(transform.position, lastHealth - current, Element.Physical, false);
        }
        //first event: assume they were at full HP before it, so the first hit still shows a number
        else if (spawnDamageNumbersFromHealth && lastHealth < 0f && current < max)
        {
            UIEvents.RaiseDamageDealt(transform.position, max - current, Element.Physical, false);
        }
        lastHealth = current;
    }

    private void HandleStun(Transform enemy, float current, float max)
    {
        if (enemy != owner || !hasStunMeter) return;
        shown = true;
        if (stunBar != null) stunBar.Set(current, max);

        //meter drained back to empty: stun is over
        if (stunnedTimer > 0f && current <= 0f) EndStunned();
    }

    private void HandleStunBreak(Transform enemy)
    {
        if (enemy != owner || !hasStunMeter) return;
        shown = true;
        stunnedTimer = stunnedDisplaySeconds;
        if (stunBar != null)
        {
            stunBar.SetColor(stunnedColor);
            stunBar.SetInstant(1f, 1f);
        }
        if (stunnedLabel != null) stunnedLabel.SetActive(true);
    }

    private void HandleElement(Transform enemy, Element element)
    {
        if (enemy != owner || elementIcon == null) return;

        bool hasElement = element != Element.None && element != Element.Physical;
        elementIcon.enabled = hasElement;
        if (!hasElement) return;

        Sprite sprite = elementVisuals != null ? elementVisuals.GetIcon(element) : null;
        Color color = elementVisuals != null ? elementVisuals.GetColor(element) : Color.white;
        elementIcon.sprite = sprite;
        elementIcon.color = sprite != null ? Color.white : color;
    }

    private void HandleTell(Transform enemy, AttackTell tell)
    {
        if (enemy != owner) return;
        shown = true;   //always show the bar when an enemy telegraphs, even at full HP
        if (tellFlash == null) return;
        tellFlash.color = GetTellColor(tell);
        flashTimer = flashDuration;
    }

    //---------- helpers ----------

    private void EndStunned()
    {
        stunnedTimer = 0f;
        if (stunBar != null)
        {
            stunBar.SetColor(stunBuildColor);
            stunBar.SetInstant(0f, 1f);
        }
        if (stunnedLabel != null) stunnedLabel.SetActive(false);
    }

    private Color GetTellColor(AttackTell tell)
    {
        switch (tell)
        {
            case AttackTell.Red: return redTell;
            case AttackTell.Blue: return blueTell;
            default: return yellowTell;
        }
    }
}
