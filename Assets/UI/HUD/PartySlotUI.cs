using TMPro;
using UnityEngine;
using UnityEngine.UI;

//PartySlotUI.cs
//one character card in the party list (right side of the screen)
//shows icon, name, swap key, HP, energy, "ult ready" glow and the swap cooldown overlay
//PartyHUD owns 4 of these and tells them what to show; this script never listens to UIEvents itself
public class PartySlotUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Image icon;
    [SerializeField] private Image frame;                   //border tinted with the element color
    [SerializeField] private Image elementIcon;             //optional small element badge
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text keyText;              //"1", "2", "3", "4"
    [SerializeField] private UIBar healthBar;
    [SerializeField] private UIBar energyBar;
    [SerializeField] private GameObject ultReadyGlow;       //turned on when energy is full
    [SerializeField] private Image swapCooldownOverlay;     //Filled, Radial 360, dark color
    [SerializeField] private CanvasGroup group;

    [Header("Active look")]
    [SerializeField] private float activeScale = 1.12f;
    [SerializeField] private float inactiveAlpha = 0.65f;
    [SerializeField] private float scaleSpeed = 10f;

    private bool isActive = false;
    private bool isDown = false;
    private float targetScale = 1f;

    public void Setup(CharacterUIData data, int slot, ElementVisuals visuals)
    {
        gameObject.SetActive(data != null);
        if (data == null) return;

        Color color = data.GetElementColor(visuals);

        //keep the placeholder silhouette until real portraits are drawn
        if (icon != null && data.PartyIcon != null) icon.sprite = data.PartyIcon;
        if (nameText != null) nameText.text = data.CharacterName;
        if (keyText != null) keyText.text = (slot + 1).ToString();
        if (frame != null) frame.color = color;
        if (energyBar != null) energyBar.SetColor(color);

        if (elementIcon != null)
        {
            Sprite sprite = visuals != null ? visuals.GetIcon(data.Element) : null;
            elementIcon.sprite = sprite;
            //no icon drawn yet: show a plain colored square so it still reads
            elementIcon.color = sprite != null ? Color.white : color;
        }

        if (ultReadyGlow != null) ultReadyGlow.SetActive(false);
        if (swapCooldownOverlay != null) swapCooldownOverlay.fillAmount = 0f;
        isDown = false;
        RefreshLook();
    }

    public void SetActive(bool active)
    {
        isActive = active;
        RefreshLook();
    }

    public void SetHealth(float current, float max, bool instant = false)
    {
        if (healthBar != null)
        {
            if (instant) healthBar.SetInstant(current, max);
            else healthBar.Set(current, max);
        }

        //grey out characters at 0 HP
        isDown = current <= 0f;
        if (icon != null) icon.color = isDown ? new Color(0.3f, 0.3f, 0.3f) : Color.white;
    }

    public void SetEnergy(float current, float max)
    {
        if (energyBar != null) energyBar.Set(current, max);
        if (ultReadyGlow != null) ultReadyGlow.SetActive(max > 0f && current >= max && !isDown);
    }

    //normalized: 1 = just swapped, 0 = can swap again
    public void SetSwapCooldown(float normalized)
    {
        //the active slot never shows the overlay, you're already playing them
        if (swapCooldownOverlay != null) swapCooldownOverlay.fillAmount = isActive ? 0f : normalized;
    }

    private void RefreshLook()
    {
        targetScale = isActive ? activeScale : 1f;
        if (group != null) group.alpha = isActive ? 1f : inactiveAlpha;
    }

    private void Update()
    {
        //ease toward the target scale so swapping feels smooth instead of snapping
        float s = Mathf.Lerp(transform.localScale.x, targetScale, scaleSpeed * Time.unscaledDeltaTime);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
