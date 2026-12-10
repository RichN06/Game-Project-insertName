using UnityEngine;

//UIScreen.cs
//base class for any full-screen panel (pause, game over, keybinds)
//handles fading in/out and turning clicks on/off; PauseMenu and GameOverScreen build on top of it
//"protected virtual" = child classes can use and extend these methods
[RequireComponent(typeof(CanvasGroup))]
public class UIScreen : MonoBehaviour
{
    [SerializeField] private float fadeSpeed = 6f;
    [SerializeField] private bool startHidden = true;

    protected CanvasGroup group;
    private bool visible;

    public bool IsVisible => visible;

    protected virtual void Awake()
    {
        group = GetComponent<CanvasGroup>();
        SetVisible(!startHidden);
        group.alpha = visible ? 1f : 0f;
    }

    public virtual void Show()
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }
        SetVisible(true);
    }
    public virtual void Hide() => SetVisible(false);

    private void SetVisible(bool value)
    {
        visible = value;
        group.interactable = value;     //buttons only clickable while shown
        group.blocksRaycasts = value;
    }

    protected virtual void Update()
    {
        //unscaled because these screens are usually open while Time.timeScale = 0
        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
    }
}
