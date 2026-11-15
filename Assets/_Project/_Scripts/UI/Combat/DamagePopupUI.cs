using System.Collections.Generic;
using TMPro;
using UnityEngine;

//DamagePopupUI.cs
//floating text that pops out of enemies: damage numbers, reaction names ("MELT!"),
//"STUN BREAK" and callouts like "PARRY" / "PERFECT DODGE"
//lives on a Screen Space - Overlay canvas and converts world positions to screen positions
//every popup is pooled (reused) so big waves don't create and destroy hundreds of objects
public class DamagePopupUI : MonoBehaviour
{
    [SerializeField] private ElementVisuals elementVisuals;
    [SerializeField] private TMP_Text popupPrefab;      //center aligned, Raycast Target off, outline on
    [SerializeField] private int prewarmCount = 30;

    [Header("Damage numbers")]
    [SerializeField] private float normalSize = 32f;
    [SerializeField] private float critSize = 46f;
    [SerializeField] private float randomSpread = 30f;  //pixels of random sideways offset so numbers don't stack

    [Header("Reactions / callouts")]
    [SerializeField] private float reactionSize = 40f;
    [SerializeField] private float calloutSize = 44f;
    [SerializeField] private Color calloutColor = new Color(1f, 0.95f, 0.75f);
    [SerializeField] private Color stunBreakColor = new Color(1f, 0.6f, 0.15f);
    [SerializeField] private float worldHeightOffset = 1.8f; //stun break text spawns this high above the enemy's feet

    [Header("Motion")]
    [SerializeField] private float lifetime = 0.9f;
    [SerializeField] private float riseSpeed = 70f;     //pixels per second

    private class Popup
    {
        public TMP_Text text;
        public Vector3 worldPosition;
        public Vector2 screenOffset;
        public float riseSpeed;
        public float age;
        public float life;
        public float baseSize;
    }

    private readonly List<Popup> active = new List<Popup>();
    private readonly Stack<TMP_Text> pool = new Stack<TMP_Text>();
    private Camera cam;

    private void Awake()
    {
        cam = Camera.main;
        for (int i = 0; i < prewarmCount; i++)
        {
            TMP_Text t = Instantiate(popupPrefab, transform);
            t.gameObject.SetActive(false);
            pool.Push(t);
        }
    }

    private void OnEnable()
    {
        UIEvents.OnDamageDealt += HandleDamage;
        UIEvents.OnReactionTriggered += HandleReaction;
        UIEvents.OnCombatCallout += HandleCallout;
        UIEvents.OnStunBreak += HandleStunBreak;
    }

    private void OnDisable()
    {
        UIEvents.OnDamageDealt -= HandleDamage;
        UIEvents.OnReactionTriggered -= HandleReaction;
        UIEvents.OnCombatCallout -= HandleCallout;
        UIEvents.OnStunBreak -= HandleStunBreak;
    }

    //---------- handlers ----------

    private void HandleDamage(Vector3 position, float amount, Element element, bool isCrit)
    {
        Color color = elementVisuals != null ? elementVisuals.GetColor(element) : Color.white;
        string text = Mathf.RoundToInt(amount).ToString("N0");
        if (isCrit) text += "!";

        Vector2 offset = new Vector2(Random.Range(-randomSpread, randomSpread), Random.Range(0f, randomSpread * 0.5f));
        FontStyles style = isCrit ? FontStyles.Bold | FontStyles.Italic : FontStyles.Bold;
        Spawn(position, text, color, isCrit ? critSize : normalSize, offset, riseSpeed, lifetime, style);
    }

    private void HandleReaction(Vector3 position, Reaction reaction)
    {
        string name = elementVisuals != null ? elementVisuals.GetName(reaction) : reaction.ToString();
        Color color = elementVisuals != null ? elementVisuals.GetColor(reaction) : Color.white;
        Spawn(position, name.ToUpper() + "!", color, reactionSize, new Vector2(0f, 45f), riseSpeed * 0.6f, lifetime * 1.2f, FontStyles.Bold);
    }

    private void HandleCallout(Vector3 position, string text)
    {
        Spawn(position, text.ToUpper(), calloutColor, calloutSize, new Vector2(0f, 80f), riseSpeed * 0.4f, lifetime * 1.3f, FontStyles.Bold | FontStyles.Italic);
    }

    private void HandleStunBreak(Transform enemy)
    {
        if (enemy == null) return;
        Vector3 position = enemy.position + Vector3.up * worldHeightOffset;
        Spawn(position, "STUN BREAK", stunBreakColor, calloutSize, new Vector2(0f, 60f), riseSpeed * 0.4f, lifetime * 1.4f, FontStyles.Bold | FontStyles.Italic);
    }

    //---------- pooling + animation ----------

    private void Spawn(Vector3 worldPosition, string text, Color color, float size, Vector2 offset, float rise, float life, FontStyles style)
    {
        if (popupPrefab == null) return;

        TMP_Text t = pool.Count > 0 ? pool.Pop() : Instantiate(popupPrefab, transform);
        t.gameObject.SetActive(true);
        t.text = text;
        t.color = color;
        t.fontSize = size;
        t.fontStyle = style;
        t.transform.SetAsLastSibling();     //newest popup draws on top

        active.Add(new Popup
        {
            text = t,
            worldPosition = worldPosition,
            screenOffset = offset,
            riseSpeed = rise,
            life = life,
            baseSize = size
        });
    }

    private void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        //unscaled so numbers still float during Foresight slow-mo
        float dt = Time.unscaledDeltaTime;

        //loop backwards so removing an item doesn't skip the next one
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Popup p = active[i];
            p.age += dt;
            float n = p.age / p.life;   //0 at spawn, 1 when finished

            if (n >= 1f)
            {
                p.text.gameObject.SetActive(false);
                pool.Push(p.text);
                active.RemoveAt(i);
                continue;
            }

            p.screenOffset.y += p.riseSpeed * dt;
            Vector3 screen = cam.WorldToScreenPoint(p.worldPosition);

            //behind the camera: hide instead of drawing it mirrored
            if (screen.z < 0f)
            {
                p.text.alpha = 0f;
                continue;
            }

            p.text.rectTransform.position = new Vector3(screen.x + p.screenOffset.x, screen.y + p.screenOffset.y, 0f);

            //pop in big then settle, fade out over the last 35%
            float pop = n < 0.12f ? Mathf.Lerp(1.5f, 1f, n / 0.12f) : 1f;
            p.text.fontSize = p.baseSize * pop;
            p.text.alpha = n > 0.65f ? 1f - (n - 0.65f) / 0.35f : 1f;
        }
    }
}
