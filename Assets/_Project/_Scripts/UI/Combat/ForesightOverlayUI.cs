using UnityEngine;
using UnityEngine.UI;

//ForesightOverlayUI.cs
//full-screen blue tint (and optional "FORESIGHT" label) while Foresight slow-mo is active
//gameplay calls UIEvents.RaiseForesightChanged(true) when time slows and (false) when it ends
public class ForesightOverlayUI : MonoBehaviour
{
    [SerializeField] private Image overlay;             //full screen, a soft vignette sprite looks best
    [SerializeField] private Color tint = new Color(0.25f, 0.6f, 1f, 0.28f);
    [SerializeField] private CanvasGroup label;         //optional
    [SerializeField] private float fadeInSpeed = 10f;
    [SerializeField] private float fadeOutSpeed = 4f;

    private bool isOn = false;

    private void OnEnable() => UIEvents.OnForesightChanged += HandleForesight;
    private void OnDisable() => UIEvents.OnForesightChanged -= HandleForesight;

    private void Start()
    {
        if (overlay != null)
        {
            overlay.raycastTarget = false;  //never block clicks on menus
            overlay.color = new Color(tint.r, tint.g, tint.b, 0f);
        }
        if (label != null) label.alpha = 0f;
    }

    private void HandleForesight(bool active) => isOn = active;

    private void Update()
    {
        //unscaled because Foresight slows Time.timeScale, which would slow this fade too
        float dt = Time.unscaledDeltaTime;
        float speed = isOn ? fadeInSpeed : fadeOutSpeed;

        if (overlay != null)
        {
            Color c = overlay.color;
            c.a = Mathf.MoveTowards(c.a, isOn ? tint.a : 0f, speed * tint.a * dt);
            overlay.color = c;
        }
        if (label != null) label.alpha = Mathf.MoveTowards(label.alpha, isOn ? 1f : 0f, speed * dt);
    }
}
