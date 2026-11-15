using TMPro;
using UnityEngine;
using UnityEngine.UI;

//AbilitySlotUI.cs
//one ability button on the HUD (bottom-right): Skill (E) or Ultimate (Q)
//it only DRAWS; AbilityHUD does all the cooldown math and calls ShowSkill / ShowUltimate every frame
public class AbilitySlotUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Image icon;
    [SerializeField] private Image border;                  //tinted with the element color
    [SerializeField] private Image cooldownOverlay;         //Filled, Radial 360, dark semi-transparent
    [SerializeField] private TMP_Text cooldownText;         //"8" or "0.6"
    [SerializeField] private TMP_Text keyText;              //"E" or "Q"
    [SerializeField] private TMP_Text chargesText;          //skill only: "2" when it has 2 charges

    [Header("Ultimate only")]
    [SerializeField] private Image energyRing;              //Filled, Radial 360, around the button
    [SerializeField] private GameObject readyGlow;          //on when the ult can be used

    [Header("Feedback")]
    [SerializeField] private float pulseScale = 1.15f;      //little pop when it becomes ready
    [SerializeField] private float pulseSpeed = 8f;
    [SerializeField] private Color unusableTint = new Color(0.5f, 0.5f, 0.5f, 1f);

    private bool wasUsable = true;

    public void Setup(Sprite sprite, Color elementColor, string key)
    {
        if (icon != null)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;  //no art yet: hide the empty white square
        }
        if (border != null) border.color = elementColor;
        if (energyRing != null) energyRing.color = elementColor;
        if (keyText != null) keyText.text = key;
        wasUsable = true;
        transform.localScale = Vector3.one;
    }

    //remaining/total = recharge timer for the NEXT charge, charges = charges ready right now
    public void ShowSkill(float remaining, float total, int charges, int maxCharges)
    {
        bool usable = charges > 0;

        //the dark sweep only covers the button when you have zero charges left
        bool showCooldown = !usable && remaining > 0f;
        SetCooldown(showCooldown ? remaining : 0f, total);

        if (chargesText != null) chargesText.text = maxCharges > 1 ? charges.ToString() : "";
        if (readyGlow != null) readyGlow.SetActive(false);
        SetUsable(usable);
    }

    //energy01 = 0 to 1 energy toward the ult
    public void ShowUltimate(float remaining, float total, float energy01)
    {
        bool onCooldown = remaining > 0f;
        bool usable = !onCooldown && energy01 >= 1f;

        SetCooldown(remaining, total);
        if (energyRing != null) energyRing.fillAmount = energy01;
        if (chargesText != null) chargesText.text = "";
        if (readyGlow != null) readyGlow.SetActive(usable);
        SetUsable(usable);
    }

    private void SetCooldown(float remaining, float total)
    {
        if (cooldownOverlay != null) cooldownOverlay.fillAmount = total > 0f ? Mathf.Clamp01(remaining / total) : 0f;

        if (cooldownText == null) return;
        if (remaining <= 0f) cooldownText.text = "";
        else if (remaining >= 1f) cooldownText.text = Mathf.CeilToInt(remaining).ToString();
        else cooldownText.text = remaining.ToString("0.0");   //last second shows decimals
    }

    private void SetUsable(bool usable)
    {
        if (icon != null) icon.color = usable ? Color.white : unusableTint;

        //pop the button the moment it comes off cooldown
        if (usable && !wasUsable) transform.localScale = Vector3.one * pulseScale;
        wasUsable = usable;
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, pulseSpeed * Time.unscaledDeltaTime);
    }
}
