using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//PlayerStatusHUD.cs
//bottom-center block for whoever is on the field right now:
//name (in their element color), big HP bar, HP numbers, and the shared stamina bar
//HP is cached per slot so swapping instantly shows the new character's real HP
public class PlayerStatusHUD : MonoBehaviour
{
    [SerializeField] private ElementVisuals elementVisuals;

    [Header("Active character")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Image elementIcon;         //optional
    [SerializeField] private UIBar healthBar;
    [SerializeField] private TMP_Text healthText;       //"8,420 / 12,000"

    [Header("Stamina")]
    [SerializeField] private UIBar staminaBar;
    [SerializeField] private CanvasGroup staminaGroup;  //fades the bar out when full
    [SerializeField] private float staminaHideDelay = 1.5f;
    [SerializeField] private float staminaFadeSpeed = 4f;

    private CharacterUIData[] party;
    private int activeSlot = -1;
    private float staminaFullTimer = 0f;

    //slot -> (current, max). only filled once gameplay reports that slot's HP
    private readonly Dictionary<int, Vector2> healthCache = new Dictionary<int, Vector2>();

    private void OnEnable()
    {
        UIEvents.OnPartySet += HandlePartySet;
        UIEvents.OnActiveCharacterChanged += HandleActiveChanged;
        UIEvents.OnCharacterHealthChanged += HandleHealth;
        UIEvents.OnStaminaChanged += HandleStamina;
    }

    private void OnDisable()
    {
        UIEvents.OnPartySet -= HandlePartySet;
        UIEvents.OnActiveCharacterChanged -= HandleActiveChanged;
        UIEvents.OnCharacterHealthChanged -= HandleHealth;
        UIEvents.OnStaminaChanged -= HandleStamina;
    }

    private void Start()
    {
        //hide the HP numbers until gameplay actually tells us a value
        if (healthText != null) healthText.text = "";
    }

    private void Update()
    {
        if (staminaGroup == null || staminaBar == null) return;

        //stamina bar shows while it's being used and fades out after sitting full for a moment
        bool full = staminaBar.Value >= 0.999f;
        staminaFullTimer = full ? staminaFullTimer + Time.unscaledDeltaTime : 0f;
        float targetAlpha = staminaFullTimer > staminaHideDelay ? 0f : 1f;
        staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, targetAlpha, staminaFadeSpeed * Time.unscaledDeltaTime);
    }

    //---------- handlers ----------

    private void HandlePartySet(CharacterUIData[] newParty)
    {
        party = newParty;
        healthCache.Clear();
        RefreshActive();
    }

    private void HandleActiveChanged(int newSlot, int previousSlot)
    {
        activeSlot = newSlot;
        RefreshActive();
    }

    private void HandleHealth(int slot, float current, float max)
    {
        healthCache[slot] = new Vector2(current, max);
        if (slot == activeSlot) DrawHealth(current, max, false);
    }

    private void HandleStamina(float current, float max)
    {
        if (staminaBar != null) staminaBar.Set(current, max);
    }

    //---------- drawing ----------

    private void RefreshActive()
    {
        CharacterUIData data = GetData(activeSlot);
        if (data == null) return;

        Color color = data.GetElementColor(elementVisuals);

        if (nameText != null)
        {
            nameText.text = data.CharacterName;
            nameText.color = color;
        }

        if (elementIcon != null)
        {
            Sprite sprite = elementVisuals != null ? elementVisuals.GetIcon(data.Element) : null;
            elementIcon.sprite = sprite;
            elementIcon.color = sprite != null ? Color.white : color;
        }

        //instant = no drain animation from the previous character's HP
        if (healthCache.TryGetValue(activeSlot, out Vector2 hp)) DrawHealth(hp.x, hp.y, true);
        else
        {
            if (healthBar != null) healthBar.SetInstant(1f, 1f);
            if (healthText != null) healthText.text = "";
        }
    }

    private void DrawHealth(float current, float max, bool instant)
    {
        if (healthBar != null)
        {
            if (instant) healthBar.SetInstant(current, max);
            else healthBar.Set(current, max);
        }
        //"N0" adds thousands separators: 12000 -> 12,000
        if (healthText != null) healthText.text = $"{Mathf.CeilToInt(current):N0} / {Mathf.CeilToInt(max):N0}";
    }

    private CharacterUIData GetData(int slot)
    {
        if (party == null || slot < 0 || slot >= party.Length) return null;
        return party[slot];
    }
}
