using UnityEngine;
using UnityEngine.UI;

//UIBar.cs
//reusable fill bar used by HP, energy, stamina, stun meter and the boss bar
//the front fill snaps to the new value, the optional "ghost" fill trails behind it
//so you can see how big a hit was (the white chip-damage effect from Genshin / ZZZ)
//
//setup: two Images with Image Type = Filled, Fill Method = Horizontal
//ghost goes BEHIND the fill in the Hierarchy and gets a lighter color
public class UIBar : MonoBehaviour
{
    [SerializeField] private Image fill;
    [SerializeField] private Image ghostFill;           //optional

    [Header("Ghost")]
    [SerializeField] private float ghostDelay = 0.35f;  //seconds the ghost waits before catching up
    [SerializeField] private float ghostSpeed = 1.5f;   //fill amount per second

    [Header("Front")]
    [SerializeField] private bool smoothFront = false;  //nice for energy and stamina
    [SerializeField] private float frontSpeed = 6f;

    private float target = 1f;
    private float ghostTimer = 0f;

    //0 to 1, what the bar is heading toward
    public float Value => target;

    private void Awake()
    {
        if (fill != null) target = fill.fillAmount;
    }

    //normal update: front snaps (or slides), ghost trails on damage
    public void Set(float current, float max)
    {
        float t = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        //only delay the ghost when the bar goes DOWN
        if (t < target) ghostTimer = ghostDelay;
        target = t;

        if (!smoothFront && fill != null) fill.fillAmount = target;

        //healing: ghost jumps up with the bar instead of sitting below it
        if (ghostFill != null && ghostFill.fillAmount < target) ghostFill.fillAmount = target;
    }

    //no animation at all, used when swapping characters so the bar doesn't "drain" from the old one
    public void SetInstant(float current, float max)
    {
        target = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        ghostTimer = 0f;
        if (fill != null) fill.fillAmount = target;
        if (ghostFill != null) ghostFill.fillAmount = target;
    }

    public void SetColor(Color color)
    {
        if (fill != null) fill.color = color;
    }

    private void Update()
    {
        //unscaled so bars still move during Foresight slow-mo and while paused
        float dt = Time.unscaledDeltaTime;

        if (smoothFront && fill != null)
        {
            fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, target, frontSpeed * dt);
        }

        if (ghostFill == null) return;

        if (ghostTimer > 0f)
        {
            ghostTimer -= dt;
            return;
        }
        ghostFill.fillAmount = Mathf.MoveTowards(ghostFill.fillAmount, target, ghostSpeed * dt);
    }
}
